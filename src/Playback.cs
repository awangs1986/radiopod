using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.IO.Pipes;
using System.Linq;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Web.Script.Serialization;

internal enum StreamStatus { Connecting, Buffering, Playing, Failed, Ended }
internal interface IRadioBackend : IDisposable {
 string Name {get;}
 StreamStatus Status {get;}
 Icy.Song Song {get;}
 void Start(string url,int volume,bool mute);
 void Volume(int volume);
}

// Windows 10/11 MediaPlayer is the primary native backend. Late binding keeps
// the portable .NET Framework build independent of a Windows SDK installation.
// All WinRT calls remain on the WinForms STA thread.
internal sealed class NativeMediaBackend : IRadioBackend {
 object player,session,source;
 Type playerType,sessionType;
 bool wasPlaying;
 static Type WinRt(string name){return Type.GetType(name+", Windows, ContentType=WindowsRuntime",true);}
 public string Name{get{return "Windows MediaPlayer";}}
 public Icy.Song Song{get{return null;}}
 public void Start(string url,int volume,bool mute){
  playerType=WinRt("Windows.Media.Playback.MediaPlayer");
  sessionType=WinRt("Windows.Media.Playback.MediaPlaybackSession");
  var sourceType=WinRt("Windows.Media.Core.MediaSource");
  player=Activator.CreateInstance(playerType);
  session=playerType.GetProperty("PlaybackSession").GetValue(player,null);
  playerType.GetProperty("AutoPlay").SetValue(player,false,null);
  try{var command=playerType.GetProperty("CommandManager").GetValue(player,null);WinRt("Windows.Media.Playback.MediaPlaybackCommandManager").GetProperty("IsEnabled").SetValue(command,false,null);}catch{}
  playerType.GetProperty("IsMuted").SetValue(player,mute,null);
  Volume(volume);
  source=sourceType.GetMethod("CreateFromUri",new[]{typeof(Uri)}).Invoke(null,new object[]{new Uri(url)});
  playerType.GetProperty("Source").SetValue(player,source,null);
  playerType.GetMethod("Play").Invoke(player,null);
 }
 public StreamStatus Status{
  get{
   try{
    int state=Convert.ToInt32(sessionType.GetProperty("PlaybackState").GetValue(session,null));
    if(state==3){wasPlaying=true;return StreamStatus.Playing;}
    if(state==2)return StreamStatus.Buffering;
    if(state==0&&wasPlaying)return StreamStatus.Ended;
    return StreamStatus.Connecting;
   }catch{return StreamStatus.Failed;}
  }
 }
 public void Volume(int volume){
  if(player!=null)playerType.GetProperty("Volume").SetValue(player,Math.Max(0,Math.Min(100,volume))/100.0,null);
 }
 public void Dispose(){
  try{if(player!=null)playerType.GetProperty("Source").SetValue(player,null,null);}catch{}
  foreach(var instance in new[]{player,source}){
   var disposable=instance as IDisposable;if(disposable!=null)try{disposable.Dispose();}catch{}
  }
  source=player=session=null;
 }
}
// The existing Windows Media Player path remains an optional compatibility
// fallback; no other part of the player needs to know about its COM objects.
internal sealed class WmpBackend : IRadioBackend {
 object player,controls,settings;
 public string Name{get{return "WMP";}}
 public Icy.Song Song{get{return null;}}
 static object Call(object target,string name,BindingFlags flags,params object[] args){return target.GetType().InvokeMember(name,flags,null,target,args);}
 static object Get(object target,string key){return Call(target,key,BindingFlags.GetProperty);}
 static void Set(object target,string key,object value){Call(target,key,BindingFlags.SetProperty,value);}
 static void Run(object target,string key){Call(target,key,BindingFlags.InvokeMethod);}
 public void Start(string url,int volume,bool mute){
  var type=Type.GetTypeFromProgID("WMPlayer.OCX");
  if(type==null)throw new InvalidOperationException("Windows Media Player Legacy unavailable");
  player=Activator.CreateInstance(type);controls=Get(player,"controls");settings=Get(player,"settings");
  Set(settings,"autoStart",false);Set(settings,"enableErrorDialogs",false);Set(settings,"mute",mute);
  Volume(volume);Set(player,"URL",url);Run(controls,"play");
 }
 public StreamStatus Status{
  get{
   if(player==null)return StreamStatus.Failed;
   try{
    int code=(int)Get(player,"playState");
    if(code==3)return StreamStatus.Playing;
    if(code==8)return StreamStatus.Ended;
    if(code==6||code==7||code==9)return StreamStatus.Buffering;
    return StreamStatus.Connecting;
   }catch{return StreamStatus.Failed;}
  }
 }
 public void Volume(int volume){if(settings!=null)Set(settings,"volume",volume);}
 public void Dispose(){
  try{if(player!=null)Run(player,"close");}catch{}
  foreach(var obj in new[]{settings,controls,player})if(obj!=null)try{if(Marshal.IsComObject(obj))Marshal.ReleaseComObject(obj);}catch{}
  player=controls=settings=null;
 }
}

