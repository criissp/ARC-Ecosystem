using System;using System.IO;using System.Text;using System.Runtime.InteropServices;
class ArcBrand{
  static void Align(BinaryWriter w){while(w.BaseStream.Position%4!=0)w.Write((byte)0);}
  static byte[] Block(string key,ushort type,byte[] value,params byte[][] children){
    using(var m=new MemoryStream())using(var w=new BinaryWriter(m)){w.Write((ushort)0);w.Write((ushort)(type==1?value.Length/2:value.Length));w.Write(type);w.Write(Encoding.Unicode.GetBytes(key+"\0"));Align(w);w.Write(value);foreach(var child in children){Align(w);w.Write(child);}int len=(int)m.Length; m.Position=0;w.Write((ushort)len);return m.ToArray();}
  }
  static byte[] Text(string key,string value){return Block(key,1,Encoding.Unicode.GetBytes(value+"\0"));}
  static byte[] Version(System.Diagnostics.FileVersionInfo v){
    uint fileMS=((uint)v.FileMajorPart<<16)|(uint)v.FileMinorPart, fileLS=((uint)v.FileBuildPart<<16)|(uint)v.FilePrivatePart;
    uint prodMS=((uint)v.ProductMajorPart<<16)|(uint)v.ProductMinorPart, prodLS=((uint)v.ProductBuildPart<<16)|(uint)v.ProductPrivatePart;
    byte[] fixedInfo;using(var m=new MemoryStream())using(var w=new BinaryWriter(m)){foreach(uint n in new uint[]{0xFEEF04BD,0x00010000,fileMS,fileLS,prodMS,prodLS,0x3f,0,0x40004,1,0,0,0})w.Write(n);fixedInfo=m.ToArray();}
    var table=Block("040904B0",1,new byte[0],Text("CompanyName","Rustify contributors"),Text("FileDescription","ARC Music"),Text("FileVersion",v.FileVersion),Text("InternalName","ARC Music"),Text("LegalCopyright",v.LegalCopyright??"Rustify (MIT)"),Text("OriginalFilename",v.OriginalFilename??"Rustify.exe"),Text("ProductName","ARC Music"),Text("ProductVersion",v.ProductVersion),Text("Comments","Personal ARC branding of Rustify (MIT)"));
    return Block("VS_VERSION_INFO",0,fixedInfo,Block("StringFileInfo",1,new byte[0],table),Block("VarFileInfo",1,new byte[0],Block("Translation",0,new byte[]{9,4,0xb0,4})));
  }

