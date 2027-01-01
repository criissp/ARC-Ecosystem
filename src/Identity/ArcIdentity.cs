using System;
using System.IO;
using System.Diagnostics;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Web.Script.Serialization;
using System.Threading;

class ArcIdentity {
 static string root = AppDomain.CurrentDomain.BaseDirectory;
 static string menu = Environment.GetFolderPath(Environment.SpecialFolder.Programs);
 static string roaming = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
 static JavaScriptSerializer json = new JavaScriptSerializer { MaxJsonLength=16777216 };
 static bool Same(string a,string b) { return String.Equals(a,b,StringComparison.OrdinalIgnoreCase); }
 static dynamic shell = Activator.CreateInstance(Type.GetTypeFromProgID("WScript.Shell"));
 static string[] names={"ARC Desktop","ARC Music","ARC Monitor","ARC Gaming","ARC AirDrop","ARC Preview","ARC Control","ARC Audio","ARC Ecosystem"};
 static string[] originals={"Seelen UI","Rustify","Argus","Playnite","LocalSend","QuickLook","Twinkle Tray","EarTrumpet","ARC Suite"};
 static string links, legacy;
 static void Link(string file,string target,string args,string label,string icon) {
   dynamic l=shell.CreateShortcut(file);
   if(File.Exists(file) && Same(l.TargetPath,target) && l.Arguments==args && l.Description==label && Same(l.IconLocation,icon)) return;
   l.TargetPath=target; l.Arguments=args; l.Description=label; l.IconLocation=icon; l.Save();
 }
 static void SaveText(string file,string old,string next) {
   if(old==next)return;
   string tmp=file+".arc.tmp"; File.WriteAllText(tmp,next,new UTF8Encoding(false));
   if(File.ReadAllText(file)!=old) throw new IOException("Concurrent configuration change");
   File.Replace(tmp,file,file+".before-arc.bak");
 }
 static void RestoreNorbanner(string file,string logo) {
   if(!File.Exists(file)||!File.Exists(logo))return;
   string raw=File.ReadAllText(file); var bar=(Dictionary<string,object>)json.Deserialize<Dictionary<string,object>>(raw)["bar"];
   string next=raw;
   foreach(var entry in new[]{new KeyValuePair<string,string>("defaultTitle","ARC"),new KeyValuePair<string,string>("logo",logo)}) {
     object value; if(!bar.TryGetValue(entry.Key,out value)||!(value is string)||Equals(value,entry.Value))continue;
     string pattern="(\""+entry.Key+"\"\\s*:\\s*)"+Regex.Escape(json.Serialize(value));
     if(Regex.Matches(next,pattern).Count!=1)throw new IOException("Ambiguous "+entry.Key);
     next=Regex.Replace(next,pattern,m=>m.Groups[1].Value+json.Serialize(entry.Value));
   }
   SaveText(file,raw,next);
 }
 static void RestoreDock(Dictionary<string,string> targets) {
   string file=Path.Combine(roaming,@"com.seelen.seelen-ui\data\seelen-weg\state.yml");
   if(!File.Exists(file))return;
   string raw=File.ReadAllText(file);
   string next=Regex.Replace(raw,@"(?m)^(\s*displayName: )[^\r\n]*(\r?\n[ \t]*umid: [^\r\n]*\r?\n[ \t]*path: )([^\r\n]+)",m=>{
       string name; return targets.TryGetValue(m.Groups[3].Value.Trim('\'','"'),out name)?m.Groups[1].Value+name+m.Groups[2].Value+m.Groups[3].Value:m.Value;
   });
   SaveText(file,raw,next);
 }
 static void RetireDuplicate(string original,string target,string args,string alias) {
   // Only user-owned, exactly matching vendor shortcuts; retain copies outside Start.
   foreach(string f in Directory.GetFiles(menu,original+".lnk",SearchOption.AllDirectories)) {
     if(!Same(Path.GetFileNameWithoutExtension(f),original))continue;
     dynamic l=shell.CreateShortcut(f);
     if(!Same(l.TargetPath,target)||l.Arguments!=args||!File.Exists(alias))continue;
     string backup=Path.Combine(root,"OriginalShortcuts",f.Substring(menu.Length+1));
     Directory.CreateDirectory(Path.GetDirectoryName(backup));
     if(File.Exists(backup))backup=Path.Combine(Path.GetDirectoryName(backup),Path.GetFileNameWithoutExtension(backup)+"-"+DateTime.UtcNow.Ticks+".lnk");
     File.Move(f,backup);
   }
 }
 static int Main(string[] args) {
   using(var mutex=new Mutex(false,@"Local\ARC-Identity-v2")) {
     if(!mutex.WaitOne(args.Length==1&&args[0]=="--launch-music"?20000:0))return 0;
     try {
       if(args.Length==2 && args[0]=="--test-music")return ArcBrand.Rebrand(args[1],Path.Combine(root,"Reactor.ico"))?0:1;
       links=Path.Combine(root,"Links"); legacy=args.Length==1?args[0]:null;
       if(legacy=="--launch-music") {
         dynamic music=shell.CreateShortcut(Path.Combine(links,"ARC Music.lnk"));
         string target=music.TargetPath;
         if(!File.Exists(target))return 1;
         try{ArcBrand.Rebrand(target,Path.Combine(root,"Reactor.ico"));}catch(Exception e){File.WriteAllText(Path.Combine(root,"identity-errors.txt"),e.Message);}
         Process.Start(new ProcessStartInfo(target,music.Arguments){WorkingDirectory=Path.GetDirectoryName(target),UseShellExecute=true});
         return 0;
       }
       Directory.CreateDirectory(links);
       string folder=Path.Combine(menu,"ARC Ecosystem");
       Directory.CreateDirectory(folder);
       var targets=new Dictionary<string,string>(StringComparer.OrdinalIgnoreCase);
       var errors=new List<string>();
       for(int i=0;i<names.Length;i++)try {
         string name=names[i], canonical=Path.Combine(links,name+".lnk");
         if(name=="ARC Ecosystem"&&!File.Exists(canonical))
           Link(canonical,Path.Combine(root,@"Suite\Suite.exe"),"",name,Path.Combine(root,@"Suite\ARC Desktop.ico")+",0");
         if(!File.Exists(canonical))continue;
         dynamic l=shell.CreateShortcut(canonical);
         string target=l.TargetPath, parameters=l.Arguments;
         if(!File.Exists(target)) {errors.Add(name+": target unavailable");continue;}
         string icon=Path.Combine(root,"Suite",name=="ARC Ecosystem"?"ARC Desktop.ico":name+".ico")+",0";
         if(!File.Exists(icon.Substring(0,icon.Length-2)))continue;
         Link(canonical,target,parameters,name,icon);
         string launcher=name=="ARC Music"?Path.Combine(root,"ArcIdentity.exe"):target;
         string launchArgs=name=="ARC Music"?"--launch-music":parameters;
         string alias=Path.Combine(folder,name+".lnk"); Link(alias,launcher,launchArgs,name,icon);
         if(!String.IsNullOrEmpty(legacy)&&Directory.Exists(legacy))Link(Path.Combine(legacy,name+".lnk"),launcher,launchArgs,name,icon);
         if(name!="ARC Audio")targets[target]=name; targets[alias]=name; targets[canonical]=name;
         if(!String.IsNullOrEmpty(legacy))targets[Path.Combine(legacy,name+".lnk")]=name;
         if(name!="ARC Ecosystem" && name!="ARC Audio" && name!="ARC Desktop")RetireDuplicate(originals[i],target,parameters,alias);
         if(name=="ARC Music") {
           string startup=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Startup),"Arc.lnk");
           if(File.Exists(startup)){dynamic st=shell.CreateShortcut(startup);if(Same(st.TargetPath,target)||Same(st.TargetPath,launcher))Link(startup,launcher,launchArgs,name,icon);}
           ArcBrand.Rebrand(target,Path.Combine(root,"Reactor.ico"));
         }
       }catch(Exception e){errors.Add(names[i]+": "+e.Message);}
       try{RestoreNorbanner(Path.Combine(roaming,@"Norbanner\shell.json"),Path.Combine(root,"Reactor.png"));}catch(Exception e){errors.Add("Norbanner: "+e.Message);}
       try{RestoreDock(targets);}catch(Exception e){errors.Add("Dock: "+e.Message);}
       if(errors.Count>0){File.WriteAllLines(Path.Combine(root,"identity-errors.txt"),errors);return 1;}
       if(File.Exists(Path.Combine(root,"identity-errors.txt")))File.Delete(Path.Combine(root,"identity-errors.txt"));
       return 0;
     }catch(Exception e){File.WriteAllText(Path.Combine(root,"identity-errors.txt"),e.Message);return 1;}
     finally{mutex.ReleaseMutex();}
   }
 }
}
