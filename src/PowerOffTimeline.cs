using System;

// Pure LCD fade timing, independent of Windows, DPI, and timer frequency.
internal sealed class PowerOffTimeline {
 public const int FadeMs=420,DarkHoldMs=180;
 long blackPresentedAt=-1;
 public int Alpha(long elapsedMs){
  double t=Math.Max(0,Math.Min(1,elapsedMs/(double)FadeMs));
  // Smoothstep: backlight slowly dims, then the image disappears into dark glass.
  return (int)Math.Floor(255*t*t*(3-2*t));
 }
 public void MarkBlackPresented(long elapsedMs){
  if(elapsedMs>=FadeMs&&blackPresentedAt<0)blackPresentedAt=elapsedMs;
 }
 public bool CanClose(long elapsedMs){
  return blackPresentedAt>=0&&elapsedMs-blackPresentedAt>=DarkHoldMs;
 }
}
