using System;
using System.Drawing;
using System.Diagnostics;
using System.Windows.Forms;
using System.IO;
using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;
using System.Threading;
using System.Reflection;
[assembly: AssemblyTitle("ARC Ecosystem")]
[assembly: AssemblyProduct("ARC Ecosystem")]
[assembly: AssemblyDescription("ARC Ecosystem")]
[assembly: AssemblyVersion("0.0.3.0")]
[assembly: AssemblyFileVersion("0.0.3.0")]
[assembly: AssemblyInformationalVersion("0.0.3")]

class Suite : Form {
 [DllImport("dwmapi.dll")] static extern int DwmSetWindowAttribute(IntPtr h,int attribute,ref int value,int size);
 [DllImport("user32.dll")] static extern bool SetForegroundWindow(IntPtr h);
 [DllImport("user32.dll")] static extern bool ShowWindow(IntPtr h,int command);
 public static void DarkTitle(Form f){int on=1;try{DwmSetWindowAttribute(f.Handle,20,ref on,4);}catch(DllNotFoundException){}catch(EntryPointNotFoundException){}}
 protected override void OnHandleCreated(EventArgs e){base.OnHandleCreated(e);DarkTitle(this);}

 static readonly string folder=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),@"ARC Identity\Links");
 static readonly string art=AppDomain.CurrentDomain.BaseDirectory;
 static readonly string[] labels={"Desktop","Music","Monitor","Gaming","AirDrop","Preview","Control","Audio"};
 static readonly string[] info={"Personaliza tu escritorio","Escucha música","Rendimiento del equipo","Biblioteca de juegos","Comparte en la red local","Vista previa de archivos","Brillo de tus pantallas","Volumen por aplicación"};
 static readonly string[] names={"Seelen UI","ARC Music","Argus","Playnite","LocalSend","QuickLook","Twinkle Tray","EarTrumpet"};
 static readonly Color[] accents={Color.FromArgb(105,181,255),Color.FromArgb(176,150,255),Color.FromArgb(123,223,175),Color.FromArgb(255,153,119),Color.FromArgb(121,209,250),Color.FromArgb(238,147,194),Color.FromArgb(247,198,116),Color.FromArgb(123,185,252)};
 readonly Image logo=Image.FromFile(Path.Combine(art,"ARC Desktop.png"));

 public Suite(){
  Text="ARC Ecosystem";Icon=new Icon(Path.Combine(art,"ARC Desktop.ico"));BackColor=Color.FromArgb(11,16,25);ForeColor=Color.White;
  DoubleBuffered=true;AutoScaleMode=AutoScaleMode.None;ClientSize=new Size(1048,548);FormBorderStyle=FormBorderStyle.FixedSingle;
  MaximizeBox=false;StartPosition=FormStartPosition.CenterScreen;
  var effects=new GlassButton("LED y widgets",Color.FromArgb(111,203,255)){Bounds=new Rectangle(690,37,166,43)};
  effects.Click+=(s,e)=>{try{using(var f=new Effects())f.ShowDialog(this);}catch(Exception ex){MessageBox.Show(ex.Message,"ARC");}};Controls.Add(effects);
  var dir=new GlassButton("Ver aplicaciones",Color.FromArgb(190,202,225)){Bounds=new Rectangle(866,37,158,43)};
  dir.Click+=(s,e)=>Open(folder);Controls.Add(dir);
  for(int i=0;i<labels.Length;i++){
   string label="ARC "+labels[i], target=label=="ARC Music"?Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Programs),@"ARC Ecosystem\ARC Music.lnk"):Path.Combine(folder,label+".lnk");
   var b=new GlassButton(label,accents[i],info[i],names[i],Path.Combine(art,label+".png")){
    Bounds=new Rectangle(24+(i%4)*252,128+(i/4)*190,244,180)
   };
   b.Click+=(s,e)=>Open(target);Controls.Add(b);
  }
 }

 protected override void OnPaintBackground(PaintEventArgs e){
  var g=e.Graphics;
  using(var brush=new LinearGradientBrush(ClientRectangle,Color.FromArgb(24,35,52),Color.FromArgb(9,13,21),55f))g.FillRectangle(brush,ClientRectangle);
 }
 protected override void OnPaint(PaintEventArgs e){
  base.OnPaint(e);var g=e.Graphics;
  g.InterpolationMode=InterpolationMode.HighQualityBicubic;g.DrawImage(logo,new Rectangle(24,24,66,66));
  Draw(g,"ARC Ecosystem",26,FontStyle.Bold,Color.White,new Rectangle(96,23,560,44));
  Draw(g,"Tu escritorio, en un solo lugar.",11,FontStyle.Regular,Color.FromArgb(162,179,202),new Rectangle(98,66,540,27));
  Draw(g,"APLICACIONES",9,FontStyle.Bold,Color.FromArgb(156,177,204),new Rectangle(25,101,340,22));
  Draw(g,"08   /   APLICACIONES",9,FontStyle.Regular,Color.FromArgb(105,128,155),new Rectangle(681,105,343,17),TextFormatFlags.Right);
  using(var p=new Pen(Color.FromArgb(37,65,85)))g.DrawLine(p,24,511,1024,511);
  Draw(g,"ARC Ecosystem   ·   Versión 0.0.3",9,FontStyle.Regular,Color.FromArgb(128,149,174),new Rectangle(24,516,660,24));
 }
 protected override void Dispose(bool disposing){if(disposing)logo.Dispose();base.Dispose(disposing);}
 internal static void Draw(Graphics g,string text,float size,FontStyle style,Color color,Rectangle rect,TextFormatFlags extra=0){
  using(var font=new Font("Segoe UI",size,style))TextRenderer.DrawText(g,text,font,rect,color,TextFormatFlags.VerticalCenter|TextFormatFlags.SingleLine|TextFormatFlags.NoPadding|TextFormatFlags.EndEllipsis|extra);
 }
 static void Open(string path){try{Process.Start(new ProcessStartInfo(path){UseShellExecute=true});}catch(Exception e){MessageBox.Show(e.Message,"ARC Ecosystem");}}

 [STAThread]static void Main(){
  bool first;using(var mutex=new Mutex(true,@"Local\ARC-Suite-v1",out first)){
   if(!first){
    string own=Application.ExecutablePath;
    foreach(var p in Process.GetProcessesByName("Suite"))using(p){
     try{if(p.Id!=Process.GetCurrentProcess().Id&&String.Equals(p.MainModule.FileName,own,StringComparison.OrdinalIgnoreCase)&&p.MainWindowHandle!=IntPtr.Zero){ShowWindow(p.MainWindowHandle,9);SetForegroundWindow(p.MainWindowHandle);break;}}catch{}
    }
    return;
   }
   Application.EnableVisualStyles();Application.Run(new Suite());
  }
 }
}

