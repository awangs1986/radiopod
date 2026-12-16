using System;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;

// Windows Media Player receives plain audio on a private loopback URL.
// Strip each ICY metadata block from the same connection as the music.
sealed class Icy : IDisposable {
 public sealed class Song {
  public readonly string Raw,Artist,Title,Image;
  public Song(string raw,string image){
   Raw=raw;Image=image;Title=raw;Artist="";
   var pair=Regex.Match(raw,@"^(.+?)\s+[-–—]\s+(.+)$");
   if(pair.Success){Artist=pair.Groups[1].Value.Trim();Title=pair.Groups[2].Value.Trim();}
  }
 }
 public volatile Song Latest;
 public volatile bool Failed;
 public string Error;
 readonly TcpListener listener=new TcpListener(IPAddress.Loopback,0);
 readonly string source,mime,path;
 volatile TcpClient client;
 volatile HttpWebRequest request;
 volatile bool stopped;
 public Icy(string url,bool mp3){
  source=url;mime=mp3?"audio/mpeg":"audio/aac";
  path="/"+Guid.NewGuid().ToString("N")+(mp3?".mp3":".aac");
 }
 public string Start(){
  listener.Start(2);
  int port=((IPEndPoint)listener.LocalEndpoint).Port;
  ThreadPool.QueueUserWorkItem(delegate { Serve(); });
  return "http://127.0.0.1:"+port+path;
 }
 public void Dispose(){
  stopped=true;listener.Stop();
  var c=client;if(c!=null)c.Close();
  var r=request;if(r!=null)r.Abort();
 }
 static void Send(Stream s,string text){
  byte[] bytes=Encoding.ASCII.GetBytes(text);s.Write(bytes,0,bytes.Length);
 }
 void Serve(){
  try{
   while(!stopped){
    using(var c=listener.AcceptTcpClient()){
     client=c;if(stopped)return;
     c.ReceiveTimeout=4000;c.SendTimeout=15000;
     var output=c.GetStream();
     var header=new StringBuilder();
     for(int i=0;i<8192;i++){
      int ch=output.ReadByte();if(ch<0)break;
      header.Append((char)ch);
      if(ch==10&&i>=3&&header[i-1]==13&&header[i-2]==10&&header[i-3]==13)break;
     }
     var parts=header.ToString().Split(' ');
     if(parts.Length<3||parts[1]!=path)continue;
     string reply="HTTP/1.0 200 OK\r\nContent-Type: "+mime+"\r\nCache-Control: no-store\r\nConnection: close\r\n\r\n";
     if(parts[0]=="HEAD"){Send(output,reply);continue;}
     if(parts[0]!="GET")continue;
     try{
      var req=(HttpWebRequest)WebRequest.Create(source);
      request=req;if(stopped)return;
      req.Timeout=10000;req.ReadWriteTimeout=14000;req.KeepAlive=false;
      req.Headers["Icy-MetaData"]="1";
      using(var response=(HttpWebResponse)req.GetResponse())
      using(var audio=response.GetResponseStream()){
       int interval;
       if(!int.TryParse(response.Headers["icy-metaint"],out interval)||interval<1||interval>4194304)interval=0;
       if(response.ContentType.StartsWith("text/",StringComparison.OrdinalIgnoreCase))throw new InvalidDataException();
       Send(output,reply);
       Pump(audio,output,interval);
      }
      Failed=true;return;
     }catch(IOException){
      // WMP may close an initial format probe and issue another GET.
      if(!stopped)continue;
     }finally{request=null;}
    }
   }
  }catch(Exception ex){if(!stopped){Error=ex.ToString();Failed=true;}}
 }
 internal void Pump(Stream input,Stream output,int interval){
  var buffer=new byte[16384];int left=interval;
  while(!stopped){
   int n=input.Read(buffer,0,interval==0?buffer.Length:Math.Min(buffer.Length,left));
   if(n==0)return;
   output.Write(buffer,0,n);
   if(interval==0)continue;
   left-=n;if(left!=0)continue;
   left=interval;
   int blocks=input.ReadByte();if(blocks<0)return;
   if(blocks==0)continue;
   int length=blocks*16;
   for(int offset=0;offset<length;){
    n=input.Read(buffer,offset,length-offset);if(n==0)return;offset+=n;
   }
   string text;
   try{text=new UTF8Encoding(false,true).GetString(buffer,0,length);}
   catch(DecoderFallbackException){text=Encoding.GetEncoding(1252).GetString(buffer,0,length);}
   var title=Field(text,"StreamTitle");
   if(title==null)continue;
   var image=Field(text,"StreamUrl")??"";
   if(title==""){Latest=null;continue;}
   var old=Latest;
   if(old==null||old.Raw!=title||old.Image!=image)Latest=new Song(title,image);
  }
 }
 static string Field(string raw,string name){
  var match=Regex.Match(raw,@"(?:^|;)\s*"+name+@"='(.*?)';",RegexOptions.IgnoreCase|RegexOptions.Singleline);
  if(!match.Success)return null;
  return Regex.Replace(WebUtility.HtmlDecode(match.Groups[1].Value),@"[\s\x00-\x1F]+"," ").Trim();
 }
}
