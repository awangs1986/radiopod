using System;
using System.IO;
using System.IO.Compression;
using System.Reflection;
using System.Linq;
using System.Text;
using System.Collections.Generic;

partial class Pod {
 // These are stable keys, not translated labels. Both lists can stay open
 // across language changes without rebuilding the current playback queue.
 sealed class StationGroup {
  public string Key, EnglishName, ChineseName;
  public int[] Stations;
 }
 readonly Dictionary<string,StationGroup> groupNames=new Dictionary<string,StationGroup>();
 StationGroup[] countries,languages;
 StationGroup[] ReadGroups(BinaryReader reader){
  var groups=new StationGroup[reader.ReadInt32()];
  for(int i=0;i<groups.Length;i++){
   int length=reader.ReadInt32(),count=reader.ReadInt32();
   var label=Encoding.UTF8.GetString(reader.ReadBytes(length)).Split('\t');
   var ids=new int[count];
   var bytes=reader.ReadBytes(count*sizeof(int));
   Buffer.BlockCopy(bytes,0,ids,0,count*sizeof(int));
   var entry=new StationGroup{Key=label[0],EnglishName=label[1],ChineseName=label[2],Stations=ids};
   groupNames.Add(entry.Key,entry);
   groups[i]=entry;
  }
  return groups;
 }
 void Browse(bool byCountry){
  if(countries==null){
   using(var raw=Assembly.GetExecutingAssembly().GetManifestResourceStream("browse.gz"))
   using(var reader=new BinaryReader(new GZipStream(raw,CompressionMode.Decompress))){
    countries=ReadGroups(reader);
    languages=ReadGroups(reader);
   }
  }
  var groups=byCountry?countries:languages;
  Push(new Page{
   title=byCountry?"国家/地区":"语言",
   groups=groups,labels=groups.Select(g=>g.Key).ToArray(),
   action=k=>Albums(groups[k].Key,groups[k].Stations)
  });
 }
 void CheckBrowse(Action<string> capture){
  foreach(int menu in new[]{1,2}){
   SetIndex(menu);SelectRow();
   var seen=new int[names.Length];
   foreach(var group in page.groups){
    int previous=-1;
    foreach(int id in group.Stations){
     if(id<=previous||id>=names.Length)throw new InvalidDataException(group.Key);
     if(menu==1&&!group.Key.EndsWith("--")&&group.Key!="region/"+Row(id)[2])
      throw new InvalidDataException("Country mismatch");
     previous=id;seen[id]++;
    }
   }
   if(seen.Any(n=>n==0||(menu==1&&n!=1)))throw new InvalidDataException("Incomplete coverage");
   string key=menu==1?"region/CN":"language/zh";
   int index=Array.IndexOf(page.labels,key);
   if(index<0)throw new InvalidDataException(key);
   SetIndex(index);
   string shot=menu==1?"countries":"languages";
   capture(shot);zhItem.PerformClick();capture(shot+"-zh");
   SelectRow();
   if(page.Count!=groupNames[key].Stations.Length||L(page.title)!=(menu==1?"中国":"中文"))
    throw new Exception("Wrong station group");
   capture(shot+"-stations");enItem.PerformClick();
   if(L(page.title)!=(menu==1?"China":"Chinese"))throw new Exception("Wrong group title");
   Back();if(page.index!=index)throw new Exception("Lost selection");Back();
   File.AppendAllText("report.txt",shot+" coverage="+seen.Length+" multi="+seen.Count(n=>n>1)+"\r\n");
  }
 }
}
