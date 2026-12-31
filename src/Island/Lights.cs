using System.Windows.Media.Imaging;
using System.Windows.Controls;
using System;
using System.IO;
using System.Windows;
using System.Windows.Media;
using System.Windows.Interop;
using System.Windows.Threading;
using System.Runtime.InteropServices;
using System.Collections.Generic;
using Screen=System.Windows.Forms.Screen;
[ComImport,Guid("A95664D2-9614-4F35-A746-DE8DB63617E6"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
interface Devices { void Skip(); void Default(int flow,int role,out Endpoint device); }
[ComImport,Guid("D666063F-1587-4E43-81F1-B948E807363F"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
interface Endpoint { void Activate(ref Guid id,int context,IntPtr args,[MarshalAs(UnmanagedType.IUnknown)]out object meter); }
[ComImport,Guid("C02216F6-8C67-4B5B-9D00-D008E73E0064"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
interface Meter { void GetPeakValue(out float value); }
class Lights {
 [DllImport("user32.dll")]static extern int GetWindowLong(IntPtr h,int i);
 [DllImport("user32.dll")]static extern int SetWindowLong(IntPtr h,int i,int value);
 [DllImport("user32.dll")]static extern bool SetWindowPos(IntPtr h,IntPtr after,int x,int y,int cx,int cy,uint flags);
 readonly List<Window> edges=new List<Window>();
 readonly DispatcherTimer frame=new DispatcherTimer(),watch=new DispatcherTimer();
 Meter meter; double strength;Ambience cfg;DateTime stamp=DateTime.MinValue; DateTime renew;
 public static T Output<T>(){
  var devices=(Devices)Activator.CreateInstance(Type.GetTypeFromCLSID(new Guid("BCDE0395-E52F-467C-8E3D-C4579291692E")));
  Endpoint device=null;
  try{devices.Default(0,1,out device);Guid id=typeof(T).GUID;object m;device.Activate(ref id,23,IntPtr.Zero,out m);return (T)m;}
  finally{if(device!=null)Marshal.ReleaseComObject(device);Marshal.ReleaseComObject(devices);}
 }
 void Release(){if(meter!=null)Marshal.ReleaseComObject(meter);meter=null;}
 public void Start(){
  frame.Interval=TimeSpan.FromMilliseconds(33);frame.Tick+=(s,e)=>Draw();
  watch.Interval=TimeSpan.FromSeconds(1);watch.Tick+=(s,e)=>Refresh();
  Microsoft.Win32.SystemEvents.DisplaySettingsChanged+=(s,e)=>watch.Dispatcher.BeginInvoke(new Action(()=>stamp=DateTime.MinValue));
  watch.Start();Refresh();
 }
 void Refresh(){
  try{
   var time=File.GetLastWriteTimeUtc(Ambience.Led);
   if(time!=stamp){
    cfg=Ambience.Read();frame.Stop();Release();strength=0;
    foreach(var w in edges)w.Close();edges.Clear();
    if(cfg.Enabled)foreach(var screen in Screen.AllScreens){
     if(cfg.Monitor==0 && screen.Primary || cfg.Monitor==1 && !screen.Primary)continue;
     if(cfg.Side==3)Frame(screen);else {if(cfg.Side!=2)Edge(screen,false);if(cfg.Side!=1)Edge(screen,true);}
    }
    stamp=time;
   }
   if(edges.Count!=0 && (meter==null||DateTime.UtcNow>=renew)){
    Release();meter=Output<Meter>();renew=DateTime.UtcNow.AddSeconds(3);frame.Start();
   }
  }catch(COMException){Release();Dark();}
   catch(Exception ex){Island.Log(ex);}
 }
 void Edge(Screen screen,bool right){
  var b=screen.Bounds;
  int width=cfg.Width*5,height=b.Height*cfg.Length/100;
  var color=(Color)ColorConverter.ConvertFromString(right?cfg.Right:cfg.Left);
  var glow=new LinearGradientBrush{StartPoint=new Point(right?1:0,0),EndPoint=new Point(right?0:1,0)};
  glow.GradientStops.Add(new GradientStop(Colors.White,0));
  glow.GradientStops.Add(new GradientStop(color,.08));
  glow.GradientStops.Add(new GradientStop(color,.19));
  color.A=72;glow.GradientStops.Add(new GradientStop(color,.29));
  color.A=0;glow.GradientStops.Add(new GradientStop(color,1));
  var fade=new LinearGradientBrush(Colors.Transparent,Colors.Transparent,90);
  fade.GradientStops.Add(new GradientStop(Colors.White,.14));fade.GradientStops.Add(new GradientStop(Colors.White,.86));
  var strip=new System.Windows.Shapes.Rectangle{Fill=glow,OpacityMask=fade};
  Overlay(strip,right?b.Right-width:b.Left,b.Y+(b.Height-height)*cfg.Position/100,width,height);
 }
 public static Int32Rect[] Regions(int w,int h,double width){
  int pad=Math.Min(Math.Min(w,h)/3,Math.Max(32,(int)Math.Ceiling(width*3.88)+2));
  return new[]{new Int32Rect(0,0,w,pad),new Int32Rect(0,h-pad,w,pad),new Int32Rect(0,pad,pad,h-2*pad),new Int32Rect(w-pad,pad,pad,h-2*pad)};
 }
 public static BitmapSource RenderStrip(int w,int h,Int32Rect r,double width,Color left,Color right){
  // Draw in global screen coordinates; translation crops, never relayouts the ring.
  var tint=new LinearGradientBrush{StartPoint=new Point(0,0),EndPoint=new Point(w,0),MappingMode=BrushMappingMode.Absolute};
  tint.GradientStops.Add(new GradientStop(left,0));tint.GradientStops.Add(new GradientStop(right,1));tint.Freeze();
  var visual=new DrawingVisual();
  using(var dc=visual.RenderOpen()){
   dc.PushTransform(new TranslateTransform(-r.X,-r.Y));
   for(int k=6;k>=0;k--){
    double size=width*(1+k*.48),inset=size/2;
    var brush=tint.Clone();brush.Opacity=k==0?.96:.17/k;brush.Freeze();
    var pen=new Pen(brush,size);pen.Freeze();double radius=Math.Max(0,27-inset);
    dc.DrawRoundedRectangle(null,pen,new Rect(inset,inset,w-size,h-size),radius,radius);
   }
   var white=new SolidColorBrush(Color.FromArgb(148,255,255,255));white.Freeze();
   var rim=new Pen(white,1.6);rim.Freeze();
   dc.DrawRoundedRectangle(null,rim,new Rect(.8,.8,w-1.6,h-1.6),26.2,26.2);
   dc.Pop();
  }
  var bitmap=new RenderTargetBitmap(r.Width,r.Height,96,96,PixelFormats.Pbgra32);
  bitmap.Render(visual);bitmap.Freeze();return bitmap;
 }
 void Frame(Screen screen){
  var b=screen.Bounds;
  var left=(Color)ColorConverter.ConvertFromString(cfg.Left);
  var right=(Color)ColorConverter.ConvertFromString(cfg.Right);
  foreach(var r in Regions(b.Width,b.Height,cfg.Width)){
   var part=RenderStrip(b.Width,b.Height,r,cfg.Width,left,right);
   Overlay(new Image{Source=part,Stretch=Stretch.Fill},b.X+r.X,b.Y+r.Y,r.Width,r.Height);
  }
 }
 void Overlay(UIElement strip,int x,int y,int width,int height){
  var w=new Window{Title="ARC LED",WindowStyle=WindowStyle.None,AllowsTransparency=true,ShowActivated=false,ShowInTaskbar=false,ResizeMode=ResizeMode.NoResize,Topmost=true,IsHitTestVisible=false,Background=Brushes.Transparent,Content=strip,Opacity=0,Width=width,Height=height};
  var h=new WindowInteropHelper(w).EnsureHandle();
  SetWindowLong(h,-20,GetWindowLong(h,-20)|0x080000a0);
  w.Show();SetWindowPos(h,new IntPtr(-1),x,y,width,height,16);
  edges.Add(w);
 }
 void Dark(){foreach(var w in edges)w.Opacity=0;strength=0;frame.Stop();}
 public static double Level(double previous,double peak,Ambience c){
  double target=Math.Tanh(Math.Sqrt(Math.Max(0,peak-.001))*3.2);
  double level=previous+(target-previous)*(target>previous?.68:.045+.003*c.Response);
  return level<.003?0:level;
 }
 void Draw(){
  if(meter==null){Dark();return;}
  try{
   float peak;meter.GetPeakValue(out peak);
   double next=Level(strength,peak,cfg);
   if(next==strength)return;
   strength=next;double alpha=Math.Round(Math.Min(1,strength*cfg.Intensity/100)*255)/255;
   if(edges.Count>0 && edges[0].Opacity!=alpha)foreach(var w in edges)w.Opacity=alpha;
  }catch(COMException){Release();Dark();}
 }
}
