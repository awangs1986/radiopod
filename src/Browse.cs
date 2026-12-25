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
 readonly Dictionary<string,string[]> localeLabels=new Dictionary<string,string[]>();
 void LoadEmbeddedLanguages(){
  using(var raw=Assembly.GetExecutingAssembly().GetManifestResourceStream("locales.tsv"))
  using(var reader=new StreamReader(raw,Encoding.UTF8)){
   string line;while((line=reader.ReadLine())!=null){var a=line.Split('\t');if(a.Length==4)localeLabels[a[0]+"/"+a[1]]=new[]{a[2],a[3]};}
  }
  using(var raw=Assembly.GetExecutingAssembly().GetManifestResourceStream("browse.gz"))
  using(var reader=new BinaryReader(new GZipStream(raw,CompressionMode.Decompress))){
   ReadGroups(reader);
   foreach(var group in ReadGroups(reader)){
    string key=group.Key.Substring("language/".Length);
    if(key=="--")continue;
    foreach(int id in group.Stations){
     var station=directory.Stations[id];
     station.Languages=String.IsNullOrEmpty(station.Languages)?key:station.Languages+","+key;
    }
   }
  }
 }
 static string LanguageCode(string value){
  string code=(value??"").Trim().ToLowerInvariant();
  switch(code){
   case "eng":return "en";case "jpn":return "ja";case "zho":case "chi":case "cmn":return "zh";
   case "deu":case "ger":return "de";case "fra":case "fre":return "fr";case "spa":return "es";
   case "por":return "pt";case "rus":return "ru";case "ita":return "it";case "kor":return "ko";
   case "ara":return "ar";case "hin":return "hi";case "tur":return "tr";case "pol":return "pl";
   case "nld":case "dut":return "nl";case "ces":case "cze":return "cs";case "ell":case "gre":return "el";
   case "ron":case "rum":return "ro";case "swe":return "sv";case "nor":return "no";case "dan":return "da";
   case "fin":return "fi";case "ukr":return "uk";case "tha":return "th";case "vie":return "vi";
   case "ind":return "id";case "heb":return "he";case "fas":case "per":return "fa";
   default:return code;
  }
 }
 StationGroup[] BuildGroups(bool byCountry){
  var map=new Dictionary<string,List<int>>();
  string prefix=byCountry?"region/":"language/";
  foreach(int id in All()){
   var s=directory.Stations[id];
   var codes=byCountry?new[]{s.Country}:directory.Members(id).SelectMany(j=>(directory.Stations[j].Languages??"").Split(',')).Select(LanguageCode).ToArray();
   var keys=codes.Select(c=>prefix+(c??"").Trim().ToLowerInvariant()).Select(k=>byCountry?prefix+k.Substring(prefix.Length).ToUpperInvariant():k)
    .Where(localeLabels.ContainsKey).Distinct().ToArray();
   if(keys.Length==0)keys=new[]{prefix+"--"};
   foreach(string key in keys){List<int> list;if(!map.TryGetValue(key,out list)){list=new List<int>();map[key]=list;}list.Add(id);}
  }
  var result=new List<StationGroup>();
  foreach(var pair in map.OrderBy(p=>p.Key.EndsWith("--")).ThenByDescending(p=>p.Value.Count).ThenBy(p=>p.Key)){
   string[] labels;if(!localeLabels.TryGetValue(pair.Key,out labels))labels=new[]{"Unknown","未标注"};
   var g=new StationGroup{Key=pair.Key,EnglishName=labels[0],ChineseName=labels[1],Stations=pair.Value.ToArray()};
   groupNames[g.Key]=g;result.Add(g);
  }
  return result.ToArray();
 }
 void Browse(bool byCountry){
  if(countries==null)countries=BuildGroups(true);
  if(languages==null)languages=BuildGroups(false);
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
   if(All().Any(i=>seen[i]==0||(menu==1&&seen[i]!=1)))throw new InvalidDataException("Incomplete coverage");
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
