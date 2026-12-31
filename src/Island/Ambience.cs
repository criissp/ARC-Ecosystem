using System;
using System.IO;
using System.Diagnostics;
using System.Web.Script.Serialization;
using System.Collections.Generic;
class Ambience {
 public bool Enabled=true;
 public string Left="#59DFFF",Right="#AD91FF";
 public int Monitor=0,Side=0,Width=5,Length=82,Position=50,Intensity=85,Response=55;
 public static readonly string Dir=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),@"ARC Identity\Island\");
 public static string Led=Dir+"led.json", Widgets=Dir+"widgets.json";
 static JavaScriptSerializer json=new JavaScriptSerializer();
 public static Ambience Read(){return File.Exists(Led)?json.Deserialize<Ambience>(File.ReadAllText(Led)):new Ambience();}
 public static void Write(string path,object value){
  string tmp=path+".tmp";
  File.WriteAllText(tmp,json.Serialize(value));
  if(File.Exists(path))File.Replace(tmp,path,null);else File.Move(tmp,path);
 }
 public static bool Desktop(bool? enable=null){
  var cfg=json.Deserialize<Dictionary<string,object>>(File.ReadAllText(Widgets));
  var desktop=(Dictionary<string,object>)cfg["desktop"];
  if(enable.HasValue && (bool)desktop["enabled"]!=enable.Value){
   desktop["enabled"]=enable.Value;Write(Widgets,cfg);
  }
  return (bool)desktop["enabled"];
 }
 public static void StartWidgets(){
  if(Process.GetProcessesByName("norbanner").Length==0 && Desktop())Nor("");
 }
 public static Process Nor(string args){
  var p=new ProcessStartInfo(Path.Combine(Dir,@"..\..\Programs\Norbanner\norbanner.exe"),args){UseShellExecute=false,CreateNoWindow=true};
  p.EnvironmentVariables["NORBANNER_CONFIG"]=Widgets;
  return Process.Start(p);
 }
}