// A native, accessible button drawn as one light-weight glass surface.
sealed class GlassButton:Button {
 readonly string caption,detail,engine;
 readonly Color accent;
 readonly Image icon;
 bool hovered,pressed;
 public GlassButton(string title,Color accent,string detail=null,string engine=null,string imagePath=null){
  caption=title;this.accent=accent;this.detail=detail;this.engine=engine;
  if(imagePath!=null)icon=Image.FromFile(imagePath);
  AccessibleName=title;AccessibleDescription=detail;Cursor=Cursors.Hand;FlatStyle=FlatStyle.Flat;
  FlatAppearance.BorderSize=0;
  SetStyle(ControlStyles.UserPaint|ControlStyles.OptimizedDoubleBuffer|ControlStyles.AllPaintingInWmPaint|ControlStyles.ResizeRedraw|ControlStyles.SupportsTransparentBackColor,true);
  BackColor=Color.Transparent;
 }
 protected override void OnMouseEnter(EventArgs e){base.OnMouseEnter(e);hovered=true;Invalidate();}
 protected override void OnMouseLeave(EventArgs e){base.OnMouseLeave(e);hovered=false;pressed=false;Invalidate();}
 protected override void OnMouseDown(MouseEventArgs e){base.OnMouseDown(e);pressed=e.Button==MouseButtons.Left;Invalidate();}
 protected override void OnMouseUp(MouseEventArgs e){base.OnMouseUp(e);pressed=false;Invalidate();}
 protected override void OnGotFocus(EventArgs e){base.OnGotFocus(e);Invalidate();}
 protected override void OnLostFocus(EventArgs e){base.OnLostFocus(e);Invalidate();}
 protected override void OnPaint(PaintEventArgs e){
  var g=e.Graphics;g.SmoothingMode=SmoothingMode.AntiAlias;g.InterpolationMode=InterpolationMode.HighQualityBicubic;
  using(var surface=new LinearGradientBrush(new Rectangle(-Left,-Top,Parent.ClientSize.Width,Parent.ClientSize.Height),Color.FromArgb(24,35,52),Color.FromArgb(9,13,21),55f))g.FillRectangle(surface,ClientRectangle);var rect=new Rectangle(1,1,Width-3,Height-3);
  using(var path=Round(rect,icon==null?17:22)){
   var top=pressed?Color.FromArgb(40,66,92):hovered?Color.FromArgb(36,57,81):Color.FromArgb(31,42,59);
   var bottom=pressed?Color.FromArgb(20,38,60):hovered?Color.FromArgb(19,32,51):Color.FromArgb(16,23,35);
   using(var b=new LinearGradientBrush(rect,top,bottom,90f))g.FillPath(b,path);
   using(var p=new Pen(hovered||Focused?accent:Color.FromArgb(62,83,108),hovered||Focused?1.55f:1f))g.DrawPath(p,path);
  }
  if(icon==null){
   Suite.Draw(g,caption,10,FontStyle.Bold,Color.White,new Rectangle(12,1,Width-24,Height-2),TextFormatFlags.HorizontalCenter);
   return;
  }
  using(var sheen=new SolidBrush(Color.FromArgb(24,accent)))g.FillEllipse(sheen,12,9,82,82);
  g.DrawImage(icon,new Rectangle(19,16,68,68));
  using(var p=new Pen(hovered?accent:Color.FromArgb(122,151,180),1.6f)){
   g.DrawLine(p,Width-33,26,Width-20,26);g.DrawLine(p,Width-20,26,Width-20,39);g.DrawLine(p,Width-33,39,Width-20,26);
  }
  Suite.Draw(g,caption,14,FontStyle.Bold,Color.White,new Rectangle(17,93,Width-34,30));
  Suite.Draw(g,detail,10,FontStyle.Regular,Color.FromArgb(186,200,218),new Rectangle(17,123,Width-34,22));
  Suite.Draw(g,engine,9,FontStyle.Regular,accent,new Rectangle(17,148,Width-34,21));
 }
 static GraphicsPath Round(Rectangle r,int d){
  var p=new GraphicsPath();p.AddArc(r.Left,r.Top,d,d,180,90);p.AddArc(r.Right-d,r.Top,d,d,270,90);p.AddArc(r.Right-d,r.Bottom-d,d,d,0,90);p.AddArc(r.Left,r.Bottom-d,d,d,90,90);p.CloseFigure();return p;
 }
 protected override void Dispose(bool disposing){if(disposing&&icon!=null)icon.Dispose();base.Dispose(disposing);}
}
