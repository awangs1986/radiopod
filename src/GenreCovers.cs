using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Reflection;

partial class Pod {
 GenreCoverBank genreCoverBank;
 Bitmap genreCover;
 string genreCoverKey;
 bool genreCoversUnavailable;

 // Album art fetched from the broadcaster/MusicBrainz remains the first choice.
 // Only the Now Playing fallback uses genre sleeves; the browsing list keeps
 // its existing per-station procedural covers for recognition.
 void DrawGenreFallback(int id,int x,int y,int size){
  string identity=directory.Stations[id].ArtworkKey??directory.Stations[id].Key;
  string key=GenreCoverBank.Key(styles[genre[id]],identity);
  if(!genreCoversUnavailable&&genreCoverKey!=key){
   genreCoverKey=key;
   DisposeGenreBitmap();
   try{
    if(genreCoverBank==null){
     using(var resource=Assembly.GetExecutingAssembly().GetManifestResourceStream("fallback-covers.gz"))
      genreCoverBank=GenreCoverBank.Load(resource);
    }
    byte[] jpeg=genreCoverBank.Find(key);
    if(jpeg==null)jpeg=genreCoverBank.Find(GenreCoverBank.Key(null,identity));
    if(jpeg!=null){
     using(var input=new MemoryStream(jpeg))
     using(var decoded=Image.FromStream(input,false,true)){
      if(decoded.Width==192&&decoded.Height==192)genreCover=new Bitmap(decoded);
     }
    }
   }catch(Exception){
    // A bad resource may never block the player. Keep the old vector fallback.
    if(genreCoverBank==null)genreCoversUnavailable=true;
    DisposeGenreBitmap();
   }
  }
  if(genreCover==null){Cover(id,x,y,size);return;}
  var old=g.Save();
  g.InterpolationMode=InterpolationMode.HighQualityBicubic;
  g.DrawImage(genreCover,new Rectangle(x,y,size,size));
  g.Restore(old);
 }
 void DisposeGenreBitmap(){
  if(genreCover!=null){genreCover.Dispose();genreCover=null;}
 }
}
