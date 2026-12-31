using System;
using System.IO;
using System.Linq;
using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Imaging;
using System.Windows.Interop;
using System.Windows.Threading;
using System.Windows.Input;
using System.Runtime.InteropServices;
using Windows.Media.Control;
using Windows.Storage.Streams;
using Manager=Windows.Media.Control.GlobalSystemMediaTransportControlsSessionManager;
using Session=Windows.Media.Control.GlobalSystemMediaTransportControlsSession;
class Island {
 [StructLayout(LayoutKind.Sequential)] struct Pt {public int X,Y;}
 [DllImport("user32.dll")]static extern bool GetCursorPos(out Pt pt);
 [DllImport("user32.dll")]static extern IntPtr WindowFromPoint(Pt p);
 [DllImport("user32.dll")]static extern IntPtr GetAncestor(IntPtr w,uint mode);
 [DllImport("user32.dll")]static extern uint GetWindowThreadProcessId(IntPtr w,out int proc);
 [DllImport("user32.dll")]static extern bool SetProcessDpiAwarenessContext(IntPtr value);
 [DllImport("user32.dll")]static extern uint GetDpiForWindow(IntPtr w);
 [DllImport("user32.dll")]static extern bool SetWindowPos(IntPtr h,IntPtr after,int x,int y,int cx,int cy,uint flags);
 public static System.Threading.Tasks.Task<T> Run<T>(Windows.Foundation.IAsyncOperation<T> op){var m=typeof(System.WindowsRuntimeSystemExtensions).GetMethods().First(i=>i.Name=="AsTask" && i.IsGenericMethod && i.GetParameters().Length==1 && i.GetParameters()[0].ParameterType.Name=="IAsyncOperation`1");return (System.Threading.Tasks.Task<T>)m.MakeGenericMethod(typeof(T)).Invoke(null,new object[]{op});}
 static string root=AppDomain.CurrentDomain.BaseDirectory;
 Window w;DispatcherTimer timer=new DispatcherTimer();Manager mgr;Session session;IntPtr hwnd;
 Grid seek;Border elapsed,cover,shell,glassShade; LinearGradientBrush shellBase,shadeBase,rimBase,elapsedBase; System.Windows.Shapes.Path playSymbol; Button playButton; Geometry pauseGeometry,playGeometry; bool? playState; FrameworkElement knob;TextBlock song,artist,pos,duration,status;
 bool busy,drag,active,command;double seconds,total;string key="";int cx,top;double scale;
 DateTime hover,away,last,hold,meta;int currentScreen=int.MinValue;
 static DateTime Now{get{return DateTime.UtcNow;}}
 public static void Log(Exception e){try{File.WriteAllText(root+"estado.log",e.GetType().Name+" "+e.Message);}catch{}}
 T Get<T>(string name) where T:class{return (T)w.FindName(name);}
 void Start(){
 using(var fs=File.OpenRead(root+"Island.xaml"))w=(Window)System.Windows.Markup.XamlReader.Load(fs);
 if(Environment.GetCommandLineArgs().Contains("--preview"))w.ShowInTaskbar=true;hwnd=new WindowInteropHelper(w).EnsureHandle();
 seek=Get<Grid>("seek");elapsed=Get<Border>("elapsed");knob=Get<FrameworkElement>("knob");cover=Get<Border>("cover");
 shell=Get<Border>("shell");glassShade=Get<Border>("glassShade");shellBase=(LinearGradientBrush)shell.Background;shadeBase=(LinearGradientBrush)glassShade.Background;rimBase=(LinearGradientBrush)shell.BorderBrush;elapsedBase=(LinearGradientBrush)elapsed.Background;
 playSymbol=Get<System.Windows.Shapes.Path>("symbol");playButton=Get<Button>("play");pauseGeometry=Geometry.Parse("M0,0 H6 V17 H0 Z M10,0 H16 V17 H10 Z");pauseGeometry.Freeze();playGeometry=Geometry.Parse("M0,0 L15,9 0,18 Z");playGeometry.Freeze();
 song=Get<TextBlock>("song");artist=Get<TextBlock>("artist");pos=Get<TextBlock>("pos");duration=Get<TextBlock>("duration");status=Get<TextBlock>("status");
 Get<Button>("prev").Click+=(a,b)=>Send(-1);Get<Button>("play").Click+=(a,b)=>Send(0);Get<Button>("next").Click+=(a,b)=>Send(1);
 seek.MouseLeftButtonDown+=(a,b)=>{if(total>0&&seek.IsEnabled){drag=true;seek.CaptureMouse();Preview(b);}};
 seek.MouseMove+=(a,b)=>{if(drag)Preview(b);};
 seek.MouseLeftButtonUp+=(a,b)=>{if(!drag)return;Preview(b);drag=false;seek.ReleaseMouseCapture();Send(2);};
 seek.LostMouseCapture+=(a,b)=>{drag=false;};
 timer.Interval=TimeSpan.FromMilliseconds(75);timer.Tick+=(a,b)=>{try{Tick();}catch(Exception e){Log(e);}};timer.Start();try{new Lights().Start();Ambience.StartWidgets();}catch(Exception ex){Log(ex);}
 }
 void Preview(MouseEventArgs e){seconds=total*Math.Max(0,Math.Min(1,e.GetPosition(seek).X/seek.ActualWidth));Paint();}
 static string Time(double d){return ((int)d/60)+":"+((int)d%60).ToString("00");}
 void Paint(){double px=seek.ActualWidth*(total>0?Math.Max(0,Math.Min(1,seconds/total)):0);if(Math.Abs(elapsed.Width-px)>.1)elapsed.Width=px;if(Math.Abs(knob.Margin.Left-(px-5))>.1)knob.Margin=new Thickness(px-5,0,0,0);string a=Time(seconds),b=Time(total);if(pos.Text!=a)pos.Text=a;if(duration.Text!=b)duration.Text=b;}
 async void Send(int op){
 if(command||session==null)return;command=true;var s=session;
 try{bool ok; if(op==2){hold=Now.AddMilliseconds(700);ok=await Run(s.TryChangePlaybackPositionAsync((long)(Math.Min(seconds,Math.Max(0,total-.15))*10000000)));}
 else if(op<0)ok=await Run(s.TrySkipPreviousAsync());else if(op>0)ok=await Run(s.TrySkipNextAsync());else ok=await Run(s.TryTogglePlayPauseAsync());
 if(!ok)status.Text="NO DISPONIBLE";meta=last=DateTime.MinValue;
 }catch(Exception e){Log(e);}finally{command=false;}
 }
 bool IsBar(Pt p){IntPtr h=GetAncestor(WindowFromPoint(p),2);int pid;GetWindowThreadProcessId(h,out pid);if(pid==0)return false;
 try{using(var proc=Process.GetProcessById(pid))return proc.ProcessName.Equals("seelen-ui",StringComparison.OrdinalIgnoreCase);}catch{return false;}}
 DateTime previewUntil=DateTime.UtcNow.AddSeconds(Environment.GetCommandLineArgs().Contains("--preview")?75:-1);
 Pt idlePoint;bool outside;
 void Tick(){
 if(Now<previewUntil&&!w.IsVisible&&!busy){var bounds=System.Windows.Forms.Screen.PrimaryScreen.Bounds;cx=bounds.Left+bounds.Width/2;top=bounds.Top;scale=Math.Max(1,GetDpiForWindow(hwnd)/96.0);Update();return;}
 Pt p;if(!GetCursorPos(out p))return;
 if(w.IsVisible){
 if(Now>=previewUntil&&!drag&&(Math.Abs(p.X-cx)>236*scale||p.Y<top||p.Y>187*scale+top)){
 if((Now-away).TotalMilliseconds>210){w.Hide();currentScreen=int.MinValue;hover=Now;}return;}
 away=Now;if(!busy&&(Now-last).TotalMilliseconds>245)Update();return;}
 if(outside&&idlePoint.X==p.X&&idlePoint.Y==p.Y)return;
 outside=false;
 var b=System.Windows.Forms.Screen.FromPoint(new System.Drawing.Point(p.X,p.Y)).Bounds;
 if(p.Y>b.Top+88||Math.Abs(p.X-b.Left-b.Width/2)>340){idlePoint=p;outside=true;currentScreen=int.MinValue;return;}
 var h=GetAncestor(WindowFromPoint(p),2);scale=Math.Max(1,GetDpiForWindow(h)/96.0);
 int center=b.Left+b.Width/2;
 if(p.Y-b.Top>43*scale||Math.Abs(p.X-center)>Math.Min(182*scale,85*scale+b.Width*.058)||!IsBar(p)){currentScreen=int.MinValue;return;}
 if(currentScreen!=center){hover=Now;currentScreen=center;return;}
 if((Now-hover).TotalMilliseconds<285||busy)return;
 cx=center;top=b.Top;away=Now;Update();
 }
 void Show(){
 Pt p;GetCursorPos(out p);if(Now>=previewUntil&&(!IsBar(p)||Math.Abs(p.X-cx)>182*scale||p.Y<top||p.Y>top+44*scale))return;
 int width=(int)Math.Round(474*scale),height=(int)Math.Round(190*scale);
 SetWindowPos(hwnd,new IntPtr(-1),cx-width/2,top,width,height,16);
 w.Show();SetWindowPos(hwnd,new IntPtr(-1),cx-width/2,top,width,height,16);
 var shape=Get<Border>("shell");var transform=(ScaleTransform)shape.RenderTransform;
 var ease=new CubicEase{EasingMode=EasingMode.EaseOut};var dt=TimeSpan.FromMilliseconds(195);
 transform.BeginAnimation(ScaleTransform.ScaleYProperty,new DoubleAnimation(.24,1,dt){EasingFunction=ease});
 transform.BeginAnimation(ScaleTransform.ScaleXProperty,new DoubleAnimation(.83,1,dt){EasingFunction=ease});
 away=Now;
 }
 async void Update(){
 busy=true;last=Now;
 try{
 if(mgr==null)mgr=await Run(Manager.RequestAsync());
 session=mgr.GetSessions().FirstOrDefault(x=>x.SourceAppUserModelId.Equals("Arc.exe",StringComparison.OrdinalIgnoreCase))??mgr.GetCurrentSession();
 if(session==null){w.Hide();hover=Now.AddSeconds(1);return;}
 var info=session.GetPlaybackInfo();var t=session.GetTimelineProperties();active=info.PlaybackStatus==GlobalSystemMediaTransportControlsSessionPlaybackStatus.Playing;
 if(!drag&&Now>hold){
 total=Math.Max(0,t.EndTime.TotalSeconds);seconds=t.Position.TotalSeconds;
 double diff=(DateTimeOffset.UtcNow-t.LastUpdatedTime).TotalSeconds;
 if(active&&diff>0&&diff<total)seconds+=diff;
 seconds=Math.Max(0,Math.Min(total,seconds));
 seek.IsEnabled=info.Controls.IsPlaybackPositionEnabled&&total>0;
 seek.Opacity=seek.IsEnabled?1:.45;Paint();}
 if(playState!=active){playSymbol.Data=active?pauseGeometry:playGeometry;playButton.ToolTip=active?"Pausar":"Reproducir";playState=active;}

 status.Text=session.SourceAppUserModelId.Equals("Arc.exe",StringComparison.OrdinalIgnoreCase)?"ARC MUSIC":"MULTIMEDIA";
 if(!w.IsVisible||(Now-meta).TotalMilliseconds>780){
 meta=Now;var data=await Run(session.TryGetMediaPropertiesAsync());var k=data.Title+"|"+data.Artist+"|"+data.AlbumTitle;
 if(k!=key||cover.Background==null){
 song.Text=data.Title;artist.Text=data.Artist;key=k;
 cover.Background=null;
 try{if(data.Thumbnail!=null){using(var stream=await Run(data.Thumbnail.OpenReadAsync()))using(var reader=new DataReader(stream)){
 if(stream.Size>0&&stream.Size<15000000){var bytes=new byte[await Run(reader.LoadAsync((uint)stream.Size))];reader.ReadBytes(bytes);
 var img=new BitmapImage();img.BeginInit();img.CacheOption=BitmapCacheOption.OnLoad;img.DecodePixelWidth=250;img.StreamSource=new MemoryStream(bytes);img.EndInit();img.Freeze();cover.Background=new ImageBrush(img){Stretch=Stretch.UniformToFill};ApplyCoverPalette(img);}}}}catch(Exception e){Log(e);}
 if(cover.Background==null){cover.Background=new ImageBrush(new BitmapImage(new Uri(root+"Music.png")));ApplyCoverPalette(null);}
 }}
 if(!w.IsVisible){Show();Paint();}
 }catch(Exception e){Log(e);mgr=null;hover=Now;}finally{busy=false;}
 }
 void ApplyCoverPalette(BitmapSource image){
  if(image==null){shell.Background=shellBase;glassShade.Background=shadeBase;shell.BorderBrush=rimBase;elapsed.Background=elapsedBase;status.Foreground=new SolidColorBrush(Color.FromRgb(171,237,255));return;}
  var hue=CoverPalette.Hue(image);
  shell.Background=CoverPalette.Tint(shellBase,hue,.58);
  glassShade.Background=CoverPalette.Tint(shadeBase,hue,.55);
  shell.BorderBrush=CoverPalette.Tint(rimBase,hue,.25);
  elapsed.Background=CoverPalette.Tint(elapsedBase,hue,.46);
  var accent=new SolidColorBrush(CoverPalette.Shade(Color.FromRgb(204,204,204),hue,.35));accent.Freeze();status.Foreground=accent;
 }
 [STAThread]static void Main(){bool first;using(var m=new System.Threading.Mutex(true,@"Local\ARC-Island-v1",out first)){if(!first){if(Center.Requested)Center.Notify();return;}try{SetProcessDpiAwarenessContext(new IntPtr(-4));var a=new Application{ShutdownMode=ShutdownMode.OnExplicitShutdown};new Island().Start();new Center().Start();a.Run();}catch(Exception e){Log(e);}}}
}
