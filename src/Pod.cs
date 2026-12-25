using System;
using System.IO;
using System.IO.Compression;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;
using System.Reflection;
using System.Collections.Generic;
using System.Text;
using System.Windows.Forms;
using System.Runtime.InteropServices;
using System.Diagnostics;

partial class Pod : Form {
 [STAThread] static void Main(string[] args){
  System.Net.ServicePointManager.SecurityProtocol=System.Net.SecurityProtocolType.Tls12;
  SetProcessDPIAware();Application.EnableVisualStyles();
  var offline=args.FirstOrDefault(a=>a.StartsWith("--offline-check="));
  Application.Run(new Pod(args.Contains("--smoke")||offline!=null,args.FirstOrDefault(a=>a.StartsWith("--backend=")),offline));
 }
 class Page {
  public string title; public int[] ids; public string[] labels; public int index,offset;
  public StationGroup[] groups;
  public Action<int> action;
  public int Count {get{return ids==null?labels.Length:ids.Length;}}
 }
 Stack<Page> history=new Stack<Page>(); Page page;
 readonly RadioDirectory directory=new RadioDirectory();
 List<string> styles=new List<string>(); byte[] genre; string[] names;
 HashSet<string> stars=new HashSet<string>();
 Dictionary<string,string> edits=new Dictionary<string,string>();
 string folder=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"radioPod");
 int current=-1,vol=34; int[] queue; int track;
 Timer timer=new Timer(){Interval=1000}; int waiting;
 string state="就绪"; bool active,now,smoke;
 TextBox search=new TextBox(){BorderStyle=BorderStyle.None,Bounds=new Rectangle(36,69,280,25),Font=new Font("Microsoft YaHei UI",10),Visible=false};
 string[] Row(int i){return directory.Stations[i].Row(styles[genre[i]]);}
 string Url(int i){return directory.Stations[i].Url;}
 bool IsFavorite(int i){return directory.IdentityKeys(i).Any(stars.Contains);}
 void LoadData(){
  using(var raw=Assembly.GetExecutingAssembly().GetManifestResourceStream("stations.gz"))
  using(var reader=new StreamReader(new GZipStream(raw,CompressionMode.Decompress),Encoding.UTF8)){
   string line;while((line=reader.ReadLine())!=null){
    var a=line.Split('\t');if(a.Length!=6||!RadioStation.ValidUrl(a[5]))throw new InvalidDataException("Built-in directory");
    directory.Add(new RadioStation{Name=a[0],Genre=a[1],Country=a[2],Codec=a[3],Bitrate=a[4],Url=a[5]});
   }
  }
  LoadEmbeddedLanguages();
  DateTime stamp;
  try{foreach(var station in RadioCache.Load(CatalogFile,out stamp))directory.Merge(station);}catch(IOException){}catch(UnauthorizedAccessException){}catch(ArgumentException){}catch(InvalidOperationException){}
  try{foreach(var station in RadioCache.Load(CustomFile,out stamp))if(directory.Find(station.Url)<0)directory.Add(station);}catch(IOException){}catch(UnauthorizedAccessException){}catch(ArgumentException){}catch(InvalidOperationException){}
  try{
   var library=Path.Combine(folder,"library.tsv");
   if(!smoke&&!File.Exists(library))library=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"DialPod","library.tsv");
   foreach(string line in File.ReadAllLines(library)){
    var a=line.Split('\t');if(a.Length==2)edits[a[0]]=a[1];else if(a.Length==1&&a[0]!="")stars.Add(a[0]);
   }
  }catch(IOException){}catch(UnauthorizedAccessException){}
  Reindex();
 }
 void Reindex(){
  directory.Index();
  names=directory.Stations.Select(r=>r.Name).ToArray();genre=new byte[names.Length];
  styles.Clear();
  // All members of a grouped station share a user genre override.
  foreach(int representative in directory.Visible()){
   string style=edits.Count==0?null:directory.IdentityKeys(representative).Where(edits.ContainsKey).Select(k=>edits[k]).FirstOrDefault();
   if(String.IsNullOrWhiteSpace(style))style=directory.Stations[representative].Genre;
   if(String.IsNullOrWhiteSpace(style))style="其他 · 待标注";
   if(!styles.Contains(style)&&styles.Count<255)styles.Add(style);
   int index=styles.IndexOf(style);if(index<0)index=0;
   foreach(int member in directory.Members(representative))genre[member]=(byte)index;
  }
  countries=languages=null;groupNames.Clear();
 }
 void Save(){
  try{RadioCache.AtomicText(Path.Combine(folder,"library.tsv"),temp=>File.WriteAllLines(temp,stars.Concat(edits.Select(k=>k.Key+"\t"+k.Value))));}
  catch(Exception ex){MessageBox.Show(ex.Message);}
 }
 IEnumerable<int> All(){return directory.Visible().Where(i=>directory.Stations[i].Available||directory.Stations[i].Custom||IsFavorite(i));}
 void Push(Page next){if(page!=null)history.Push(page);page=next;RefreshView();}
 void MenuPage(string title,string[] titles,Action<int> action){Push(new Page{title=title,labels=titles,action=action});}
 void Albums(string title,IEnumerable<int> ids){Push(new Page{title=title,ids=ids.Select(directory.Primary).Distinct().ToArray(),action=k=>{queue=page.ids;track=k;Play();}});}
 void Home(){
  MenuPage("radioPod",new[]{"音乐风格","国家/地区","语言","全部电台","搜索电台","我的收藏","随机漫游","正在播放","环球漫游","最近电台","常听电台","歌曲历史","自定义电台"},k=>{
   if(k==0){var groups=All().GroupBy(i=>genre[i]).OrderBy(g=>styles[g.Key].StartsWith("其他")).ThenByDescending(g=>g.Count()).ToArray();
    MenuPage("音乐风格",groups.Select(g=>styles[g.Key]+"   "+g.Count()).ToArray(),j=>Albums(styles[groups[j].Key],All().Where(i=>genre[i]==groups[j].Key)));}
   if(k==1||k==2){Browse(k==1);return;}
   if(k==3)Albums("全部电台",All());
   if(k==4){Albums("搜索",new int[0]);search.Clear();}
   if(k==5)Albums("我的收藏",All().Where(IsFavorite));
   if(k==6)Albums("随机漫游",Shuffle(All(),120));
   if(k==7){if(current>=0){now=true;RefreshView();}else Albums("选择电台",All());}
    if(k==8)OpenRoaming();
    if(k==9)Albums("最近电台",HistoryStations(false));
    if(k==10)Albums("常听电台",HistoryStations(true));
    if(k==11)OpenSongHistory();
    if(k==12)OpenCustom();
  });
 }
 void RefreshView(){
  search.Visible=!now&&page.title=="搜索";if(search.Visible)search.Focus();else Focus();
  Invalidate();
 }
 readonly string forcedBackend;
 Pod(bool test,string engine=null,string offline=null){
  forcedBackend=engine==null?null:engine.Substring("--backend=".Length).ToLowerInvariant();
  if(forcedBackend!=null&&!new[]{"native","mpv","wmp"}.Contains(forcedBackend))throw new ArgumentException("Use --backend=native, mpv or wmp");
  smoke=test;LoadPreferences();Text="radioPod";FormBorderStyle=FormBorderStyle.None;InitBody();
    StartPosition=FormStartPosition.CenterScreen;DoubleBuffered=true;KeyPreview=true;
  Controls.Add(search);search.TextChanged+=(s,e)=>{
   if(page==null||page.title!="搜索")return;
   string q=search.Text.Trim();page.ids=q==""?new int[0]:All().Where(i=>names[i].IndexOf(q,StringComparison.OrdinalIgnoreCase)>=0).ToArray();
   page.offset=page.index=0;Invalidate();};
  LoadData();LoadHistory();Home();timer.Tick+=(s,e)=>TickPlayer();
  InitExtras();RestoreSession();
  FormClosing+=(s,e)=>{SaveSession();SaveHistory();UnregisterMediaKeys();Stop("已停止");};
  FormClosed+=(s,e)=>{DisposePowerOff();timer.Dispose();tip.Dispose();DisposeGenreBitmap();};
  if(offline!=null)Shown+=(s,e)=>OfflinePlaybackCheck(offline.Substring("--offline-check=".Length));
  else if(test)Shown+=(s,e)=>Smoke();
 }
 IRadioBackend backend;
 Icy relay;
 Icy.Song song;
 RetrySchedule retries;
 int attemptStream=-1, retryTicks, continuousPlaying;
 bool directAttempt,historyRecorded;int engineIndex;DateTime tuningDeadline;
 string backendName="";
 void ClearStream(){
  if(backend!=null){backend.Dispose();backend=null;}
  if(relay!=null){relay.Dispose();relay=null;}
  UpdateSong(null);
 }
 void Play(){
  if(queue==null||queue.Length==0||track<0||track>=queue.Length)return;
  current=queue[track];now=true;historyRecorded=false;
  retries=new RetrySchedule(directory.Alternatives(current));attemptStream=retries.Current;
  retryTicks=0;directAttempt=false;engineIndex=0;tuningDeadline=DateTime.UtcNow.AddSeconds(90);RefreshView();StartStream();
 }
 IRadioBackend CreateBackend(int index){
  string name=forcedBackend??(index==0?"native":index==1?"mpv":"wmp");
  if(name=="native")return new NativeMediaBackend();
  if(name=="mpv"){string mpv=MpvBackend.Locate();return mpv==null?null:new MpvBackend(mpv);}
  return new WmpBackend();
 }
 int EngineCount{get{return forcedBackend==null?3:1;}}
 void StartStream(){
  ClearStream();waiting=0;continuousPlaying=0;active=true;state="连接中";
  string codec=directory.Stations[attemptStream].Codec;
  while(engineIndex<EngineCount){
   string url=Url(attemptStream);
   try{
    backend=CreateBackend(engineIndex);
    if(backend==null){engineIndex++;directAttempt=false;continue;}
    if(!(backend is MpvBackend)&&!directAttempt&&(codec=="MP3"||codec.StartsWith("AAC"))){
     try{
      if(url.StartsWith("http://stream.radioparadise.com/"))url="https"+url.Substring(4);
      relay=new Icy(url,codec=="MP3");url=relay.Start();
     }catch{if(relay!=null){relay.Dispose();relay=null;}url=Url(attemptStream);}
    }
    backend.Start(url,vol,smoke);backendName=backend.Name;timer.Start();Invalidate();return;
   }catch{
    ClearStream();engineIndex++;directAttempt=false;
   }
  }
  ScheduleRetry();
 }
 void Stop(string msg){
  timer.Stop();retryTicks=0;retries=null;active=false;state=msg;ClearStream();Invalidate();
 }
 void ScheduleRetry(){
  ClearStream();
  int delay;
  if(retries==null||DateTime.UtcNow>=tuningDeadline||!retries.Advance(out delay)){Stop("无法连接 · 点击重试");return;}
  attemptStream=retries.Current;retryTicks=delay;directAttempt=false;engineIndex=0;
  active=true;state="重新连接";timer.Start();Invalidate();
 }
 void FailedAttempt(){
  if(relay!=null&&!directAttempt){directAttempt=true;StartStream();return;}
  engineIndex++;directAttempt=false;
  if(engineIndex<EngineCount)StartStream();else ScheduleRetry();
 }
 void TickPlayer(){
  if(!active)return;
  if(state!="直播中"&&DateTime.UtcNow>=tuningDeadline){Stop("无法连接 · 点击重试");return;}
  if(retryTicks>0){if(--retryTicks==0)StartStream();return;}
  if(backend==null){ScheduleRetry();return;}
  try{
   var status=backend.Status;
   if(relay!=null&&relay.Failed){FailedAttempt();return;}
   if(status==StreamStatus.Playing){
    if(relay!=null)UpdateSong(relay.Latest);else UpdateSong(backend.Song);
    waiting=0;
    if(++continuousPlaying==30&&retries!=null)retries.Recovered();
    tuningDeadline=DateTime.UtcNow.AddSeconds(90);
    if(!historyRecorded){RecordStation(current);historyRecorded=true;SaveSession();}
    if(state!="直播中"){state="直播中";Invalidate();}
    return;
   }
   continuousPlaying=0;
   if(status==StreamStatus.Failed||status==StreamStatus.Ended||++waiting>=9){FailedAttempt();return;}
   if(waiting>2&&state!="缓冲中"){state="缓冲中";Invalidate();}
  }catch{FailedAttempt();}
 }
 void SetVolume(int value){vol=Math.Max(0,Math.Min(100,value));try{if(backend!=null)backend.Volume(vol);}catch{}Invalidate();}
 void Toggle(){if(current<0)SelectRow();else if(active)Stop("已停止");else Play();}
 void Skip(int d){if(queue==null||queue.Length==0){MoveBy(d);return;}track=(track+d+queue.Length)%queue.Length;if(queue==page.ids)SetIndex(track);Play();}
 int Rows {get{return search.Visible?3:4;}}
 int TopY {get{return search.Visible?114:71;}}
 void SetIndex(int k){
  page.index=Math.Max(0,Math.Min(page.Count-1,k));page.offset=Math.Max(0,Math.Min(page.index,Math.Max(page.offset,page.index-Rows+1)));Invalidate();
 }
 void MoveBy(int d){
  if(now)SetVolume(vol+d*3);
  else SetIndex(page.index+d);
 }
 void SelectRow(){if(now)Toggle();else if(page.Count>0)page.action(page.index);}
 void Back(){if(now)now=false;else if(history.Count>0)page=history.Pop();RefreshView();}
 void Star(){
  if(current<0)return;
  if(IsFavorite(current)){foreach(var key in directory.IdentityKeys(current))stars.Remove(key);}
  else stars.Add(directory.Stations[directory.Primary(current)].Key);Save();countries=languages=null;
  if(page.title=="我的收藏"){page.ids=All().Where(IsFavorite).ToArray();SetIndex(page.index);}
  Invalidate();
 }
 void Classify(){
  int id=current;now=false;
  MenuPage("更改分类",styles.ToArray(),k=>{
   foreach(var member in directory.Members(id))genre[member]=(byte)k;
   foreach(var key in directory.IdentityKeys(id))edits.Remove(key);edits[directory.Stations[directory.Primary(id)].Key]=styles[k];Save();history.Clear();page=null;Home();now=true;RefreshView();
  });
 }
 protected override bool ProcessCmdKey(ref Message m,Keys key){
  if(PoweringOff)return true;
  if(search.Focused&&(key==Keys.Space||key==Keys.Back||key==Keys.Left||key==Keys.Right||key==(Keys.Control|Keys.C)))return base.ProcessCmdKey(ref m,key);
  switch(key){

   case Keys.Up:MoveBy(now?1:-1);break;case Keys.Down:MoveBy(now?-1:1);break;
   case Keys.PageDown:MoveBy(Rows);break;case Keys.PageUp:MoveBy(-Rows);break;
   case Keys.Left:if(now)Skip(-1);else Back();break;
   case Keys.Right:if(now)Skip(1);else SelectRow();break;
   case Keys.Enter:SelectRow();break;case Keys.Space:Toggle();break;
   case Keys.Back:case Keys.Escape:Back();break;
   case Keys.F:if(!now)return base.ProcessCmdKey(ref m,key);Star();break;
   case Keys.G:if(!now)return base.ProcessCmdKey(ref m,key);Classify();break;
    case Keys.Control|Keys.C:if(!now)return base.ProcessCmdKey(ref m,key);CopySong();break;
    case Keys.MediaNextTrack:if(current>=0)Skip(1);break;
    case Keys.MediaPreviousTrack:if(current>=0)Skip(-1);break;
    case Keys.MediaPlayPause:if(current>=0)Toggle();break;
    case Keys.MediaStop:if(current>=0)Stop("已停止");break;
   default:return base.ProcessCmdKey(ref m,key);
  }return true;
 }
 // Port of iPod.js ClickWheel/helpers.ts: polar angle and wraparound direction.
 double Angle(int x,int y){return Math.Atan2(y-433,x-178)*180/Math.PI;}
 double last,delta;bool turning,moved; Point down;
 protected override void OnMouseWheel(MouseEventArgs e){if(PoweringOff)return;MoveBy((now?1:-1)*Math.Sign(e.Delta));}
 protected override void OnMouseDown(MouseEventArgs e){
  if(PoweringOff)return;
  if(e.Button==MouseButtons.Middle||(e.Button==MouseButtons.Left&&(ModifierKeys&Keys.Shift)!=0)){
   moving=true;anchor=Cursor.Position;original=Location;Capture=true;return;
  }
  if(e.Button!=MouseButtons.Left)return;
  int x=ScreenX(e.X),y=ScreenY(e.Y);
  if(x>=16&&x<340&&y>=25&&y<284){
   if(y<71){if(x>280&&current>=0){now=true;RefreshView();}else Back();return;}
   if(now){
    if(y>=222&&y<=241){SetVolume((x-33)*100/290);}
    else if(y>241){if(x<91)Skip(-1);else if(x>265)Skip(1);else Toggle();}
    else if(x>150&&y>=181)Star();else if(x>150&&y>=140)Classify();else Toggle();
   }else if(y>=TopY&&y<TopY+Rows*43){
    if(x>=216){if(page.Count>Rows&&(y>=208))MoveBy(x<278?-Rows:Rows);else SelectRow();}
    else{int k=page.offset+(y-TopY)/43;if(k<page.Count){SetIndex(k);SelectRow();}}
   }else if(y>=243)Back();
   return;
  }
  x=WheelX(e.X);y=WheelY(e.Y);
  double radius=Math.Sqrt(Math.Pow(x-178,2)+Math.Pow(y-433,2));
  if(radius<=131*CenterRatio){SelectRow();return;}
  if(radius<=131){turning=true;Capture=true;last=Angle(x,y);delta=0;moved=false;down=new Point(x,y);return;}
  moving=true;anchor=Cursor.Position;original=Location;Capture=true;
 }
 bool moving;Point original;
 readonly ToolTip tip=new ToolTip{InitialDelay=400,ReshowDelay=150};
 void Hover(Point point){
  int x=ScreenX(point.X),y=ScreenY(point.Y);
  string label="";
  if(x>=16&&x<340&&y>=25&&y<284){
   if(now)label=(song==null?"":song.Raw+"\n")+names[current]+" · "+L(styles[genre[current]])+" · "+Row(current)[3]+" "+Row(current)[4]+"k"+(backendName==""?"":" · "+backendName);
   else if(y>=TopY&&y<TopY+Rows*43){
    int k=x>=216?page.index:page.offset+(y-TopY)/43;
    if(k<page.Count)label=page.ids==null?L(page.labels[k].Split(new[]{"   "},StringSplitOptions.None)[0]):names[page.ids[k]];
   }
  }
  if(tip.GetToolTip(this)!=label)tip.SetToolTip(this,label);
 }
 protected override void OnMouseCaptureChanged(EventArgs e){if(!Capture)moving=turning=false;base.OnMouseCaptureChanged(e);}
 protected override void OnMouseMove(MouseEventArgs e){
  if(PoweringOff)return;
  if(moving){Location=new Point(original.X+Cursor.Position.X-anchor.X,original.Y+Cursor.Position.Y-anchor.Y);return;}
  if(e.Button==MouseButtons.None){Hover(e.Location);return;}
  if(!turning||e.Button!=MouseButtons.Left)return;
  double a=Angle(WheelX(e.X),WheelY(e.Y));delta+=(a-last+540)%360-180;last=a;
  int n=(int)(delta/15);if(n!=0){moved=true;MoveBy(n);delta-=15*n;}
 }
 protected override void OnMouseUp(MouseEventArgs e){
  if(PoweringOff)return;
  if(moving){moving=false;Capture=false;return;}
  if(!turning)return;turning=false;Capture=false;if(moved)return;
  int x=down.X-178,y=down.Y-433;
  if(Math.Abs(x)>Math.Abs(y))Skip(Math.Sign(x));else if(y<0)Back();else Toggle();
 }
 Graphics g;
 Color ink=Color.FromArgb(26,36,50),blue=Color.FromArgb(0,111,217),gray=Color.FromArgb(93,105,120),white=Color.White;
 void Box(int x,int y,int w,int h,Color c){using(var b=new SolidBrush(c))g.FillRectangle(b,x,y,w,h);}
 void Txt(string t,int x,int y,int w,int h,int size,Color c,bool bold=false,bool center=false){
  var old=g.Save();g.ResetTransform();
  var bounds=Rectangle.FromLTRB((int)Math.Round(leftLCD+(x-16)*lcdW/324),(int)Math.Round(topLCD+(y-25)*lcdH/259),(int)Math.Round(leftLCD+(x+w-16)*lcdW/324),(int)Math.Round(topLCD+(y+h-25)*lcdH/259));
  int pixels=(int)Math.Round(size*Math.Max(.94*dpi,lcdW/146));
  using(var f=new Font("Microsoft YaHei UI",pixels,bold?FontStyle.Bold:FontStyle.Regular,GraphicsUnit.Pixel))
   TextRenderer.DrawText(g,t,f,bounds,c,TextFormatFlags.VerticalCenter|TextFormatFlags.EndEllipsis|TextFormatFlags.SingleLine|TextFormatFlags.NoPrefix|TextFormatFlags.NoPadding|(center?TextFormatFlags.HorizontalCenter:0));
  g.Restore(old);
 }
 void Fade(Rectangle r,Color a,Color b,bool oval=false){
  using(var brush=new LinearGradientBrush(r,a,b,88f)){if(oval)g.FillEllipse(brush,r);else g.FillRectangle(brush,r);}
 }
 void Cover(int id,int x,int y,int n){
  uint seed=2166136261;foreach(char c in (directory.Stations[id].ArtworkKey??Url(id)))seed=unchecked((seed^c)*16777619);
  var old=g.Save();g.TranslateTransform(x,y);g.ScaleTransform(n/128f,n/128f);g.SetClip(new Rectangle(0,0,128,128));
  Color bg=Color.FromArgb(20+(int)(seed%94),28+(int)(seed>>9)%65,50+(int)(seed>>17)%85);
  Color sun=Color.FromArgb(255,139+(int)(seed%106),68+(int)(seed>>14)%117);
  Fade(new Rectangle(0,0,128,128),bg,Color.FromArgb(12,20,44));
  using(var b=new SolidBrush(sun)){
   int pos=14+(int)(seed%51);
   switch(seed%4){
    case 0:g.FillPolygon(b,new Point[]{new Point(pos,68),new Point(pos+25,12),new Point(pos+53,68)});break;
    case 1:for(int i=0;i<8;i++)g.FillRectangle(b,pos+i*7,17+(i*13)%24,5,46);break;
    case 2:using(var ring=new Pen(sun,6))for(int i=0;i<3;i++)g.DrawEllipse(ring,pos+i*10,12+i*10,63-i*20,63-i*20);break;
    default:g.FillEllipse(b,pos,19,53,53);break;
   }
  }
  for(int j=0;j<17;j++){
   var pts=new PointF[65];
   for(int i=0;i<65;i++)pts[i]=new PointF(i*2,62+j*3+(float)(Math.Sin((i+j*.43+seed%89)*(.075+seed%10*.009))*12+Math.Cos(i*.22+j*.07)*4));
   using(var pen=new Pen(Color.FromArgb(230-j*8,135,245,232),1.4f))g.DrawLines(pen,pts);
  }
  g.Restore(old);
 }
 float CenterRatio {get{return Mini?.335f:Nano?.44f:.377f;}}
 void Disc(float radius,Color a,Color b){
  using(var fill=new LinearGradientBrush(new RectangleF(-radius,-radius,2*radius,2*radius),a,b,76f))
   g.FillEllipse(fill,-radius,-radius,radius*2,radius*2);
 }
 void Wheel(){
  var old=g.Save();float r=wheelR;
  g.TranslateTransform(Width/2f,wheelY);
  Color label=dark||Nano?white:Color.FromArgb(100,111,120);
  Disc(r+1.4f,Color.FromArgb(100,102,108),dark?Color.Gray:white);
  if(dark)Disc(r,Color.FromArgb(46,47,52),Color.FromArgb(18,19,21));
  else if(Nano)Disc(r,Color.FromArgb(183,184,190),Color.FromArgb(143,145,152));
  else Disc(r,Color.FromArgb(252,252,252),Color.FromArgb(229,230,231));
  float center=r*CenterRatio;
  Disc(center+1,Color.FromArgb(148,150,155),white);
  Disc(center,dark?Color.FromArgb(81,84,90):white,dark?Color.FromArgb(45,46,49):Mini||Nano?Color.FromArgb(232,233,235):Color.Silver);
  float d=r*(Mini?.835f:.805f),h=Math.Max(6,r*.112f);
  using(var brush=new SolidBrush(label)){
   using(var font=new Font("Arial",r*.154f,FontStyle.Bold,GraphicsUnit.Pixel))
   using(var fmt=new StringFormat{Alignment=StringAlignment.Center,LineAlignment=StringAlignment.Center})
    g.DrawString("MENU",font,brush,0,-d,fmt);
   // Solid transport symbols in device coordinates, independent of installed glyphs.
   g.FillPolygon(brush,new[]{new PointF(-1.16f*h,d-h/2),new PointF(-.19f*h,d),new PointF(-1.16f*h,d+h/2)});
   for(int i=0;i<2;i++)g.FillRectangle(brush,(.32f+.53f*i)*h,d-h/2,.265f*h,h);
   foreach(int dir in new[]{-1,1}){
    var state=g.Save();g.ScaleTransform(dir,1);
    for(int i=0;i<2;i++){
     float x=d+(-1.02f+i*.82f)*h;
     g.FillPolygon(brush,new[]{new PointF(x,-h/2),new PointF(x+.86f*h,0),new PointF(x,h/2)});
    }
    g.FillRectangle(brush,d+.68f*h,-h/2,.26f*h,h);g.Restore(state);
   }
  }
  g.Restore(old);
 }
 void DrawFront(){
  Box(16,25,324,259,white);
  Fade(new Rectangle(16,25,324,46),white,Color.FromArgb(204,216,229));
  Txt(now||history.Count>0?"◀":"FM",22,25,50,46,12,ink,true,true);
  if(now&&song!=null)Txt(song.Title,52,25,250,46,11,ink,true,true);
  else Txt(now?names[current]:L(page.title),62,25,232,46,now?11:13,ink,true,true);
  Txt(active?"▶":"♫",284,25,56,46,12,blue,true,true);
  if(now){
   var a=Row(current);
   if(art==null)DrawGenreFallback(current,24,85,119);
   else g.DrawImage(art,new Rectangle(24,85,119,119));
   if(song!=null){
    Txt(song.Artist.Length>0?song.Artist:names[current],154,71,182,39,11,ink,true);
    Txt(song.Artist.Length>0?names[current]:a[3]+" "+a[4]+"k",154,110,182,31,10,gray);
   }else{
   Txt(L("正在播放"),154,71,182,38,chinese?12:11,ink,true);
   Txt(a[2]+" "+a[3]+(a[4]=="0"?"":" "+a[4]+"k"),154,109,182,31,10,gray);
   }
   Txt(L(styles[genre[current]])+" ›",154,140,182,41,12,blue);
   Txt(IsFavorite(current)?"★ "+L("已收藏"):"☆ "+L("收藏"),154,181,182,41,12,blue);
   Box(33,229,290,6,Color.Gainsboro);if(vol>0)Box(33,229,290*vol/100,6,blue);
   Txt("◀",19,241,60,43,11,ink,true,true);Txt(L(state)+" "+vol+"%",79,241,198,43,chinese?12:11,blue,false,true);Txt("▶",277,241,60,43,11,ink,true,true);
  }else{
   if(search.Visible)Txt(search.Text+"│",24,71,310,43,13,ink);
   Box(216,TopY,124,243-TopY,Color.FromArgb(237,242,246));
   for(int i=0;i<Rows&&page.offset+i<page.Count;i++){
    int k=page.offset+i,y=TopY+i*43;bool selected=k==page.index;
    if(selected)Box(16,y,200,43,Color.FromArgb(0,94,192));
    string label=page.ids==null?page.labels[k]:names[page.ids[k]];
    if(page.title=="音乐风格")label=label.Split(new[]{"   "},StringSplitOptions.None)[0];
    if(page.ids==null)label=L(label);
    Txt(label,25,y,189,43,page.ids!=null||label.Length>10?11:label.Length>5?12:13,selected?white:ink);
   }
   if(page.Count==0)Txt(L(search.Visible?(search.TextLength>0?"无结果":"输入台名"):page.title=="我的收藏"?"暂无收藏":"无结果"),24,TopY,190,43,chinese?13:11,gray);
   int id=page.ids!=null&&page.Count>0?page.ids[page.index]:current>=0?current:Math.Min(page.index+1,names.Length-1);
   if(page.title=="音乐风格"){
    var key=page.labels[page.index].Split(new[]{"   "},StringSplitOptions.None)[0];
    id=Math.Max(0,Array.IndexOf(genre,(byte)styles.IndexOf(key)));
   }
   if(page.groups!=null)id=page.groups[page.index].Stations[0];
   int n=search.Visible?75:109;
   Cover(id,278-n/2,TopY+5,n);
   string caption=page.title=="音乐风格"?page.labels[page.index].Split(new[]{"   "},StringSplitOptions.None).Last()+(chinese?" 台":""):history.Count==0?names.Length.ToString("N0"):styles[genre[id]];
   if(page.groups!=null)caption=page.groups[page.index].Stations.Length+(chinese?" 台":"");
   if(!search.Visible)Txt(L(caption),217,TopY+114,122,30,10,ink,false,true);
   if(page.Count>Rows)Txt("◀    ▶",216,208,124,35,10,blue,false,true);
   Box(16,243,324,41,Color.FromArgb(222,229,237));
   string count=(page.Count==0?0:page.index+1)+"/"+page.Count;
   string footer=L(current<0?"选择电台":state);
   if(page.ids!=null&&page.Count>0){var a=Row(id);footer=a[2]+" "+a[3]+(a[4]=="0"?"":" "+a[4]+"k");}
   Txt(count,23,243,144,41,11,ink);Txt(footer,168,243,169,41,11,ink,false,true);
  }
 }
 void OfflinePlaybackCheck(string address){
  Uri uri;
  if(!RadioStation.ValidUrl(address)||!Uri.TryCreate(address,UriKind.Absolute,out uri)||!uri.IsLoopback){
   Environment.ExitCode=2;Close();return;
  }
  int id=directory.Add(new RadioStation{Name="Local synthetic tone",Url=address,Country="--",Codec="WAV",Bitrate="0",Genre="其他 · 待标注",Custom=true});
  Reindex();queue=new[]{id};track=0;Play();
  int elapsed=0;
  var probe=new Timer{Interval=1000};
  probe.Tick+=(s,e)=>{
   elapsed++;
   bool success=backend!=null&&backend.Status==StreamStatus.Playing;
   if(success||elapsed>=25||!active){
    probe.Stop();probe.Dispose();
    string outcome=(success?"PASS ":"FAIL ")+backendName+" "+state+" "+elapsed+"s";
    File.WriteAllText("offline-playback-report.txt",outcome);
    Environment.ExitCode=success?0:1;Stop("已停止");Close();
   }
  };
  probe.Start();
 }
 void Smoke(){
  Action<string> capture=file=>{using(var b=new Bitmap(Width,Height)){
    DrawToBitmap(b,ClientRectangle);
    using(var crop=new Bitmap(Width,Height))using(var c=Graphics.FromImage(crop)){
     c.SetClip(Region,CombineMode.Replace);c.DrawImageUnscaled(b,0,0);crop.Save(file+".png");
    }
   }};
  capture(chinese?"startup-zh":"startup-en");
  enItem.PerformClick();
  options.Items[6].PerformClick();capture("nano");options.Items[4].PerformClick();capture("ipod");options.Items[5].PerformClick();capture("mini");
  ((ToolStripMenuItem)options.Items[2]).PerformClick();capture("dark");
  ((ToolStripMenuItem)options.Items[1]).PerformClick();
  if(!TopMost||!dark)throw new Exception("options");
  options.Items[0].PerformClick();if(Visible||!tray.Visible)throw new Exception("tray");
  Reveal();if(!Visible||tray.Visible)throw new Exception("show");
  options.Items[1].PerformClick();options.Items[2].PerformClick();
  capture("home");
  zhItem.PerformClick();capture("mini-zh");
  if(!chinese||!zhItem.Checked||File.ReadAllText(LanguageFile)!="zh-CN")throw new Exception("language");
  enItem.PerformClick();
  Func<int,int,MouseEventArgs> mouse=(x,y)=>new MouseEventArgs(MouseButtons.Left,1,(int)Math.Round(x<30?2:y<280?leftLCD+(x-16)*lcdW/324:Width/2f+(x-178)*wheelR/110),(int)Math.Round(y<280?topLCD+(y-25)*lcdH/259:wheelY+(y-433)*wheelR/131),0);
  OnMouseDown(mouse(15,290));if(!moving)throw new Exception("drag");OnMouseUp(mouse(15,290));
  OnMouseDown(mouse(64,92));
  capture("styles");zhItem.PerformClick();capture("styles-zh");enItem.PerformClick();OnMouseDown(mouse(178,330));
  OnMouseMove(mouse(280,433));
  OnMouseUp(mouse(280,433));
  if(page.index<5||page.index>6)throw new Exception("wheel");
  Message msg=new Message();ProcessCmdKey(ref msg,Keys.Right);MoveBy(7);capture("list");
  ProcessCmdKey(ref msg,Keys.Left);Back();
  CheckBrowse(capture);
  SetIndex(4);SelectRow();search.Text="Groove Salad";capture("find");
  var t=new Timer(){Interval=4000};int n=0;var p=Process.GetCurrentProcess();
  t.Tick+=(s,e)=>{
   p.Refresh();File.AppendAllText("report.txt",n+" "+p.WorkingSet64+" "+p.PrivateMemorySize64+" "+p.TotalProcessorTime+" "+state+" "+(relay==null?"direct":"relay")+" "+(song==null?"-":song.Raw)+" "+coverSource+" "+(backend==null?"":backend.Name+" "+backend.Status)+"\r\n");
   if(n==1){queue=All().Where(i=>Url(i)=="http://stream.radioparadise.com/mp3-128").ToArray();if(queue.Length==0)queue=page.ids;else queue=queue.Concat(page.ids.Where(i=>Url(i).Contains("ice6.somafm.com/groovesalad-128-mp3"))).Concat(page.ids.Where(i=>i!=queue[0])).ToArray();Play();}
   if(n==5){capture("playing");zhItem.PerformClick();capture("playing-zh");
    options.Items[6].PerformClick();capture("nano-zh");enItem.PerformClick();capture("nanoplay");
    OnMouseDown(mouse(178,539));OnMouseUp(mouse(178,539));if(active)throw new Exception("stop");
    OnMouseDown(mouse(178,539));OnMouseUp(mouse(178,539));if(!active)throw new Exception("reconnect");}
   if(n==7){Skip(1);MoveBy(-1);}if(n==14)capture("second");if(++n==15){zhItem.PerformClick();Close();}
  };t.Start();
 }
}
