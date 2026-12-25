using System;
using System.Linq;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Drawing;
using System.Drawing.Imaging;
using System.Drawing.Drawing2D;
using System.Text;
using System.Text.RegularExpressions;
using System.Security.Cryptography;
using System.Threading;
using System.Web.Script.Serialization;

partial class Pod {
 Bitmap art;
 volatile Icy.Song wanted;
 readonly object coverLock=new object();
 DateTime nextQuery;
 string coverSource="fallback";
 void UpdateSong(Icy.Song value){
  if(song==value)return;
  bool same=value!=null&&song!=null&&value.Raw==song.Raw;
  song=value;RecordSong(value);tip.SetToolTip(this,"");
  if(!same||art==null){
   wanted=value;
   if(art!=null){art.Dispose();art=null;}
   coverSource="fallback";
   if(value!=null)ThreadPool.QueueUserWorkItem(delegate { LoadArtwork(value); });
  }
  Invalidate();
 }
 void LoadArtwork(Icy.Song value){
  // Serialize downloads, discard results after a track change or stop.
  lock(coverLock){
   if(value!=wanted)return;
   try{
    string key;
    using(var hash=SHA256.Create())key=BitConverter.ToString(hash.ComputeHash(
     Encoding.UTF8.GetBytes(value.Raw+"\n"+value.Image))).Replace("-","");
    var dir=new DirectoryInfo(Path.Combine(folder,"covers"));
    string path=Path.Combine(dir.FullName,key+".jpg");
    string origin="cache";
    byte[] jpeg=null;
    if(File.Exists(path))jpeg=File.ReadAllBytes(path);
    if(jpeg==null){
     byte[] image=null;
     Uri link;
     if(Uri.TryCreate(value.Image,UriKind.Absolute,out link)&&link.Host=="img.radioparadise.com"&&
       link.AbsolutePath.StartsWith("/covers/")){
      image=Fetch("https://img.radioparadise.com"+link.AbsolutePath);
      origin="station";
     }
     if(image==null&&wanted==value){
      image=FindCover(value);origin="archive";
     }
     if(image==null||wanted!=value)return;
     using(var input=new MemoryStream(image))
     using(var original=Image.FromStream(input,false,true))
     using(var thumb=new Bitmap(160,160))
     using(var output=new MemoryStream()){
      if(original.Width>3000||original.Height>3000)return;
      using(var graphics=Graphics.FromImage(thumb)){
       graphics.InterpolationMode=InterpolationMode.HighQualityBicubic;
       graphics.DrawImage(original,0,0,160,160);
      }
      thumb.Save(output,ImageFormat.Jpeg);jpeg=output.ToArray();
     }
     try{
      dir.Create();File.WriteAllBytes(path,jpeg);
      foreach(var file in dir.GetFiles("*.jpg").Where(f=>Regex.IsMatch(f.Name,@"^[0-9A-F]{64}\.jpg$")).OrderByDescending(f=>f.LastWriteTimeUtc).Skip(64))file.Delete();
     }catch(IOException){}catch(UnauthorizedAccessException){}
    }
    if(wanted!=value)return;
    BeginInvoke(new Action(delegate{
     if(song!=value||IsDisposed||PoweringOff)return;
     try{
      using(var stream=new MemoryStream(jpeg))
      using(var img=Image.FromStream(stream)){
       art=new Bitmap(img);coverSource=origin;
      }
      if(now)Invalidate();
     }catch(Exception){/* Keep the generated sleeve if decoding fails. */}
    }));
   }catch(Exception){/* A missing cover must never interrupt the broadcast. */}
  }
 }
 static byte[] Fetch(string url,bool retry=true){
  try{
   var req=(HttpWebRequest)WebRequest.Create(url);
   req.UserAgent="radioPod/1.0 (https://github.com/awangs1986/radiopod)";
   req.Timeout=18000;req.ReadWriteTimeout=15000;req.MaximumAutomaticRedirections=5;
   req.AutomaticDecompression=DecompressionMethods.GZip|DecompressionMethods.Deflate;
   using(var response=req.GetResponse())
   using(var stream=response.GetResponseStream())
   using(var data=new MemoryStream()){
    var buf=new byte[8192];int n;
    while((n=stream.Read(buf,0,buf.Length))>0){
     if(data.Length+n>2097152)return null;
     data.Write(buf,0,n);
    }
    return data.Length==0?null:data.ToArray();
   }
  }catch(WebException ex){
    var response=ex.Response as HttpWebResponse;
    if(response!=null){
     var status=(int)response.StatusCode;
     response.Close();
     if(retry&&status==503){Thread.Sleep(3500);return Fetch(url,false);}
    }
    return null;}
   catch(IOException){return null;}
 }
 static string Clean(string s){return Regex.Replace(s.ToLowerInvariant(),@"[^\p{L}\p{N}]","");}
 static string Term(string s){return "\""+s.Replace("\\"," ").Replace("\""," ")+"\"";}
 static IEnumerable<Dictionary<string,object>> Items(Dictionary<string,object> obj,string key){
  object list;if(!obj.TryGetValue(key,out list)||!(list is System.Collections.IEnumerable))yield break;
  foreach(var item in (System.Collections.IEnumerable)list)yield return (Dictionary<string,object>)item;
 }
 byte[] FindCover(Icy.Song value){
  if(value.Artist.Length==0||value.Artist.Length>100||value.Title.Length>160||
     Clean(value.Title)==""||Clean(value.Artist)=="")return null;
  int delay=(int)(nextQuery-DateTime.UtcNow).TotalMilliseconds;
  if(delay>0)Thread.Sleep(Math.Min(delay,1200));
  if(value!=wanted)return null;
  nextQuery=DateTime.UtcNow.AddMilliseconds(1200);
  string query="recording:"+Term(value.Title)+" AND artist:"+Term(value.Artist);
  byte[] result=Fetch("https://musicbrainz.org/ws/2/recording/?query="+Uri.EscapeDataString(query)+"&fmt=json&limit=2");
  if(result==null||wanted!=value)return null;
  var json=new JavaScriptSerializer().Deserialize<Dictionary<string,object>>(Encoding.UTF8.GetString(result));
  var attempted=new HashSet<Guid>();
  foreach(var rec in Items(json,"recordings")){
   if(Clean((string)rec["title"])!=Clean(value.Title)||
      !Items(rec,"artist-credit").Any(c=>Clean((string)c["name"])==Clean(value.Artist)))continue;
   foreach(var release in Items(rec,"releases")){
    if(wanted!=value||attempted.Count>=2)return null;
    Guid id;
    if(!Guid.TryParse((string)release["id"],out id)||!attempted.Add(id))continue;
    var image=Fetch("https://coverartarchive.org/release/"+id+"/front-250");
    if(image!=null)return image;
   }
  }
  return null;
 }
}
