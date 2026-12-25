using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Forms;
using System.Web.Script.Serialization;

partial class Pod {
 string CatalogFile{get{return Path.Combine(folder,"catalog-v2.gz");}}
 string CustomFile{get{return Path.Combine(folder,"custom-stations.gz");}}
 string SessionFile{get{return Path.Combine(folder,"session.tsv");}}
 string HistoryFile{get{return Path.Combine(folder,"history.json");}}
 string savedStation="",savedLocation="";
 bool mediaKeys,mediaRegistered,catalogUpdating,autoRefresh;
 readonly Random random=new Random();
 public sealed class PlayEntry{
  public string Station,Title,When;
 }
 public sealed class StationEntry{
  public string Station,When;
  public int Count;
 }
 public sealed class ListeningHistory{
  public List<PlayEntry> Songs=new List<PlayEntry>();
  public List<StationEntry> Stations=new List<StationEntry>();
 }
 ListeningHistory listening=new ListeningHistory();
 string lastSongSignature="";
 static string CleanLine(string s){return (s??"").Replace('\t',' ').Replace('\r',' ').Replace('\n',' ');}
 void LoadSession(){
  if(smoke)return;
  try{
   foreach(var line in File.ReadAllLines(SessionFile)){
    var a=line.Split(new[]{'\t'},2);if(a.Length!=2)continue;int n;
    switch(a[0]){
     case "Station":savedStation=a[1];break;
     case "Volume":if(Int32.TryParse(a[1],out n))vol=Math.Max(0,Math.Min(100,n));break;
     case "Size":if(Int32.TryParse(a[1],out n)&&new[]{160,214,288}.Contains(n))size=n;break;
     case "Dark":dark=a[1]=="1";break;
     case "Top":TopMost=a[1]=="1";break;
     case "Location":savedLocation=a[1];break;
     case "MediaKeys":mediaKeys=a[1]=="1";break;
     case "AutoRefresh":autoRefresh=a[1]=="1";break;
    }
   }
  }catch(IOException){}catch(UnauthorizedAccessException){}
 }
 void RestoreSession(){
  if(smoke)return;
  int x,y;var coordinates=savedLocation.Split(',');
  if(coordinates.Length==2&&Int32.TryParse(coordinates[0],out x)&&Int32.TryParse(coordinates[1],out y)){
   var rect=new Rectangle(x,y,Width,Height);
   if(Screen.AllScreens.Any(s=>s.WorkingArea.IntersectsWith(rect))){
    var bounds=Screen.FromRectangle(rect).WorkingArea;
    StartPosition=FormStartPosition.Manual;
    Location=new Point(Math.Max(bounds.Left,Math.Min(x,bounds.Right-Width)),Math.Max(bounds.Top,Math.Min(y,bounds.Bottom-Height)));
   }
  }
  int id=directory.Find(savedStation);
  if(id>=0){current=directory.Primary(id);queue=new[]{current};track=0;state="已停止";now=true;RefreshView();}
  // Restore selection without autoplay: a desktop companion should not blast
  // yesterday's radio station unexpectedly during startup.
 }
 void SaveSession(){
  if(smoke)return;
  if(current>=0)savedStation=directory.Stations[directory.Primary(current)].Key;
  try{RadioCache.AtomicText(SessionFile,temp=>File.WriteAllLines(temp,new[]{
   "Volume\t"+vol,"Size\t"+size,"Dark\t"+(dark?1:0),"Top\t"+(TopMost?1:0),
   "Location\t"+Left+","+Top,"Station\t"+CleanLine(savedStation),"MediaKeys\t"+(mediaKeys?1:0),"AutoRefresh\t"+(autoRefresh?1:0)}));}
  catch(IOException){}catch(UnauthorizedAccessException){}
 }
 void LoadHistory(){
  try{
   if(File.Exists(HistoryFile)){
    var info=new FileInfo(HistoryFile);if(info.Length>1024*1024)return;
    var loaded=new JavaScriptSerializer().Deserialize<ListeningHistory>(File.ReadAllText(HistoryFile));
    if(loaded!=null&&loaded.Songs!=null&&loaded.Stations!=null)listening=loaded;
   }
  }catch(Exception){}
  listening.Songs=listening.Songs.Where(e=>e!=null&&!String.IsNullOrEmpty(e.Station)&&!String.IsNullOrEmpty(e.Title)).Take(250).ToList();
  listening.Stations=listening.Stations.Where(e=>e!=null&&!String.IsNullOrEmpty(e.Station)).Take(1000).ToList();
 }
 void SaveHistory(){
  try{RadioCache.AtomicText(HistoryFile,temp=>File.WriteAllText(temp,new JavaScriptSerializer().Serialize(listening)));}
  catch(IOException){}catch(UnauthorizedAccessException){}
 }
 void RecordStation(int id){
  if(smoke)return;
  var keys=new HashSet<string>(directory.IdentityKeys(id),StringComparer.Ordinal);
  var records=listening.Stations.Where(x=>keys.Contains(x.Station)).ToList();
  int count=records.Sum(x=>Math.Min(1000000,Math.Max(0,x.Count)))+1;
  foreach(var r in records)listening.Stations.Remove(r);
  listening.Stations.Insert(0,new StationEntry{Station=directory.Stations[directory.Primary(id)].Key,Count=count,When=DateTime.UtcNow.ToString("o")});
  if(listening.Stations.Count>1000)listening.Stations.RemoveAt(1000);
  SaveHistory();
 }
 void RecordSong(Icy.Song value){
  if(smoke||current<0||value==null||String.IsNullOrWhiteSpace(value.Raw))return;
  string key=directory.Stations[directory.Primary(current)].Key;
  string signature=key+"\n"+value.Raw;
  if(signature==lastSongSignature)return;
  lastSongSignature=signature;
  if(listening.Songs.Count>0&&listening.Songs[0].Station==key&&listening.Songs[0].Title==value.Raw)return;
  listening.Songs.Insert(0,new PlayEntry{Station=key,Title=value.Raw.Length>300?value.Raw.Substring(0,300):value.Raw,When=DateTime.UtcNow.ToString("o")});
  if(listening.Songs.Count>250)listening.Songs.RemoveAt(250);
  SaveHistory();
 }
 IEnumerable<int> HistoryStations(bool popular){
  var list=listening.Stations.Select(e=>new{Entry=e,Id=directory.Find(e.Station)}).Where(x=>x.Id>=0)
   .GroupBy(x=>directory.Primary(x.Id)).Select(g=>new{Id=g.Key,Count=g.Sum(x=>(long)x.Entry.Count),When=g.Max(x=>x.Entry.When)});
  return (popular?list.OrderByDescending(x=>x.Count).ThenByDescending(x=>x.When):list.OrderByDescending(x=>x.When)).Select(x=>x.Id);
 }
 void CopyText(string text){if(String.IsNullOrWhiteSpace(text))return;try{Clipboard.SetText(text);if(Visible)tip.Show(L("已复制"),this,Width/2,Height/2,1400);else tray.ShowBalloonTip(1500,"radioPod",L("已复制"),ToolTipIcon.Info);}catch(ExternalException){MessageBox.Show(L("剪贴板不可用"),"radioPod");}}
 void CopySong(){if(song!=null)CopyText(song.Raw);}
 void OpenSongHistory(){
  var entries=listening.Songs.ToArray();
  MenuPage("歌曲历史",entries.Select(e=>e.Title).ToArray(),k=>CopyText(entries[k].Title));
 }
 IEnumerable<int> Shuffle(IEnumerable<int> source,int count){
  // Reservoir-free Fisher-Yates over the filtered catalog, no duplicates.
  var ids=source.Distinct().ToArray();
  for(int i=0;i<Math.Min(count,ids.Length);i++){int j=random.Next(i,ids.Length);int hold=ids[i];ids[i]=ids[j];ids[j]=hold;yield return ids[i];}
 }
 string ZoneTime(string id){
  try{return TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow,TimeZoneInfo.FindSystemTimeZoneById(id)).ToString("HH:mm",CultureInfo.InvariantCulture);}
  catch(TimeZoneNotFoundException){return "";}catch(InvalidTimeZoneException){return "";}
 }
 void OpenRoaming(){
  var labels=RoamingRules.Labels(ZoneTime);
  MenuPage("环球漫游",labels,k=>{
   var result=RoamingRules.Select(directory,All(),i=>styles[genre[i]],k,ZoneTime,random);
   Albums(result.Title,Shuffle(result.Stations,120));
  });
 }
 void OpenCustom(){
  var custom=All().Where(i=>directory.Stations[i].Custom).ToArray();
  MenuPage("自定义电台",new[]{"添加电台"}.Concat(custom.Select(i=>names[i])).ToArray(),k=>{
   if(k==0)AddCustom();else{queue=custom;track=k-1;Play();}
  });
 }
 void AddCustom(){
  using(var dialog=new Form{Text=L("添加电台"),ClientSize=new Size(375,140),FormBorderStyle=FormBorderStyle.FixedDialog,StartPosition=FormStartPosition.CenterParent,MinimizeBox=false,MaximizeBox=false,ShowInTaskbar=false}){
   var name=new TextBox{Left=90,Top=12,Width=270,MaxLength=90};var url=new TextBox{Left=90,Top=46,Width=270,MaxLength=4096};
   var add=new Button{Text=L("保存"),Left=205,Top=92,Width=75,DialogResult=DialogResult.OK};
   var cancel=new Button{Text=L("取消"),Left=285,Top=92,Width=75,DialogResult=DialogResult.Cancel};
   dialog.Controls.AddRange(new Control[]{new Label{Text=L("名称"),Left=10,Top=15,Width=75},name,new Label{Text="URL",Left=10,Top=49,Width=75},url,add,cancel});
   dialog.AcceptButton=add;dialog.CancelButton=cancel;
   if(dialog.ShowDialog(this)!=DialogResult.OK)return;
   string address=url.Text.Trim(),title=CleanLine(name.Text).Trim();
   if(!RadioStation.ValidUrl(address)){MessageBox.Show(L("无效电台地址"),"radioPod");return;}
   int existing=directory.Find(address);
   if(existing>=0){queue=new[]{directory.Primary(existing)};track=0;Play();return;}
   if(title=="")title=new Uri(address).Host;
   var station=new RadioStation{Name=title,Url=address,Country="--",Codec="AUTO",Bitrate="0",Genre="其他 · 待标注",Custom=true};
   var custom=directory.Stations.Where(s=>s.Custom).Concat(new[]{station}).ToArray();
   try{RadioCache.Save(CustomFile,custom,DateTime.UtcNow);}
   catch(Exception ex){MessageBox.Show(ex.Message,"radioPod");return;}
   int id=directory.Add(station);Reindex();
   // Rebuild the menu so its list and callbacks agree with the new indices.
   history.Clear();page=null;now=false;Home();OpenCustom();queue=new[]{id};track=0;Play();
  }
 }
 void RefreshCatalog(bool automatic=false){
  if(catalogUpdating||smoke)return;catalogUpdating=true;
  var item=refreshItem;item.Enabled=false;item.Text=L("正在更新电台");
  ThreadPool.QueueUserWorkItem(delegate{
   string message;
   try{int count=RadioCache.Refresh(CatalogFile,null);message=(chinese?"电台目录已下载，重启后生效：":"Directory downloaded. Restart to apply: ")+count;}
   catch(Exception ex){message=(chinese?"更新失败，原目录仍可用。":"Update failed; the existing directory is unchanged. ")+"\n"+ex.Message;}
   try{BeginInvoke(new Action(delegate{
    if(PoweringOff||IsDisposed)return;
    catalogUpdating=false;item.Enabled=true;item.Text=L("更新电台");
    if(!automatic){if(Visible)MessageBox.Show(this,message,"radioPod");else tray.ShowBalloonTip(5000,"radioPod",message,ToolTipIcon.Info);}
   }));}catch(InvalidOperationException){}
  });
 }
 void CheckAutoRefresh(){
  try{if(!File.Exists(CatalogFile)||DateTime.UtcNow-File.GetLastWriteTimeUtc(CatalogFile)>TimeSpan.FromDays(7))RefreshCatalog(true);}
  catch(IOException){}catch(UnauthorizedAccessException){}
 }
 ToolStripMenuItem refreshItem,mediaItem,autoItem;
 void InitExtras(){
  options.Items.Add(new ToolStripSeparator());
  var resumeItem=new ToolStripMenuItem("");resumeItem.Click+=(s,e)=>{if(current>=0)Toggle();};
  var previous=new ToolStripMenuItem("");previous.Click+=(s,e)=>{if(current>=0)Skip(-1);};
  var next=new ToolStripMenuItem("");next.Click+=(s,e)=>{if(current>=0)Skip(1);};
  var copy=new ToolStripMenuItem("");copy.Click+=(s,e)=>CopySong();
  var roam=new ToolStripMenuItem("");roam.Click+=(s,e)=>{Reveal();now=false;OpenRoaming();};
  refreshItem=new ToolStripMenuItem(L("更新电台"));refreshItem.Click+=(s,e)=>RefreshCatalog();
  autoItem=new ToolStripMenuItem("");autoItem.Click+=(s,e)=>{autoRefresh=!autoRefresh;SaveSession();if(autoRefresh)CheckAutoRefresh();};
  mediaItem=new ToolStripMenuItem("");mediaItem.Click+=(s,e)=>{
   if(mediaRegistered){UnregisterMediaKeys();mediaKeys=false;}
   else{mediaKeys=RegisterMediaKeys();if(!mediaKeys)MessageBox.Show(L("媒体键被占用"),"radioPod");}
   SaveSession();
  };
  options.Items.AddRange(new ToolStripItem[]{resumeItem,previous,next,copy,roam,refreshItem,autoItem,mediaItem});
  // Quit is the last command in both the device and tray context menus.
  options.Items.Add(new ToolStripSeparator());options.Items.Add(quitItem);
  options.Opening+=(s,e)=>{
   resumeItem.Text=L(active?"停止播放":"继续播放");resumeItem.Enabled=current>=0;
   previous.Text=L("上一电台");next.Text=L("下一电台");previous.Enabled=next.Enabled=current>=0;
   copy.Text=L("复制歌名");copy.Enabled=song!=null;roam.Text=L("环球漫游");
   mediaItem.Text=L("全局媒体键");mediaItem.Checked=mediaRegistered;
   refreshItem.Text=L(catalogUpdating?"正在更新电台":"更新电台");
   autoItem.Checked=autoRefresh;autoItem.Text=L("每周自动更新");
  };
  if(autoRefresh&&!smoke)Shown+=(s,e)=>CheckAutoRefresh();
  if(mediaKeys&&!smoke)Shown+=(s,e)=>{mediaRegistered=RegisterMediaKeys();if(!mediaRegistered)mediaKeys=false;};
 }
 [DllImport("user32.dll")] static extern bool RegisterHotKey(IntPtr h,int id,uint modifiers,uint key);
 [DllImport("user32.dll")] static extern bool UnregisterHotKey(IntPtr h,int id);
 bool RegisterMediaKeys(){
  uint[] keys={0xb3,0xb1,0xb0,0xb2};
  int n=0;
  for(;n<keys.Length;n++)if(!RegisterHotKey(Handle,700+n,0x4000,keys[n]))break;
  if(n!=keys.Length){for(int i=0;i<n;i++)UnregisterHotKey(Handle,700+i);return false;}
  mediaRegistered=true;return true;
 }
 void UnregisterMediaKeys(){
  if(!mediaRegistered)return;
  for(int i=0;i<4;i++)UnregisterHotKey(Handle,700+i);
  mediaRegistered=false;
 }
 protected override void WndProc(ref Message m){
  if(m.Msg==0x0312&&PoweringOff)return;
  if(m.Msg==0x0312&&mediaRegistered&&current>=0){
   switch(m.WParam.ToInt32()){
    case 700:Toggle();return;
    case 701:Skip(-1);return;
    case 702:Skip(1);return;
    case 703:Stop("已停止");return;
   }
  }
  base.WndProc(ref m);
 }
}
