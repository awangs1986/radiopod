using System;
using System.IO;
using System.Text;

// Compile alongside src/*.cs with /main:MetadataChecks for a Windows-only check.
class MetadataChecks {
 static byte[] Segment(string metadata){
  var buf=Encoding.UTF8.GetBytes(metadata);
  int blocks=(buf.Length+15)/16;
  using(var stream=new MemoryStream()){
   stream.Write(new byte[]{1,2,3,4,(byte)blocks},0,5);
   stream.Write(buf,0,buf.Length);
   stream.SetLength(5+blocks*16);
   return stream.ToArray();
  }
 }
 static void Check(bool ok){if(!ok)throw new Exception("Metadata check failed");}
 static void Main(string[] args){
  using(var icy=new Icy("https://example.com",true))
  using(var audio=new MemoryStream()){
   icy.Pump(new MemoryStream(Segment("StreamTitle='Leonard Cohen - I\u0027m Your Man';StreamUrl='https://example.com/cover.jpg';")),audio,4);
   Check(icy.Latest.Title=="I'm Your Man"&&icy.Latest.Artist=="Leonard Cohen"&&icy.Latest.Image.EndsWith("cover.jpg"));
   var first=icy.Latest;
   icy.Pump(new MemoryStream(Segment("")),audio,4);
   Check(icy.Latest==first);
   icy.Pump(new MemoryStream(Segment("StreamTitle='歌手 – 新歌';")),audio,4);
   Check(icy.Latest.Title=="新歌"&&icy.Latest.Artist=="歌手"&&icy.Latest.Image=="");
   icy.Pump(new MemoryStream(Segment("StreamTitle='';")),audio,4);
   Check(icy.Latest==null&&audio.Length==16);
   icy.Pump(new MemoryStream(new byte[]{1,2,3,4,0,5,6}),audio,0);
   Check(audio.Length==23);
  }
  Console.WriteLine("ICY track change, UTF-8, blank, no metadata, audio preservation OK");
  if(args.Length>0)Pod.ArchiveCheck();
 }
}
partial class Pod {
 public static void ArchiveCheck(){
  System.Net.ServicePointManager.SecurityProtocol=System.Net.SecurityProtocolType.Tls12;
  using(var form=new Pod(false)){
   form.wanted=new Icy.Song("Eguana - Moonshot","");
   var result=form.FindCover(form.wanted);
   if(result==null)throw new Exception("No archive cover");
   using(var img=System.Drawing.Image.FromStream(new MemoryStream(result)))Console.WriteLine("Archive cover: "+img.Width+"x"+img.Height);
  }
 }
}
