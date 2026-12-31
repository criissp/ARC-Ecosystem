using System;
using System.Diagnostics;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Media.Animation;
using System.Runtime.InteropServices;
using System.Threading;
using System.Linq;
using Forms=System.Windows.Forms;
using Windows.Devices.Radios;
[ComImport,Guid("5CDF2C82-841E-4546-9722-0CF74078229A"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
interface Volume {
 void Register();void Unregister();void Count();void Level();
 void Set(float level,ref Guid context);void Decibels();void Get(out float level);
 void Channel();void Scalar();void ReadChannel();void ReadScalar();
 void Mute(int value,ref Guid context);void Muted(out int value);
}
class Center {
 static EventWaitHandle signal=new EventWaitHandle(false,EventResetMode.AutoReset,@"Local\ARC-ControlCenter");
 public static bool Requested=Environment.GetCommandLineArgs().Contains("--center");
 public static void Notify(){signal.Set();}
 Window panel;DateTime closed;Slider slider;Volume device;bool syncing;int muted;
 T Find<T>(string name){return (T)panel.FindName(name);}
 void Label(string name,string text){Find<TextBlock>(name).Text=text;}
 readonly string[] items={
 "media-popup|E7F5|Mezclador","notifications|EA8F|Avisos","system-tray|E74A|Bandeja","keyboard-selector|E765|Teclado","suite|E790|ARC Ecosystem","win|E770|Sistema",
 "network-popup|E701|Redes Wi-Fi","wifi|E8F1|Redes guardadas","network-mobilehotspot|EC58|Zona móvil","network-vpn|E705|VPN","network-ethernet|E839|Ethernet",
 "bluetooth-popup|E702|Bluetooth","bluetooth|E772|Vincular equipo","mousetouchpad|E962|Mouse","printers|E749|Impresoras",
 "energy|E83F|Energía","batterysaver|EBA0|Ahorro","power-menu|E7E8|Encendido",
 "quick-settings|E706|Brillo y modo","display|E7F4|Pantallas","nightlight|E708|Luz nocturna","colors|E790|Colores",
 "sound|E767|Sonido","privacy-microphone|E720|Micrófono","focus|E916|Enfoque","calendar-popup|E787|Calendario","personalization-background|E91B|Fondo","windowsupdate|E895|Actualización"};
 readonly string[] titles={"Red e internet","Bluetooth","Batería y energía","Pantalla"};
 readonly int[][] groups={new[]{6,7,8,9,10},new[]{11,12,13,14},new[]{15,16,17},new[]{18,19,20,21}};
 readonly string prefs=Ambience.Dir+"favorites.txt";
 System.Collections.Generic.List<int> pins;
 bool detail;
 void InitPins(){
  pins=Enumerable.Range(0,6).ToList();
  if(!File.Exists(prefs))return;
  var keys=File.ReadAllLines(prefs);
  pins=keys.Select(k=>Array.FindIndex(items,a=>a.Split('|')[0]==k)).Where(n=>n>=0).Distinct().Take(9).ToList();
 }
 Button Tile(int n,bool small,bool edit){
  var values=items[n].Split('|');
  var b=new Button{Height=small?62:44,Tag=edit?"pin"+n:values[0],ToolTip=values[2]};
  var box=new StackPanel{Orientation=small?Orientation.Vertical:Orientation.Horizontal,Margin=new Thickness(small?0:16,0,0,0)};
  box.Children.Add(new TextBlock{Text=char.ConvertFromUtf32(Convert.ToInt32(values[1],16)),FontFamily=new System.Windows.Media.FontFamily("Segoe Fluent Icons"),FontSize=18,HorizontalAlignment=HorizontalAlignment.Center,VerticalAlignment=VerticalAlignment.Center});
  box.Children.Add(new TextBlock{Text=values[2],FontSize=small?11.4:13,TextAlignment=TextAlignment.Center,VerticalAlignment=VerticalAlignment.Center,Margin=small?new Thickness(0,6,0,0):new Thickness(14,0,0,0)});
  if(edit){
   var g=new Grid();g.Children.Add(box);
   g.Children.Add(new TextBlock{Name="mark",HorizontalAlignment=HorizontalAlignment.Right,VerticalAlignment=VerticalAlignment.Center,Margin=new Thickness(0,0,18,0),FontSize=18});
   b.Content=g;Mark(b,n);
  }else b.Content=box;
  return b;
 }
 void Mark(Button b,int n){
  bool on=pins.Contains(n);
  ((TextBlock)((Grid)b.Content).Children[1]).Text=on?"✓":"＋";
  b.Background=new System.Windows.Media.SolidColorBrush(on?System.Windows.Media.Color.FromArgb(160,20,108,206):System.Windows.Media.Color.FromArgb(80,18,32,46));
  Label("hint","Elige hasta 9 accesos. Se guardan al instante.   "+pins.Count+" / 9");
 }
 void Page(string tag){
  detail=tag!="home";
  var root=Find<StackPanel>("home");var sub=Find<StackPanel>("detail");
  root.Visibility=detail?Visibility.Collapsed:Visibility.Visible;
  sub.Visibility=Find<Button>("back").Visibility=detail?Visibility.Visible:Visibility.Collapsed;
  var list=Find<StackPanel>("options");list.Children.Clear();
  if(!detail){
   Label("heading","Centro de control");
   var grid=Find<System.Windows.Controls.Primitives.UniformGrid>("favorites");grid.Children.Clear();
   foreach(int n in pins)grid.Children.Add(Tile(n,true,false));
  }else{
   bool edit=tag=="edit";int group=edit?0:tag[5]-'0';
   Label("heading",edit?"Controles":titles[group]);
   Label("hint",edit?"Selecciona tus accesos":"Elige una opción para abrir sus ajustes.");
   foreach(int n in (edit?Enumerable.Range(0,items.Length):groups[group]))list.Children.Add(Tile(n,false,edit));
   ((ScrollViewer)list.Parent).ScrollToTop();
  }
  (detail?sub:root).BeginAnimation(UIElement.OpacityProperty,new DoubleAnimation(.42,1,TimeSpan.FromMilliseconds(150)));
 }
 public void Start(){
  var ui=Application.Current.Dispatcher;
  ThreadPool.RegisterWaitForSingleObject(signal,(s,t)=>ui.BeginInvoke(new Action(Toggle)),null,-1,false);
  if(Requested)Notify();
 }
 void Toggle(){
  try{
   if(panel!=null && panel.IsVisible){panel.Hide();return;}
   if((DateTime.UtcNow-closed).TotalMilliseconds<280)return;
   if(panel==null){
    using(var f=File.OpenRead(Ambience.Dir+"Center.xaml"))panel=(Window)System.Windows.Markup.XamlReader.Load(f);
    if(Environment.GetCommandLineArgs().Contains("--test-center"))panel.ShowInTaskbar=true;
    InitPins();panel.Deactivated+=(s,e)=>{if(panel.IsVisible){closed=DateTime.UtcNow;panel.Hide();}};
    panel.Closing+=(s,e)=>{e.Cancel=true;panel.Hide();};
    panel.KeyDown+=(s,e)=>{if(e.Key==System.Windows.Input.Key.Escape){if(detail)Page("home");else panel.Hide();}};
    panel.AddHandler(Button.ClickEvent,new RoutedEventHandler(Click));
    slider=Find<Slider>("volume");
    slider.ValueChanged+=(s,e)=>{if(syncing||device==null)return;try{Guid g=Guid.Empty;device.Set((float)slider.Value/100,ref g);Display();}catch(COMException){Audio();}};
   }
   var screen=Forms.Screen.FromPoint(Forms.Cursor.Position);
   var b=screen.Bounds;int rightGap=14;
   try{
    var led=Ambience.Read();
    if(led.Enabled && (led.Monitor==2 || (led.Monitor==1)==screen.Primary) && led.Side!=1)
     rightGap=Math.Max(rightGap,led.Side==3?Math.Max(32,(int)Math.Ceiling(led.Width*3.88)+2)+8:led.Width*5+8);
   }catch(Exception ex){Island.Log(ex);}
   panel.Left=b.Right-385;panel.Top=b.Top+52;
   Page("home");panel.Show();panel.Activate();panel.UpdateLayout();
   double scale=System.Windows.Media.VisualTreeHelper.GetDpi(panel).DpiScaleX;
   panel.Left=(b.Right-rightGap)/scale-panel.ActualWidth;panel.Top=b.Top/scale+48;

   var anim=new DoubleAnimation(0.55,1,TimeSpan.FromMilliseconds(170)){EasingFunction=new QuadraticEase{EasingMode=EasingMode.EaseOut}};
   panel.BeginAnimation(Window.OpacityProperty,anim);
   panel.BeginAnimation(Window.TopProperty,new DoubleAnimation(panel.Top-8,panel.Top,anim.Duration){EasingFunction=anim.EasingFunction,FillBehavior=FillBehavior.Stop});
   Audio();Status();RefreshVolume();
  }catch(Exception ex){Island.Log(ex.GetBaseException());}
 }
 async void RefreshVolume(){
  int version=++generation;
  while(panel.IsVisible && version==generation){
   await System.Threading.Tasks.Task.Delay(450);
   if(version!=generation || !panel.IsVisible || slider.IsMouseCaptureWithin || device==null)continue;
   try{float current;device.Get(out current);device.Muted(out muted);syncing=true;slider.Value=current*100;Display();}
   catch(COMException){Audio();}finally{syncing=false;}
  }
 }
 int generation;
 void Display(){
  Label("vol",muted==1?"Silenciado":Math.Round(slider.Value)+" %");
  Label("speaker",muted==1||slider.Value<1?"\uE74F":"\uE767");
 }
 void Audio(){
  syncing=true;
  try{
   if(device!=null)Marshal.ReleaseComObject(device);device=null;
   device=Lights.Output<Volume>();float n;device.Get(out n);device.Muted(out muted);
   slider.IsEnabled=true;slider.Value=n*100;Display();
  }catch(COMException){slider.IsEnabled=false;Label("vol","Sin salida");}
  finally{syncing=false;}
 }
 async void Status(){
  var p=Forms.SystemInformation.PowerStatus;
  Label("power",(p.BatteryLifePercent>=0&&p.BatteryLifePercent<=1?Math.Round(p.BatteryLifePercent*100)+"% · ":"")+(p.PowerLineStatus==Forms.PowerLineStatus.Online?"Conectado":"En uso"));
  try{
   var radios=await Island.Run(Radio.GetRadiosAsync());
   foreach(var radio in radios){
    string state=radio.State==RadioState.On?"Activado":"Desactivado";
    if(radio.Kind==RadioKind.Bluetooth || radio.Kind==RadioKind.WiFi){
     bool bt=radio.Kind==RadioKind.Bluetooth;
     Label(bt?"bt":"net",state);
     Find<Border>(bt?"Blue":"Wifi").Background=new System.Windows.Media.SolidColorBrush(radio.State==RadioState.On?System.Windows.Media.Color.FromRgb(30,122,221):System.Windows.Media.Color.FromArgb(44,255,255,255));
    }

   }
  }catch(Exception){Label("net","Ver redes");Label("bt","Dispositivos");}
 }
 void Click(object sender,RoutedEventArgs e){
  var button=e.OriginalSource as Button;if(button==null||button.Tag==null)return;
  var tag=button.Tag.ToString();
  try{
   if(tag=="home"||tag=="edit"||tag.StartsWith("group")){Page(tag);return;}
   if(tag.StartsWith("pin")){
    int n=int.Parse(tag.Substring(3));
    if(!pins.Remove(n)){
     if(pins.Count>=9){Label("hint","Quita un acceso para añadir otro.   9 / 9");return;}
     pins.Add(n);
    }
    try{
     string tmp=prefs+".tmp";File.WriteAllLines(tmp,pins.Select(k=>items[k].Split('|')[0]));
     if(File.Exists(prefs))File.Replace(tmp,prefs,null);else File.Move(tmp,prefs);
    }catch{InitPins();Mark(button,n);throw;}
    Mark(button,n);return;
   }
   if(tag=="mute"){
    if(device!=null){Guid g=Guid.Empty;device.Muted(out muted);device.Mute(1-muted,ref g);device.Muted(out muted);Display();}
    return;
   }
   panel.Hide();
   if(tag=="suite")Process.Start(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),@"AppData\Local\ARC Identity\Suite\Suite.exe"));
   else if(tag=="energy"||tag=="win")Process.Start(tag=="energy"?"ms-settings:powersleep":"ms-settings:");
   else if(tag!="settings" && tag!="system-tray" && tag!="notifications" && tag!="power-menu" && tag!="keyboard-selector" && tag!="quick-settings" && !tag.EndsWith("-popup"))Process.Start("ms-settings:"+(tag=="wifi"?"network-wifisettings":tag));
   else Process.Start(new ProcessStartInfo(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),@"Microsoft\WindowsApps\slu.exe"),tag=="settings"?"settings":"widget trigger @seelen/"+tag){UseShellExecute=false,CreateNoWindow=true});
  }catch(Exception ex){Island.Log(ex);}
 }
}
