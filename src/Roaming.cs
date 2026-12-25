using System;
using System.Collections.Generic;
using System.Linq;

internal sealed class RoamingResult {
 public string Title;
 public int[] Stations;
}
internal static class RoamingRules {
 static bool ContainsAny(string value,params string[] pieces){return pieces.Any(p=>(value??"").IndexOf(p,StringComparison.OrdinalIgnoreCase)>=0);}
 public static string[] Labels(Func<string,string> localTime){
  return new[]{"世界随机","东京电台 "+localTime("Tokyo Standard Time"),"纽约爵士 "+localTime("Eastern Standard Time"),
   "欧洲古典 "+localTime("W. Europe Standard Time"),"90年代金曲","深夜放松","游戏与影视","按当地夜晚"};
 }
 public static RoamingResult Select(RadioDirectory directory,IEnumerable<int> all,Func<int,string> genre,int kind,Func<string,string> localTime,Random rng){
  var labels=Labels(localTime);if(kind<0||kind>=labels.Length)throw new ArgumentOutOfRangeException("kind");
  var source=all.Where(i=>directory.Stations[i].Available).Distinct().ToArray();
  IEnumerable<int> chosen=source;string title=labels[kind];
  Func<int,RadioStation> station=i=>directory.Stations[i];
  switch(kind){
   case 0:
    // One randomly selected candidate per country; the caller shuffles these.
    chosen=source.GroupBy(i=>station(i).Country).Select(g=>g.ToArray()).Select(g=>g[rng.Next(g.Length)]);
    break;
   case 1:
    chosen=source.Where(i=>station(i).Country=="JP"&&ContainsAny(station(i).Name+" "+station(i).State,"Tokyo","東京","东京")).ToArray();
    if(!chosen.Any()){chosen=source.Where(i=>station(i).Country=="JP");title="日本电台 "+localTime("Tokyo Standard Time");}
    break;
   case 2:
    chosen=source.Where(i=>station(i).Country=="US"&&genre(i)=="爵士"&&ContainsAny(station(i).Name+" "+station(i).State,"New York","NYC","纽约")).ToArray();
    if(!chosen.Any()){chosen=source.Where(i=>station(i).Country=="US"&&genre(i)=="爵士");title="美国爵士";}
    break;
   case 3:
    var euro=new HashSet<string>("AT BE CH CZ DE DK ES FI FR GB GR HR HU IE IS IT NL NO PL PT RO SE SK UA".Split(' '));
    chosen=source.Where(i=>euro.Contains(station(i).Country)&&genre(i)=="古典");
    break;
   case 4:chosen=source.Where(i=>ContainsAny(station(i).Name+" "+station(i).Tags,"90s","90's","1990","90年代","90-е"));break;
   case 5:chosen=source.Where(i=>new[]{"氛围","轻松","低保真"}.Contains(genre(i)));break;
   case 6:chosen=source.Where(i=>genre(i)=="影视与游戏");break;
   case 7:
    // Country-level representative civil time. Avoid claiming unknown cities
    // or applying a single zone to the continental US/Russia/Australia.
    var zones=new Dictionary<string,string>{{"JP","Tokyo Standard Time"},{"KR","Korea Standard Time"},{"CN","China Standard Time"},{"GB","GMT Standard Time"},{"FR","Romance Standard Time"},{"DE","W. Europe Standard Time"},{"IN","India Standard Time"},{"TH","SE Asia Standard Time"},{"ZA","South Africa Standard Time"},{"NZ","New Zealand Standard Time"}};
    var atNight=new HashSet<string>();
    foreach(var zone in zones){string time=localTime(zone.Value);int hour;if(time.Length>=2&&Int32.TryParse(time.Substring(0,2),out hour)&&(hour>=22||hour<5))atNight.Add(zone.Key);}
    chosen=source.Where(i=>atNight.Contains(station(i).Country));
    break;
  }
  return new RoamingResult{Title=title,Stations=chosen.ToArray()};
 }
}
