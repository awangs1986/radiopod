using System;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

partial class Pod {
 ToolStripMenuItem quitItem;
 Timer powerOffTimer;
 Stopwatch powerOffClock;
 PowerOffTimeline powerOffTimeline;
 int powerOffAlpha;
 bool powerOffFinished;
 bool PoweringOff{get{return powerOffClock!=null;}}

 // Simulate an LCD power-down, not a CRT collapse or a fade of the whole device.
 // No sleeping/blocking on the UI thread; leave the body and click wheel untouched.
 void BeginPowerOff(){
  if(PoweringOff||IsDisposed||Disposing)return;
  options.Close();
  if(!Visible||WindowState==FormWindowState.Minimized)Reveal();
  Capture=false;moving=turning=false;
  tip.Hide(this);tip.SetToolTip(this,"");
  timer.Stop(); // no retry, playback update or new cover during the fade
  wanted=null;
  powerOffTimeline=new PowerOffTimeline();
  powerOffClock=Stopwatch.StartNew();
  powerOffAlpha=0;
  UnregisterMediaKeys(); // preference remains saved, but keys cannot restart playback
  try{if(backend!=null)backend.Volume(0);}catch{}
  powerOffTimer=new Timer{Interval=16};
  powerOffTimer.Tick+=(s,e)=>AdvancePowerOff();
  powerOffTimer.Start();
  Invalidate();
 }
 void AdvancePowerOff(){
  long elapsed=powerOffClock.ElapsedMilliseconds;
  powerOffAlpha=powerOffTimeline.Alpha(elapsed);
  // Paint the fully dark panel before timing the hold, even after a delayed tick.
  if(powerOffAlpha==255){
   Refresh();
   powerOffTimeline.MarkBlackPresented(powerOffClock.ElapsedMilliseconds);
   if(powerOffTimeline.CanClose(powerOffClock.ElapsedMilliseconds)){
    powerOffFinished=true;
    powerOffTimer.Stop();
    Close(); // original FormClosing path saves session/history and releases audio
   }
  }else Invalidate();
 }
 void DrawPowerOff(){
  // Drawing here uses exactly the same LCD coordinate system in all three skins.
  // A barely visible off-state reflection gives the LCD the look of unlit glass.
  using(var fade=new LinearGradientBrush(new Rectangle(16,25,324,259),
   Color.FromArgb(powerOffAlpha,19,23,29),Color.FromArgb(powerOffAlpha,5,7,10),90f))
   g.FillRectangle(fade,16,25,324,259);
 }
 protected override void OnFormClosing(FormClosingEventArgs e){
  // Alt+F4 is the same as Quit, but system shutdown and diagnostics are never delayed.
  if(e.CloseReason==CloseReason.UserClosing&&!smoke&&!powerOffFinished){
   e.Cancel=true;BeginPowerOff();return;
  }
  base.OnFormClosing(e);
 }
 void DisposePowerOff(){
  if(powerOffTimer!=null){powerOffTimer.Stop();powerOffTimer.Dispose();powerOffTimer=null;}
 }
}
