using System;
using System.IO;
using System.Linq;

class MetadataChecks {
 static void Main(string[] args){
  IcyChecks.Run();
  CatalogChecks.Run();
  if(args.Contains("online"))Pod.ArchiveCheck();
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
