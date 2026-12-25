using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Text;

// Small packed derivative assets; the editable SVG sources are in artwork/.
// No SVG renderer, new DLL, disk write or network request is required at run time.
internal sealed class GenreCoverBank {
 static readonly Dictionary<string,string> Slugs=new Dictionary<string,string>{
  {"爵士","jazz"},{"古典","classical"},{"低保真","lofi"},{"氛围","ambient"},{"轻松","chill"},
  {"蓝调","blues"},{"嘻哈","hiphop"},{"灵魂与 R&B","soul"},{"金属","metal"},{"独立与另类","indie"},
  {"摇滚","rock"},{"浩室","house"},{"电子","electronic"},{"乡村","country"},{"民谣","folk"},{"雷鬼","reggae"},
  {"拉丁","latin"},{"影视与游戏","soundtracks"},{"日韩流行","jkpop"},{"华语流行","cpop"},
  {"复古金曲","oldies"},{"世界音乐","world"},{"节日","holiday"},{"流行","pop"},{"福音与宗教","faith"},
  {"资讯与谈话","talk"},{"综合音乐","variety"},{"其他 · 待标注","unclassified"}
 };
 readonly Dictionary<string,byte[]> images;
 GenreCoverBank(Dictionary<string,byte[]> data){images=data;}
 public int Count{get{return images.Count;}}
 public static IEnumerable<string> Genres{get{return Slugs.Keys;}}
 public static string Key(string genre,string station){
  string slug;
  if(genre==null||!Slugs.TryGetValue(genre,out slug))slug="unclassified";
  // Stable colorway per station; do not reshuffle each repaint. FNV-1a
  // matches the style of the previous station-generated artwork seed.
  uint hash=2166136261;
  foreach(char c in station??"")hash=unchecked((hash^c)*16777619);
  return slug+((hash&1)==0?"-a":"-b");
 }
 public byte[] Find(string key){
  byte[] image;
  return images.TryGetValue(key,out image)?image:null;
 }
 public static GenreCoverBank Load(Stream resource){
  if(resource==null)throw new InvalidDataException("Missing fallback cover bundle");
  var images=new Dictionary<string,byte[]>(StringComparer.Ordinal);
  using(var reader=new BinaryReader(new GZipStream(resource,CompressionMode.Decompress),Encoding.ASCII)){
   int count=reader.ReadInt32();
   if(count<1||count>128)throw new InvalidDataException("Invalid cover count");
   int total=0;
   for(int i=0;i<count;i++){
    int keyLength=reader.ReadInt32(),size=reader.ReadInt32();
    if(keyLength<1||keyLength>64||size<4||size>131072||(total+=size)>4*1024*1024)
     throw new InvalidDataException("Invalid cover record");
    var keyBytes=reader.ReadBytes(keyLength);var image=reader.ReadBytes(size);
    if(keyBytes.Length!=keyLength||image.Length!=size||image[0]!=255||image[1]!=216||image[size-2]!=255||image[size-1]!=217)
     throw new InvalidDataException("Invalid JPEG cover");
    var key=Encoding.ASCII.GetString(keyBytes);
    if(images.ContainsKey(key))throw new InvalidDataException("Duplicate cover key");
    images.Add(key,image);
   }
   if(reader.BaseStream.ReadByte()!=-1)throw new InvalidDataException("Unexpected trailing cover data");
  }
  return new GenreCoverBank(images);
 }
}