// Optional portable modern engine. User supplies mpv.exe next to radioPod.exe
// (or in the mpv subfolder); no PATH search and no shell execution.
internal sealed class MpvBackend : IRadioBackend {
 readonly string executable;
 Process process;
 volatile bool stopped;
 volatile StreamStatus state=StreamStatus.Connecting;
 volatile Icy.Song song;
 volatile NamedPipeClientStream pipe;
 StreamWriter writer;
 readonly object gate=new object();
 int pendingVolume;
 bool idle=true,buffering,started,ended;
 public MpvBackend(string executable){this.executable=executable;}
 public string Name{get{return "mpv";}}
 public StreamStatus Status{get{
  try{return process==null||process.HasExited?StreamStatus.Ended:state;}catch{return StreamStatus.Failed;}
 }}
 public Icy.Song Song{get{return song;}}
 public static string Locate(){
  string root=AppDomain.CurrentDomain.BaseDirectory;
  foreach(var candidate in new[]{Path.Combine(root,"mpv.exe"),Path.Combine(root,"mpv","mpv.exe")})if(File.Exists(candidate))return candidate;
  return null;
 }
 public void Start(string url,int volume,bool mute){
  pendingVolume=volume;string name="radiopod-"+Guid.NewGuid().ToString("N");
  if(!RadioStation.ValidUrl(url))throw new ArgumentException("Invalid stream URL");
  process=new Process{StartInfo=new ProcessStartInfo{
   FileName=executable,WorkingDirectory=Path.GetDirectoryName(executable),UseShellExecute=false,CreateNoWindow=true,
   Arguments="--no-config --no-video --no-terminal --no-input-default-bindings --idle=yes --ytdl=no --load-scripts=no --input-ipc-server="+name+
    " --volume="+volume+(mute?" --mute=yes":"")
  }};
  if(!process.Start())throw new IOException("mpv could not start");
  ThreadPool.QueueUserWorkItem(delegate { Connect(name,url); });
 }
 void Connect(string name,string url){
  try{
   using(var connection=new NamedPipeClientStream(".",name,PipeDirection.InOut,PipeOptions.Asynchronous)){
    pipe=connection;if(stopped)return;
    connection.Connect(5000);
    using(var output=new StreamWriter(connection,new UTF8Encoding(false),1024,true))
    using(var input=new StreamReader(connection,Encoding.UTF8,false,4096,true)){
     output.AutoFlush=true;
     lock(gate){
      if(stopped)return;
      writer=output;
      Send("observe_property",1,"core-idle");Send("observe_property",2,"paused-for-cache");Send("observe_property",3,"metadata");
      Send("set_property","volume",pendingVolume);Send("loadfile",url,"replace");
     }
     var json=new JavaScriptSerializer{MaxJsonLength=1048576};string line;
     while(!stopped&&(line=input.ReadLine())!=null){
      if(line.Length>1048576)throw new InvalidDataException("Unexpected IPC response");
      Handle(json.Deserialize<Dictionary<string,object>>(line));
     }
    }
   }
  }catch{if(!stopped)state=StreamStatus.Failed;}
  finally{lock(gate){writer=null;}if(!stopped)state=StreamStatus.Failed;}
 }
 internal void Handle(Dictionary<string,object> message){
  object value;
  if(!message.TryGetValue("event",out value))return;
  string evt=value as string;
  if(evt=="end-file"){ended=true;state=StreamStatus.Ended;return;}
  if(ended)return;
  if(evt=="playback-restart"){started=true;idle=false;buffering=false;state=StreamStatus.Playing;return;}
  if(evt!="property-change"||!message.TryGetValue("name",out value))return;
  string name=value as string;object data;message.TryGetValue("data",out data);
  if(name=="core-idle"&&data is bool){idle=(bool)data;state=buffering?StreamStatus.Buffering:idle||!started?StreamStatus.Connecting:StreamStatus.Playing;}
  if(name=="paused-for-cache"&&data is bool){buffering=(bool)data;state=buffering?StreamStatus.Buffering:idle||!started?StreamStatus.Connecting:StreamStatus.Playing;}
  if(name=="metadata"){
   var fields=data as Dictionary<string,object>;if(fields==null){song=null;return;}
   string title="",artist="",image="";
   foreach(var pair in fields){string k=pair.Key.ToLowerInvariant(),v=Convert.ToString(pair.Value);
    if(k=="icy-title"||k=="streamtitle")title=v;
    else if(k=="title"&&title=="")title=v;
    else if(k=="artist")artist=v;
    else if(k=="icy-url"||k=="streamurl")image=v;
   }
   title=title.Trim();if(title==""){song=null;return;}
   if(artist!=""&&!title.Contains(" - "))title=artist+" - "+title;
   if(song==null||song.Raw!=title||song.Image!=image)song=new Icy.Song(title,image);
  }
 }
 void Send(params object[] command){
  if(writer==null)return;
  writer.WriteLine(new JavaScriptSerializer().Serialize(new Dictionary<string,object>{{"command",command}}));
 }
 public void Volume(int volume){lock(gate){pendingVolume=volume;try{Send("set_property","volume",volume);}catch{}}}
 public void Dispose(){
  stopped=true;var connection=pipe;if(connection!=null)try{connection.Dispose();}catch{}
  var p=process;process=null;
  if(p!=null){try{if(!p.HasExited)p.Kill();}catch{}finally{p.Dispose();}}
 }
}

internal sealed class RetrySchedule {
 readonly int[] streams;int index,round;
 public RetrySchedule(int[] streams){if(streams==null||streams.Length==0)throw new ArgumentException("No stream");this.streams=streams.Distinct().Take(4).ToArray();}
 public int Current{get{return streams[index];}}
 // At most two rounds, never hop to an unrelated station. Delays are bounded.
 public bool Advance(out int delay){
  if(++index<streams.Length){delay=1;return true;}
  index=0;if(++round>=2){delay=0;return false;}delay=3;return true;
 }
 public void Recovered(){round=0;}
}
