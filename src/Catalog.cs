using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Net;
using System.Text;
using System.Text.RegularExpressions;
using System.Web.Script.Serialization;

// Directory records are distinct streams. Station identity is separate from a URL:
// Radio Browser UUIDs and exact historical URL aliases survive a refresh.
public sealed class RadioStation {
 public string Name, Country, Codec, Bitrate, Url, Uuid, Homepage, Languages, Tags, OriginalUrl, Changed;
 public string Genre, State, ArtworkKey;
 public List<string> Aliases=new List<string>();
 public bool Custom;
 public bool Available=true;
 [ScriptIgnore] public string Key {get{return String.IsNullOrEmpty(Uuid)?Url:"uuid:"+Uuid;}}
 public string[] Row(string genre){return new[]{Name,genre,Country,Codec,Bitrate,Url};}
 public IEnumerable<string> Keys(){
  if(!String.IsNullOrEmpty(Uuid))yield return "uuid:"+Uuid;
  if(!String.IsNullOrEmpty(Url))yield return Url;
  if(!String.IsNullOrEmpty(OriginalUrl))yield return OriginalUrl;
  if(Aliases!=null)foreach(var alias in Aliases)if(!String.IsNullOrEmpty(alias))yield return alias;
 }
 public static bool ValidUrl(string value){
  Uri uri;
  return !String.IsNullOrWhiteSpace(value)&&value.Length<=4096&&!value.Any(Char.IsWhiteSpace)&&
   Uri.TryCreate(value,UriKind.Absolute,out uri)&&(uri.Scheme=="http"||uri.Scheme=="https")&&
   !String.IsNullOrEmpty(uri.Host)&&String.IsNullOrEmpty(uri.UserInfo);
 }
}
internal sealed class RadioDirectory {
 public readonly List<RadioStation> Stations=new List<RadioStation>();
 readonly Dictionary<string,int> keys=new Dictionary<string,int>(StringComparer.Ordinal);
 int[] primary=new int[0];
 Dictionary<int,List<int>> groups=new Dictionary<int,List<int>>();
 static string Normalize(string value){return Regex.Replace((value??"").ToLowerInvariant(),@"[^\p{L}\p{N}]+"," ").Trim();}
 static string GroupKey(RadioStation s){
  // Only combine independently listed streams when their broadcaster homepage,
  // country and normalized name agree. No fuzzy name-only matches.
  Uri homepage;
  if(s.Custom||s.Country=="--"||String.IsNullOrWhiteSpace(s.Homepage)||!Uri.TryCreate(s.Homepage,UriKind.Absolute,out homepage)
     ||(homepage.Scheme!="http"&&homepage.Scheme!="https"))return "";
  string n=Regex.Replace(Normalize(s.Name),@"(?:\s+(?:\d+\s*(?:kbps|kbit|k)|mp3|aac|aacp|wma|flac|opus))+$","").Trim();
  if(n.Length<3)return "";
  return homepage.Host.ToLowerInvariant()+homepage.AbsolutePath.TrimEnd('/')+"|"+s.Country+"|"+n;
 }
 public int Add(RadioStation s){
  int i=Stations.Count;
  Stations.Add(s);
  foreach(string k in s.Keys())if(!keys.ContainsKey(k))keys[k]=i;
  return i;
 }
 public int Find(string key){int id;return key!=null&&keys.TryGetValue(key,out id)?id:-1;}
 public int Merge(RadioStation s){
  // UUID takes precedence; URL is used to migrate the old embedded catalog.
  int i=Find(s.Key);
  if(i<0)i=Find(s.Url);
  if(i<0)i=Find(s.OriginalUrl);
  if(i<0&&s.Aliases!=null)foreach(var alias in s.Aliases){i=Find(alias);if(i>=0)break;}
  if(i<0){return Add(s);}
  var old=Stations[i];
  // An exact URL may describe multiple independent directory entries. Preserve
  // both UUID aliases rather than losing a favorite after directory refresh.
  s.Aliases=old.Keys().Concat(s.Keys()).Where(x=>x!=s.Key&&x!=s.Url)
   .Distinct(StringComparer.Ordinal).Take(128).ToList();
  if(String.IsNullOrEmpty(s.Genre)||(s.Genre=="其他 · 待标注"&&!String.IsNullOrEmpty(old.Genre)))s.Genre=old.Genre;
  if(String.IsNullOrEmpty(s.Languages))s.Languages=old.Languages;
  s.ArtworkKey=old.ArtworkKey??old.Url;
  Stations[i]=s;
  foreach(var key in s.Keys())keys[key]=i;
  return i;
 }
 public void Index(){
  primary=new int[Stations.Count];groups=new Dictionary<int,List<int>>();
  var seen=new Dictionary<string,int>(StringComparer.Ordinal);
  var urls=new Dictionary<string,int>(StringComparer.Ordinal);
  int[] parent=Enumerable.Range(0,Stations.Count).ToArray();
  Func<int,int> root=null;root=i=>{while(parent[i]!=i){parent[i]=parent[parent[i]];i=parent[i];}return i;};
  Action<int,int> union=(a,b)=>{int x=root(a),y=root(b);if(x!=y)parent[Math.Max(x,y)]=Math.Min(x,y);};
  for(int i=0;i<Stations.Count;i++){
   var station=Stations[i];string group=GroupKey(station);int first;
   if(group!=""){if(seen.TryGetValue(group,out first))union(i,first);else seen[group]=i;}
   if(urls.TryGetValue(station.Url,out first))union(i,first);else urls[station.Url]=i;
  }
  for(int i=0;i<Stations.Count;i++){
   int first=root(i);
   if(!groups.ContainsKey(first))groups[first]=new List<int>();
   groups[first].Add(i);primary[i]=first;
  }
  // Prefer a checked, available stream as the presented representative.
  var next=new Dictionary<int,List<int>>();
  foreach(var list in groups.Values){
   int first=list.FirstOrDefault(i=>Stations[i].Available);
   if(!list.Contains(first)||!Stations[first].Available)first=list[0];
   next[first]=list;
   foreach(var i in list)primary[i]=first;
  }
  groups=next;
 }
 public int Primary(int i){return primary[i];}
 public IEnumerable<int> Visible(){return Enumerable.Range(0,Stations.Count).Where(i=>Primary(i)==i);}
 public IEnumerable<int> Members(int i){return groups[Primary(i)];}
 public IEnumerable<string> IdentityKeys(int i){return Members(i).SelectMany(j=>Stations[j].Keys()).Distinct(StringComparer.Ordinal);}
 public int[] Alternatives(int i){return Members(i).OrderBy(j=>j==i?0:Stations[j].Available?1:2).GroupBy(j=>Stations[j].Url,StringComparer.Ordinal).Select(g=>g.First()).ToArray();}
}

