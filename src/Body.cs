using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Collections.Generic;
using System.Linq;
using System.Windows.Forms;
using System.Runtime.InteropServices;
using System.IO;

partial class Pod {
 const int W=356,H=594;
 int size=160;
 protected override CreateParams CreateParams {
  get {var cp=base.CreateParams;cp.ClassStyle|=0x20000;return cp;}
 }
 bool dark;
 Point anchor;
 float dpi=1;
 float sx{get{return ClientSize.Width/(float)W;}}
 float sy{get{return ClientSize.Height/(float)H;}}
 [DllImport("user32.dll")] static extern bool SetProcessDPIAware();
 NotifyIcon tray;
 ContextMenuStrip options=new ContextMenuStrip();

 Icon miniIcon;
 [DllImport("user32.dll")] static extern bool DestroyIcon(IntPtr h);
 Icon MakeIcon(){
  using(var b=new Bitmap(32,32)){
   using(var c=Graphics.FromImage(b)){
    c.SmoothingMode=SmoothingMode.AntiAlias;
    c.FillRectangle(Brushes.WhiteSmoke,5,1,22,30);
    c.FillRectangle(Brushes.MidnightBlue,7,3,18,12);
    c.FillRectangle(Brushes.DeepSkyBlue,8,5,16,4);
    c.FillEllipse(Brushes.DimGray,9,16,14,14);
    c.FillEllipse(Brushes.White,13,20,6,6);
   }
   IntPtr h=b.GetHicon();try{return (Icon)Icon.FromHandle(h).Clone();}finally{DestroyIcon(h);}
  }
 }
 void InitBody(){
  search.Location=new Point(-500,-500);
  miniIcon=MakeIcon();Icon=miniIcon;
  tray=new NotifyIcon{Icon=miniIcon,ContextMenuStrip=options};
  tray.MouseClick+=(s,e)=>{if(e.Button==MouseButtons.Left)Reveal();};
  ContextMenuStrip=options;
  var visible=options.Items.Add("隐藏到托盘",null,(s,e)=>{if(Visible)Stow();else Reveal();});
  var pin=new ToolStripMenuItem("始终置顶"){CheckOnClick=true,Checked=TopMost};
  var shade=new ToolStripMenuItem("深灰机身"){CheckOnClick=true,Checked=dark};
  pin.Click+=(s,e)=>TopMost=pin.Checked;
  shade.Click+=(s,e)=>{dark=shade.Checked;Invalidate();};
  options.Items.Add(pin);options.Items.Add(shade);

  options.Items.Add(new ToolStripSeparator());
  foreach(int w in new[]{288,214,160}){
   var item=new ToolStripMenuItem(w==288?"iPod":w==214?"iPod mini":"iPod nano");
   item.Click+=(s,e)=>ResizeBody(w);
   options.Items.Add(item);
   options.Opening+=(s,e)=>item.Checked=size==w;
  }

  options.Items.Add(new ToolStripSeparator());
  options.Items.Add(enItem);options.Items.Add(zhItem);
  enItem.Click+=(s,e)=>ChooseLanguage(false);
  zhItem.Click+=(s,e)=>ChooseLanguage(true);
  options.Items.Add(new ToolStripSeparator());
  var hint=options.Items.Add("");hint.Enabled=false;
  quitItem=new ToolStripMenuItem("");quitItem.Click+=(s,e)=>BeginPowerOff();
  UpdateLanguage=()=>{
   tray.Text=chinese?"radioPod · 单击呼出":"radioPod · Click to show";
   visible.Text=Visible?(chinese?"隐藏到托盘":"Hide to tray"):(chinese?"显示 radioPod":"Show radioPod");
   pin.Text=chinese?"始终置顶":"Always on top";
   shade.Text=chinese?"深灰机身":"Graphite";
   hint.Text=chinese?"移动 · 左拖外壳 / 中键拖动":"Drag the case to move";
   quitItem.Text=chinese?"退出":"Quit";
   enItem.Checked=!chinese;zhItem.Checked=chinese;
  };
  options.Opening+=(s,e)=>{if(PoweringOff)e.Cancel=true;else UpdateLanguage();};
  UpdateLanguage();
  FormClosed+=(s,e)=>{tray.Visible=false;tray.Dispose();options.Dispose();miniIcon.Dispose();};
  using(var dc=Graphics.FromHwnd(IntPtr.Zero))dpi=dc.DpiX/96f;
  ResizeBody(size);
 }
 void Reveal(){if(PoweringOff)return;Show();WindowState=FormWindowState.Normal;Activate();tray.Visible=false;if(search.Visible)search.Focus();}
 void Stow(){if(PoweringOff)return;tray.Visible=true;Hide();}
 void ResizeBody(int w){
  Point center=new Point(Left+Width/2,Top+Height/2);size=w;
  ClientSize=new Size((int)Math.Round(w*dpi),(int)Math.Round(w*dpi*(Mini?1.82:Nano?2.26:1.418)));
  if(Visible){
   var bounds=Screen.FromPoint(center).WorkingArea;
   Location=new Point(Math.Max(bounds.Left,Math.Min(center.X-Width/2,bounds.Right-Width)),Math.Max(bounds.Top,Math.Min(center.Y-Height/2,bounds.Bottom-Height)));
  }
  using(var shape=new GraphicsPath()){
   int r=Mini?Math.Max(4,Width/25):Nano?Width/5:Width/7;
   shape.AddArc(0,0,r,r,180,90);shape.AddArc(Width-r,0,r,r,270,90);
   shape.AddArc(Width-r,Height-r,r,r,0,90);shape.AddArc(0,Height-r,r,r,90,90);
   shape.CloseFigure();Region=new Region(shape);
  }
  Invalidate();
 }
 void Plate(float x,float y,float w,float h,float d,Brush brush){
  using(var path=new GraphicsPath()){
   path.AddArc(x,y,d,d,180,90);path.AddArc(x+w-d,y,d,d,270,90);
   path.AddArc(x+w-d,y+h-d,d,d,0,90);path.AddArc(x,y+h-d,d,d,90,90);
   path.CloseFigure();g.FillPath(brush,path);
  }
 }
 void Metal(){
  g.Clear(Color.FromArgb(49,53,59));
  using(var edge=new LinearGradientBrush(new Rectangle(0,0,W,H),Color.Black,Color.White,0f)){
   edge.InterpolationColors=new ColorBlend{Colors=new[]{Color.DimGray,white,Color.Gray,Color.FromArgb(70,74,80),Color.Silver,Color.FromArgb(50,53,59)},Positions=new float[]{0,.047f,.152f,.81f,.955f,1}};
   Plate(1,1,354,591,50,edge);
  }
  using(var bevel=new LinearGradientBrush(new Rectangle(0,0,W,H),dark?Color.LightGray:white,dark?Color.Black:Color.FromArgb(107,111,119),65f))
   Plate(1,1,351,583,49,bevel);
  using(var m=new LinearGradientBrush(new Rectangle(-1,-1,W+2,H+2),Color.Black,Color.White,28f)){
   var colors=(dark?new[]{95,63,49,65,37}:new[]{248,218,194,230,164}).Select(l=>Color.FromArgb(l,l+3,l+7)).ToArray();
   m.InterpolationColors=new ColorBlend{Colors=colors,Positions=new float[]{0,.22f,.57f,.76f,1}};
   Plate(4,4,345,576,45,m);
  }
  using(var shine=new LinearGradientBrush(new Rectangle(0,0,W,H),Color.White,Color.Black,0f)){
   shine.InterpolationColors=new ColorBlend{Colors=new[]{Color.FromArgb(145,white),Color.Transparent,Color.Transparent,Color.FromArgb(105,Color.Black)},Positions=new float[]{0,.04f,.956f,1}};
   Plate(4,4,345,576,45,shine);
  }
  Plate(10,17,332,275,19,Brushes.WhiteSmoke);
  Plate(10,16,332,273,19,Brushes.Black);
 }
 bool Mini{get{return size==214;}}
 bool Nano{get{return size==160;}}
 float lcdW{get{return Width*(Mini?.65f:Nano?.78f:324f/W);}}
 float lcdH{get{return lcdW*(Mini?.766f:Nano?.75f:sy/sx*259f/324);}}
 float leftLCD{get{return (Width-lcdW)/2;}}
 float topLCD{get{return Height*(Mini?.076f:Nano?.049f:25f/H);}}
 float wheelY{get{return Height*(Mini?.685f:Nano?.647f:433f/H);}}
 float wheelR{get{return Width*(Mini?.38f:Nano?.384f:.313f);}}
 int ScreenX(float x){return (int)Math.Floor(16+(x-leftLCD)*324/lcdW);}
 int ScreenY(float y){return (int)Math.Floor(25+(y-topLCD)*259/lcdH);}
 int WheelX(float x){return 178+(int)Math.Round((x-Width/2f)*131/wheelR);}
 int WheelY(float y){return 433+(int)Math.Round((y-wheelY)*131/wheelR);}
 void Shell(){
  g.Clear(Color.FromArgb(57,60,66));
  if(Mini){
   var tones=dark?new[]{20,38,92,71,61,47,24,12}:new[]{53,95,236,229,213,193,83,48};
   using(var metal=new LinearGradientBrush(ClientRectangle,white,ink,0f)){
    metal.InterpolationColors=new ColorBlend{Colors=tones.Select(k=>Color.FromArgb(k,k+2,k+5)).ToArray(),Positions=new float[]{0,.022f,.11f,.2f,.77f,.89f,.975f,1}};
    g.FillRectangle(metal,1,1,Width-2,Height-3);
   }
   using(var tone=new LinearGradientBrush(ClientRectangle,Color.FromArgb(37,white),Color.FromArgb(34,Color.Black),90f))g.FillRectangle(tone,0,0,Width,Height);
  }else{
   using(var chrome=new LinearGradientBrush(ClientRectangle,Color.Black,Color.Silver,20f))Plate(0,0,Width,Height,Width*.2f,chrome);
   using(var gloss=new LinearGradientBrush(ClientRectangle, dark?Color.FromArgb(76,79,85):white,dark?Color.FromArgb(23,25,29):Color.FromArgb(195,196,199),65f)){
    Plate(2,2,Width-4,Height-4,Width*.19f,gloss);
   }
   using(var glow=new LinearGradientBrush(ClientRectangle,Color.Transparent,Color.Transparent,33f)){
    glow.InterpolationColors=new ColorBlend{Colors=new[]{Color.Transparent,Color.FromArgb(48,white),Color.Transparent,Color.FromArgb(29,white)},Positions=new float[]{0,.45f,.455f,1}};
    Plate(3,3,Width-6,Height-6,Width*.18f,glow);
   }
  }
  float b=Width*.014f;
  Plate(leftLCD-b-1,topLCD-b-1,lcdW+2*b+2,lcdH+2*b+2,8,Brushes.WhiteSmoke);
  using(var frame=new LinearGradientBrush(ClientRectangle,Mini?Color.FromArgb(56,64,78):Color.Black,Mini?Color.LightGray:Color.Black,90f))
   Plate(leftLCD-b,topLCD-b,lcdW+2*b,lcdH+2*b,7,frame);
 }
 protected override void OnPaint(PaintEventArgs e){
  g=e.Graphics;g.SmoothingMode=SmoothingMode.AntiAlias;
  if(Mini||Nano)Shell();
  else{g.ScaleTransform(sx,sy);Metal();Plate(12,19,328,268,16,Brushes.Black);g.ResetTransform();}
  g.TranslateTransform(leftLCD,topLCD);g.ScaleTransform(lcdW/324,lcdH/259);g.TranslateTransform(-16,-25);
  if(!PoweringOff||powerOffAlpha<255)DrawFront();
  if(PoweringOff)DrawPowerOff();
  g.ResetTransform();Wheel();
 }
}