  [DllImport("kernel32",SetLastError=true,CharSet=CharSet.Unicode)]static extern IntPtr BeginUpdateResource(string filename,bool delete);
  [DllImport("kernel32",SetLastError=true,CharSet=CharSet.Unicode)]static extern bool UpdateResource(IntPtr h,IntPtr type,IntPtr name,ushort lang,byte[] data,uint length);
  [DllImport("kernel32",SetLastError=true,CharSet=CharSet.Unicode)]static extern bool EndUpdateResource(IntPtr h,bool discard);
    static void Put(IntPtr h,int type,int name,byte[] b,ushort lang=0x0409){if(!UpdateResource(h,(IntPtr)type,(IntPtr)name,lang,b,(uint)b.Length))throw new System.ComponentModel.Win32Exception(Marshal.GetLastWin32Error());}
  delegate bool LanguageCallback(IntPtr module,IntPtr type,IntPtr name,ushort lang,IntPtr state);
  [DllImport("kernel32",CharSet=CharSet.Unicode,SetLastError=true)]static extern IntPtr LoadLibraryEx(string path,IntPtr reserved,uint flags);
  [DllImport("kernel32",SetLastError=true)]static extern bool FreeLibrary(IntPtr module);
  [DllImport("kernel32",CharSet=CharSet.Unicode,SetLastError=true)]static extern bool EnumResourceLanguages(IntPtr module,IntPtr type,IntPtr name,LanguageCallback callback,IntPtr state);
  static ushort[] Languages(string file){
    var langs=new System.Collections.Generic.List<ushort>();
    IntPtr h=LoadLibraryEx(file,IntPtr.Zero,2);if(h==IntPtr.Zero)throw new System.ComponentModel.Win32Exception(Marshal.GetLastWin32Error());
    try{if(!EnumResourceLanguages(h,(IntPtr)16,(IntPtr)1,(m,t,n,l,s)=>{langs.Add(l);return true;},IntPtr.Zero))throw new System.ComponentModel.Win32Exception(Marshal.GetLastWin32Error());}finally{FreeLibrary(h);}
    return langs.ToArray();
  }
  // Never invalidate a signed vendor binary. The certificate table is the PE security directory.
  static bool HasCertificate(string file){
    using(var s=File.OpenRead(file))using(var r=new BinaryReader(s)){
      s.Position=0x3c;int pe=r.ReadInt32();s.Position=pe;if(r.ReadUInt32()!=0x4550)throw new IOException("Not PE");
      s.Position=pe+24;int magic=r.ReadUInt16();if(magic!=0x20b&&magic!=0x10b)throw new IOException("Unknown PE type");
      s.Position=pe+24+(magic==0x20b?112:96)+32;return r.ReadUInt32()!=0||r.ReadUInt32()!=0;
    }
  }
  public static bool Rebrand(string file,string ico){
    if(!File.Exists(file)||!File.Exists(ico))return false;
    var v=System.Diagnostics.FileVersionInfo.GetVersionInfo(file);
    if(v.ProductName=="ARC Music")return true;
    if(v.ProductName!="Rustify"||!String.Equals(v.OriginalFilename,"Rustify.exe",StringComparison.OrdinalIgnoreCase))return false;
    if(HasCertificate(file))return false;
    foreach(var p in System.Diagnostics.Process.GetProcessesByName(Path.GetFileNameWithoutExtension(file)))using(p){
      // No restart and no interruption to music; retry on the next scheduled run.
      try{if(String.Equals(p.MainModule.FileName,file,StringComparison.OrdinalIgnoreCase))return false;}catch{return false;}
    }
    string next=file+".arc-next", backup=file+".before-arc.bak";
    var stamp=File.GetLastWriteTimeUtc(file);long size=new FileInfo(file).Length;
    File.Copy(file,next,true);
    try{
      // Build the group directly from the ICO: preserve dimensions, bit depth and data.
      byte[] bytes=File.ReadAllBytes(ico);
      using(var r=new BinaryReader(new MemoryStream(bytes)))using(var g=new MemoryStream())using(var w=new BinaryWriter(g)){
        if(r.ReadUInt16()!=0||r.ReadUInt16()!=1)throw new IOException("Invalid ICO");
        int count=r.ReadUInt16();if(count<1||count>32)throw new IOException("Invalid icon count");
        w.Write((ushort)0);w.Write((ushort)1);w.Write((ushort)count);
        var langs=Languages(next); IntPtr h=BeginUpdateResource(next,false);if(h==IntPtr.Zero)throw new System.ComponentModel.Win32Exception(Marshal.GetLastWin32Error());
        bool good=false;try{
          for(int i=0;i<count;i++){
            r.BaseStream.Position=6+16*i;byte[] header=r.ReadBytes(12);int len=BitConverter.ToInt32(header,8),off=r.ReadInt32();
            if(len<=0||off<6+16*count||(long)off+len>bytes.Length)throw new IOException("Invalid ICO image");
            w.Write(header);w.Write((ushort)(i+1));byte[] image=new byte[len];Buffer.BlockCopy(bytes,off,image,0,len);Put(h,3,i+1,image);
          }
          Put(h,14,1,g.ToArray()); foreach(ushort lang in langs)Put(h,16,1,Version(v),lang);good=true;
        }finally{if(!EndUpdateResource(h,!good))throw new System.ComponentModel.Win32Exception(Marshal.GetLastWin32Error());}
      }
      var after=System.Diagnostics.FileVersionInfo.GetVersionInfo(next);
      if(after.ProductName!="ARC Music"||after.ProductVersion!=v.ProductVersion||after.FileVersion!=v.FileVersion)throw new IOException("Branding verification failed");
      if(File.GetLastWriteTimeUtc(file)!=stamp||new FileInfo(file).Length!=size)throw new IOException("Update in progress");
      File.Replace(next,file,backup);return true;
    }finally{if(File.Exists(next))File.Delete(next);}
  }
  static int Main(string[] args){try{return args.Length==2&&Rebrand(args[1],args[0])?0:1;}catch{return 2;}}
}