internal static class RadioCache {
 const int MaxRecords=150000;
 static JavaScriptSerializer Json(){return new JavaScriptSerializer{MaxJsonLength=32*1024*1024,RecursionLimit=32};}
 public static void AtomicText(string path,Action<string> write){
  Directory.CreateDirectory(Path.GetDirectoryName(path));
  string temp=path+"."+Guid.NewGuid().ToString("N")+".tmp";
  try{
   write(temp);
   if(File.Exists(path))File.Replace(temp,path,null);else File.Move(temp,path);
  }finally{if(File.Exists(temp))File.Delete(temp);}
 }
 public static List<RadioStation> Load(string path,out DateTime updated){DateTime full;return Load(path,out updated,out full);}
 static List<RadioStation> Load(string path,out DateTime updated,out DateTime full){
  updated=full=DateTime.MinValue;
  var rows=new List<RadioStation>();
  if(!File.Exists(path))return rows;
  using(var raw=File.OpenRead(path))
  using(var reader=new StreamReader(new GZipStream(raw,CompressionMode.Decompress),Encoding.UTF8)){
   var header=(reader.ReadLine()??"").Split('\t');
   if(!DateTime.TryParse(header[0],null,System.Globalization.DateTimeStyles.RoundtripKind,out updated))throw new InvalidDataException("Invalid directory date");
   if(header.Length<2||!DateTime.TryParse(header[1],null,System.Globalization.DateTimeStyles.RoundtripKind,out full))full=DateTime.MinValue;
   var json=Json();string line;
   while((line=reader.ReadLine())!=null){
    if(rows.Count>=MaxRecords||line.Length>65536)throw new InvalidDataException("Directory too large");
    var r=json.Deserialize<RadioStation>(line);
    if(r==null||!RadioStation.ValidUrl(r.Url)||String.IsNullOrWhiteSpace(r.Name))throw new InvalidDataException("Invalid directory row");
    rows.Add(r);
   }
  }
  return rows;
 }
 public static void Save(string path,IEnumerable<RadioStation> rows,DateTime updated){Save(path,rows,updated,updated);}
 static void Save(string path,IEnumerable<RadioStation> rows,DateTime updated,DateTime full){
  AtomicText(path,temp=>{
   using(var raw=File.Create(temp))
   using(var writer=new StreamWriter(new GZipStream(raw,CompressionMode.Compress),Encoding.UTF8)){
    writer.WriteLine(updated.ToUniversalTime().ToString("o")+"\t"+full.ToUniversalTime().ToString("o"));
    var json=Json();foreach(var r in rows)writer.WriteLine(json.Serialize(r));
   }
  });
 }
 static string Value(Dictionary<string,object> row,string key){
  object result;return row.TryGetValue(key,out result)&&result!=null?Convert.ToString(result,System.Globalization.CultureInfo.InvariantCulture):"";
 }
 static string OneLine(string value,int max){string v=Regex.Replace(value??"",@"[\r\n\t\x00-\x1f]+"," ").Trim();return v.Length<=max?v:v.Substring(0,max);}
 static bool Yes(string v){return v=="1"||v.Equals("true",StringComparison.OrdinalIgnoreCase);}
 internal static RadioStation Parse(Dictionary<string,object> row){
  string uuid=Value(row,"stationuuid"),url=Value(row,"url_resolved"),original=Value(row,"url");
  Guid parsed;if(!Guid.TryParse(uuid,out parsed))return null;
  if(!RadioStation.ValidUrl(url))url=original;
  string name=OneLine(Value(row,"name"),90),codec=Value(row,"codec").ToUpperInvariant();
  if(name.Length==0||!RadioStation.ValidUrl(url))return null;
  string country=Value(row,"countrycode").ToUpperInvariant();
  if(country.Length!=2)country="--";
  bool supported=new[]{"MP3","AAC","AAC+","WMA","FLAC","OGG","OPUS"}.Contains(codec)||Yes(Value(row,"hls"));
  if(Yes(Value(row,"hls")))codec="HLS";
  return new RadioStation{Name=name,Uuid=parsed.ToString(),Url=url,OriginalUrl=RadioStation.ValidUrl(original)?original:"",
   Country=country,Codec=codec,Bitrate=OneLine(Value(row,"bitrate"),12),State=OneLine(Value(row,"state"),90),
   Homepage=OneLine(Value(row,"homepage"),512),Languages=OneLine(Value(row,"languagecodes"),256),
   Tags=OneLine(Value(row,"tags"),512),Changed=Value(row,"lastchangetime_iso8601"),
   Available=supported&&Yes(Value(row,"lastcheckok")),Genre=GenreFrom(Value(row,"tags")+" "+name)};
 }
 internal static string GenreFrom(string tags){
  string[] tests={"爵士:jazz|swing|bebop","古典:classical|opera|baroque","低保真:lofi|lo-fi","氛围:ambient|drone","轻松:chill|lounge|relax","蓝调:blues","嘻哈:hip hop|hip-hop|rap","灵魂与 R&B:soul|funk|rnb","金属:metal","独立与另类:indie|alternative","摇滚:rock","浩室:house","电子:electronic|techno|trance|dance","乡村:country","民谣:folk","雷鬼:reggae","拉丁:latin|salsa","影视与游戏:soundtrack|anime|game","日韩流行:k-pop|j-pop","华语流行:mandopop|cantopop","复古金曲:oldies|retro|80s|90s|00s","世界音乐:world|traditional","节日:christmas|holiday","流行:pop","资讯与谈话:news|talk|sport"};
  foreach(var test in tests){int p=test.IndexOf(':');if(Regex.IsMatch(tags,@"(?<![a-z])(?:"+test.Substring(p+1)+@")(?![a-z])",RegexOptions.IgnoreCase))return test.Substring(0,p);}
  return "其他 · 待标注";
 }
 static Dictionary<string,object>[] Request(string endpoint){
  Exception last=null;
  foreach(var host in new[]{"https://de1.api.radio-browser.info","https://nl1.api.radio-browser.info","https://at1.api.radio-browser.info"}){
   try{
    var req=(HttpWebRequest)WebRequest.Create(host+endpoint);req.UserAgent="radioPod/2.0 (https://github.com/awangs1986/radiopod)";
    req.Timeout=15000;req.ReadWriteTimeout=15000;req.AutomaticDecompression=DecompressionMethods.GZip|DecompressionMethods.Deflate;
    using(var response=req.GetResponse())using(var input=response.GetResponseStream())using(var buffer=new MemoryStream()){
     var bytes=new byte[16384];int n;
     while((n=input.Read(bytes,0,bytes.Length))>0){if(buffer.Length+n>16*1024*1024)throw new InvalidDataException("Directory response too large");buffer.Write(bytes,0,n);}
     return Json().Deserialize<Dictionary<string,object>[]>(Encoding.UTF8.GetString(buffer.ToArray()));
    }
   }catch(Exception ex){last=ex;}
  }
  throw new IOException("Radio Browser unavailable",last);
 }
 public static int Refresh(string path,Action<int> progress){return Refresh(path,progress,Request,DateTime.UtcNow);}
 internal static int Refresh(string path,Action<int> progress,Func<string,Dictionary<string,object>[]> request,DateTime now){
  DateTime prior,lastFull;List<RadioStation> cached;
  try{cached=Load(path,out prior,out lastFull);}catch(IOException){cached=new List<RadioStation>();prior=lastFull=DateTime.MinValue;}catch(ArgumentException){cached=new List<RadioStation>();prior=lastFull=DateTime.MinValue;}catch(InvalidOperationException){cached=new List<RadioStation>();prior=lastFull=DateTime.MinValue;}
  var directory=new RadioDirectory();foreach(var s in cached)directory.Merge(s);
  bool full=cached.Count==0||now-lastFull.ToUniversalTime()>TimeSpan.FromDays(14);
  if(!full){
   // Recent-change window, with overlap. If it cannot cover our last refresh,
   // fetch a full snapshot rather than silently skipping updates.
   var recent=request("/json/stations/lastchange/2000?hidebroken=false");
   DateTime oldest=DateTime.MaxValue;
   foreach(var raw in recent){var record=Parse(raw);if(record==null)continue;DateTime changed;
    if(DateTime.TryParse(record.Changed,null,System.Globalization.DateTimeStyles.AdjustToUniversal,out changed)&&changed<oldest)oldest=changed;
    directory.Merge(record);
   }
   full=recent.Length>=2000&&(oldest==DateTime.MaxValue||oldest>prior.ToUniversalTime().AddMinutes(-5));
   if(recent.Length==0)full=true;
  }
  if(full){
   var seen=new HashSet<string>(StringComparer.Ordinal);
   int offset=0;
   const int pageSize=2000;
   while(offset<MaxRecords){
    var page=request("/json/stations/search?hidebroken=false&order=url&limit="+pageSize+"&offset="+offset);
    int added=0;
    foreach(var raw in page){var r=Parse(raw);if(r!=null&&seen.Add(r.Uuid)){directory.Merge(r);added++;}}
    offset+=page.Length;if(progress!=null)progress(offset);
    if(page.Length<pageSize)break;
    if(added==0)throw new InvalidDataException("Directory paging made no progress");
   }
   if(offset>=MaxRecords||seen.Count<1000)throw new InvalidDataException("Incomplete directory snapshot");
   foreach(var record in directory.Stations)if(!seen.Contains(record.Uuid)&&!record.Keys().Any(k=>k.StartsWith("uuid:")&&seen.Contains(k.Substring(5))))record.Available=false;
  }
  if(directory.Stations.Count>MaxRecords)throw new InvalidDataException("Directory exceeds safe cache limit");
  Save(path,directory.Stations,now,full?now:lastFull);
  return directory.Stations.Count;
 }
}
