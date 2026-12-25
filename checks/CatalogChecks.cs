using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Reflection;

internal static class CatalogChecks {
 static int assertions;
 static void Check(bool condition,string label){
  if(!condition)throw new Exception("FAILED: "+label);
  assertions++;
 }
 static RadioStation Station(string id,string url,string name,string homepage,bool available=true){
  return new RadioStation{Uuid=id,Url=url,Name=name,Homepage=homepage,Country="US",Codec="MP3",Bitrate="128",Genre="爵士",Available=available};
 }
 static Dictionary<string,object> Wire(int i,string url=null){
  return new Dictionary<string,object>{
   {"stationuuid",new Guid(i,0,0,new byte[8]).ToString()},{"url_resolved",url??"https://example.test/stream/"+i},
   {"url","https://example.test/original/"+i},{"name","Station "+i},{"countrycode","US"},
   {"homepage","https://example.test/"+i},{"codec","MP3"},{"bitrate",128},{"lastcheckok",1},
   {"hls",0},{"lastchangetime_iso8601","2026-12-25T00:00:00Z"},{"languagecodes","eng"},{"tags","jazz"}
  };
 }
 internal static void Run(){
  assertions=0;
  var dir=new RadioDirectory();
  var old=Station(null,"https://example.test/old","Jazz 128k MP3","https://example.test/jazz");
  dir.Add(old);
  dir.Merge(Station("a","https://example.test/old","Jazz 128k MP3","https://example.test/jazz"));
  dir.Merge(Station("a","https://example.test/new","Jazz 128k MP3","https://example.test/jazz"));
  dir.Add(Station("b","https://example.test/backup","Jazz","https://example.test/jazz"));
  dir.Add(Station("c","https://else.test/stream","Jazz","https://else.test/jazz"));
  dir.Index();
  Check(dir.Find("https://example.test/old")==0,"legacy URL resolves after UUID migration");
  Check(dir.Find("uuid:a")==0&&dir.Stations[0].Url.EndsWith("/new"),"UUID persists after address change");
  Check(dir.Visible().SequenceEqual(new[]{0,2}),"deduplicate only verified same broadcaster and name");
  Check(dir.Alternatives(0).SequenceEqual(new[]{0,1}),"alternate stream remains available");
  Check(dir.IdentityKeys(1).Contains("uuid:a")&&dir.IdentityKeys(1).Contains("https://example.test/old"),"group retains old favorite aliases");
  Check(dir.Alternatives(2).SequenceEqual(new[]{2}),"never fail over to another broadcaster");
  dir.Merge(Station("a","https://example.test/new","Jazz 128k MP3","https://example.test/jazz",false));
  dir.Index();
  Check(dir.Primary(0)==1&&dir.Visible().SequenceEqual(new[]{1,2}),"prefer healthy backup");
  Check(!RadioStation.ValidUrl("file:///tmp/foo")&&!RadioStation.ValidUrl("https://user:pass@example.test/")&&!RadioStation.ValidUrl("https://example.test/a b"),"reject non-HTTP and credentials or whitespace");
  Check(RadioStation.ValidUrl("https://example.test/live.m3u8"),"allow custom HTTP HLS");
  var schedule=new RetrySchedule(new[]{0,1});int delay;
  Check(schedule.Current==0&&schedule.Advance(out delay)&&delay==1&&schedule.Current==1,"retry next known stream");
  Check(schedule.Advance(out delay)&&delay==3&&schedule.Current==0,"retry same group after backoff");
  Check(schedule.Advance(out delay)&&!schedule.Advance(out delay),"bounded retry, no infinite attempts");
  var recovered=new RetrySchedule(new[]{0});Check(recovered.Advance(out delay),"first retry");recovered.Recovered();
  Check(recovered.Advance(out delay),"stable playback resets retry allowance");
  var mpv=new MpvBackend("unused.exe");
  mpv.Handle(new Dictionary<string,object>{{"event","property-change"},{"name","metadata"},{"data",new Dictionary<string,object>{{"icy-title","Artist - Track"}}}});
  Check(mpv.Song!=null&&mpv.Song.Artist=="Artist"&&mpv.Song.Title=="Track","mpv IPC metadata");
  mpv.Handle(new Dictionary<string,object>{{"event","property-change"},{"name","metadata"},{"data",null}});
  Check(mpv.Song==null,"mpv clears previous metadata");mpv.Dispose();

  var roam=new RadioDirectory();
  var tokyo=Station("jp","https://jp.test/t","Tokyo FM","",true);tokyo.Country="JP";roam.Add(tokyo);
  var osaka=Station("jp2","https://jp.test/o","Osaka Radio","",true);osaka.Country="JP";roam.Add(osaka);
  var ny=Station("ny","https://ny.test/j","NYC Jazz","",true);roam.Add(ny);
  var berlin=Station("de","https://de.test/c","Berlin Classical","",true);berlin.Country="DE";berlin.Genre="古典";roam.Add(berlin);
  var hits=Station("90","https://us.test/90","90s Hits","",true);hits.Genre="复古金曲";roam.Add(hits);
  var broken=Station("bad","https://jp.test/b","Tokyo Broken","",false);broken.Country="JP";roam.Add(broken);roam.Index();
  Func<string,string> zone=id=>id=="Tokyo Standard Time"?"23:00":"12:00";
  Func<int,string> genre=i=>roam.Stations[i].Genre;var rng=new Random(42);
  Check(RoamingRules.Select(roam,roam.Visible(),genre,1,zone,rng).Stations.SequenceEqual(new[]{0}),"Tokyo selection excludes unavailable and other cities");
  Check(RoamingRules.Select(roam,new[]{1},genre,1,zone,rng).Title.StartsWith("日本电台"),"Tokyo fallback explicitly labeled Japan");
  Check(RoamingRules.Select(roam,roam.Visible(),genre,2,zone,rng).Stations.SequenceEqual(new[]{2}),"New York jazz filter");
  Check(RoamingRules.Select(roam,roam.Visible(),genre,3,zone,rng).Stations.SequenceEqual(new[]{3}),"European classical filter");
  Check(RoamingRules.Select(roam,roam.Visible(),genre,4,zone,rng).Stations.SequenceEqual(new[]{4}),"90s category");
  Check(RoamingRules.Select(roam,roam.Visible(),genre,7,zone,rng).Stations.SequenceEqual(new[]{0,1}),"local night selection");
  Check(RoamingRules.Select(roam,roam.Visible(),genre,0,zone,rng).Stations.Select(i=>roam.Stations[i].Country).Distinct().Count()==3,"world roaming samples distinct countries");

  GenreCoverBank covers;
  using(var resource=Assembly.GetExecutingAssembly().GetManifestResourceStream("fallback-covers.gz"))
   covers=GenreCoverBank.Load(resource);
  Check(covers.Count==56&&GenreCoverBank.Genres.Count()==28,"56 genre sleeves across 28 categories");
  foreach(string style in GenreCoverBank.Genres){
   string firstKey=GenreCoverBank.Key(style,"station-a"),secondKey=GenreCoverBank.Key(style,"station-b");
   Check(firstKey!=secondKey&&covers.Find(firstKey)!=null&&covers.Find(secondKey)!=null,"both stable colorways for "+style);
  }
  Check(GenreCoverBank.Key("未知分类","station-a")==GenreCoverBank.Key(null,"station-a"),"unknown genre falls back to radio");
  Check(GenreCoverBank.Key("爵士","station-a")==GenreCoverBank.Key("爵士","station-a"),"station sleeve is deterministic");
  var fade=new PowerOffTimeline();
  Check(fade.Alpha(-1)==0&&fade.Alpha(0)==0,"LCD starts fully lit");
  Check(fade.Alpha(210)>120&&fade.Alpha(210)<135,"LCD halfway brightness");
  Check(Enumerable.Range(0,PowerOffTimeline.FadeMs).All(t=>fade.Alpha(t)<=fade.Alpha(t+1)),"LCD fade is monotonic");
  Check(fade.Alpha(420)==255&&fade.Alpha(10000)==255,"LCD reaches and retains full darkness");
  fade.MarkBlackPresented(419);
  Check(!fade.CanClose(10000),"never close before a dark frame was presented");
  fade.MarkBlackPresented(900); // simulate a delayed Windows timer tick
  Check(!fade.CanClose(1079),"dark frame is held for full 180 ms after a late tick");
  fade.MarkBlackPresented(1000); // redundant paint must not restart the hold
  Check(fade.CanClose(1080)&&fade.CanClose(5000),"finish once after dark hold, even with later paints");

  string temp=Path.Combine(Path.GetTempPath(),"radioPod-check-"+Guid.NewGuid().ToString("N"));
  Directory.CreateDirectory(temp);
  try{
   string path=Path.Combine(temp,"cache.gz");
   var first=new DateTime(2026,12,25,1,0,0,DateTimeKind.Utc);
   int requests=0;
   int count=RadioCache.Refresh(path,null,endpoint=>{requests++;Check(endpoint.StartsWith("/json/stations/search"),"first refresh is full");return Enumerable.Range(1,1200).Select(i=>Wire(i)).ToArray();},first);
   Check(count==1200&&requests==1,"full catalog fixture");
   DateTime stamp;var prior=RadioCache.Load(path,out stamp);
   Check(prior.Count==1200&&stamp==first,"atomic cache reload");
   string former=prior[0].Url,uuid=prior[0].Uuid;
   RadioCache.Refresh(path,null,endpoint=>{Check(endpoint.StartsWith("/json/stations/lastchange"),"next refresh is incremental");return new[]{Wire(1,"https://example.test/new-1")};},first.AddHours(2));
   var updated=RadioCache.Load(path,out stamp);
   var changed=updated.Single(s=>s.Uuid==uuid);
   Check(updated.Count==1200&&changed.Url.EndsWith("new-1")&&changed.Aliases.Contains(former),"incremental refresh preserves unchanged rows and old URL");
   var before=File.ReadAllBytes(path);
   try{RadioCache.Refresh(path,null,endpoint=>{throw new IOException("simulated network failure");},first.AddHours(4));throw new Exception("Refresh should fail");}
   catch(IOException){}
   Check(before.SequenceEqual(File.ReadAllBytes(path)),"failed refresh leaves cache unchanged");
   RadioCache.Refresh(path,null,endpoint=>{Check(endpoint.StartsWith("/json/stations/search"),"periodic full snapshot after 14 days");return Enumerable.Range(1,1200).Select(i=>Wire(i)).ToArray();},first.AddDays(15));
   Check(RadioCache.Load(path,out stamp).Count==1200,"periodic refresh preserves directory identities");
  }finally{Directory.Delete(temp,true);}

  int rows=0;var timer=System.Diagnostics.Stopwatch.StartNew();
  var embedded=new RadioDirectory();
  using(var raw=Assembly.GetExecutingAssembly().GetManifestResourceStream("stations.gz"))
  using(var reader=new StreamReader(new GZipStream(raw,CompressionMode.Decompress))){
   string line;while((line=reader.ReadLine())!=null){var a=line.Split('\t');
    if(a.Length!=6||!RadioStation.ValidUrl(a[5]))throw new InvalidDataException("Invalid embedded row "+rows);
    embedded.Add(new RadioStation{Name=a[0],Genre=a[1],Country=a[2],Codec=a[3],Bitrate=a[4],Url=a[5]});rows++;
   }
  }
  embedded.Index();
  Check(rows>=1000,"embedded catalog row count");
  Check(embedded.Visible().Count()==rows,"legacy directory remains navigable");
  Check(embedded.Stations.Any(s=>s.Country=="JP")&&embedded.Stations.Any(s=>s.Genre=="古典")&&embedded.Stations.Any(s=>s.Genre=="爵士"),"baseline roaming categories");
  Console.WriteLine("Directory baseline: "+rows+" streams, "+timer.ElapsedMilliseconds+" ms load/index");
  Console.WriteLine("Catalog/retry/IPC checks: "+assertions+" passed");
 }
}
