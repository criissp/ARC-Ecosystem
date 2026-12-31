using System;using System.Drawing;using System.Drawing.Drawing2D;using System.Drawing.Imaging;using System.IO;using System.Text;using System.Collections.Generic;using System.Runtime.InteropServices;
class ArcBrand{
  static int[] sizes={16,20,24,32,40,48,64,128,256};
  static GraphicsPath Rounded(float x,float y,float w,float h,float r){var p=new GraphicsPath();p.AddArc(x,y,r*2,r*2,180,90);p.AddArc(x+w-r*2,y,r*2,r*2,270,90);p.AddArc(x+w-r*2,y+h-r*2,r*2,r*2,0,90);p.AddArc(x,y+h-r*2,r*2,r*2,90,90);p.CloseFigure();return p;}
  static byte[] IconImage(int size){
    using(var bmp=new Bitmap(size,size,PixelFormat.Format32bppArgb))using(var g=Graphics.FromImage(bmp)){
      g.SmoothingMode=SmoothingMode.AntiAlias;g.PixelOffsetMode=PixelOffsetMode.HighQuality;g.ScaleTransform(size/256f,size/256f);g.Clear(Color.Transparent);
      using(var shape=Rounded(7,7,242,242,56))using(var bg=new LinearGradientBrush(new PointF(0,0),new PointF(256,256),Color.FromArgb(255,31,43,61),Color.FromArgb(255,8,13,23))){g.FillPath(bg,shape);using(var edge=new Pen(Color.FromArgb(255,67,87,111),2.5f))g.DrawPath(edge,shape);}
      using(var p=new Pen(Color.FromArgb(255,42,66,85),4)){g.DrawEllipse(p,41,41,174,174);}
      using(var p=new Pen(Color.FromArgb(255,38,148,205),10)){p.StartCap=LineCap.Round;p.EndCap=LineCap.Round;g.DrawArc(p,42,42,172,172,-81,70);g.DrawArc(p,42,42,172,172,39,70);g.DrawArc(p,42,42,172,172,159,70);}
      using(var p=new Pen(Color.FromArgb(255,138,236,255),12)){p.StartCap=LineCap.Round;p.EndCap=LineCap.Round;g.DrawArc(p,42,42,172,172,-81,63);g.DrawArc(p,42,42,172,172,39,63);g.DrawArc(p,42,42,172,172,159,63);}
      using(var p=new Pen(Color.FromArgb(255,54,102,133),4)){g.DrawEllipse(p,66,66,124,124);}
      using(var core=new SolidBrush(Color.FromArgb(255,15,35,51)))g.FillEllipse(core,70,70,116,116);
      // Original glyph: a triangular A-shaped energy core with an audio bar.
      PointF[] triangle={new PointF(128,85),new PointF(171,160),new PointF(85,160),new PointF(128,85)};
      using(var p=new Pen(Color.FromArgb(255,38,133,184),19)){p.LineJoin=LineJoin.Round;g.DrawLines(p,triangle);}
      using(var p=new Pen(Color.FromArgb(255,202,248,255),10)){p.LineJoin=LineJoin.Round;g.DrawLines(p,triangle);}
      using(var p=new Pen(Color.FromArgb(255,100,220,255),8)){p.StartCap=LineCap.Round;p.EndCap=LineCap.Round;g.DrawLine(p,114,138,142,138);}
      using(var stream=new MemoryStream()){bmp.Save(stream,ImageFormat.Png);return stream.ToArray();}
    }
  }
  static byte[] Ico(byte[][] pictures){using(var m=new MemoryStream())using(var w=new BinaryWriter(m)){w.Write((ushort)0);w.Write((ushort)1);w.Write((ushort)pictures.Length);int offset=6+16*pictures.Length;for(int i=0;i<pictures.Length;i++){w.Write((byte)(sizes[i]==256?0:sizes[i]));w.Write((byte)(sizes[i]==256?0:sizes[i]));w.Write((byte)0);w.Write((byte)0);w.Write((ushort)1);w.Write((ushort)32);w.Write(pictures[i].Length);w.Write(offset);offset+=pictures[i].Length;}foreach(var png in pictures)w.Write(png);return m.ToArray();}}
  static byte[] Group(byte[][] pics){using(var m=new MemoryStream())using(var w=new BinaryWriter(m)){w.Write((ushort)0);w.Write((ushort)1);w.Write((ushort)pics.Length);for(int i=0;i<pics.Length;i++){w.Write((byte)(sizes[i]==256?0:sizes[i]));w.Write((byte)(sizes[i]==256?0:sizes[i]));w.Write((byte)0);w.Write((byte)0);w.Write((ushort)1);w.Write((ushort)32);w.Write(pics[i].Length);w.Write((ushort)(i+1));}return m.ToArray();}}
  static void Align(BinaryWriter w){while(w.BaseStream.Position%4!=0)w.Write((byte)0);}
  static byte[] Block(string key,ushort type,byte[] value,params byte[][] children){
    using(var m=new MemoryStream())using(var w=new BinaryWriter(m)){w.Write((ushort)0);w.Write((ushort)(type==1?value.Length/2:value.Length));w.Write(type);w.Write(Encoding.Unicode.GetBytes(key+"\0"));Align(w);w.Write(value);foreach(var child in children){Align(w);w.Write(child);}int len=(int)m.Length; m.Position=0;w.Write((ushort)len);return m.ToArray();}
  }
  static byte[] Text(string key,string value){return Block(key,1,Encoding.Unicode.GetBytes(value+"\0"));}
  static byte[] Version(){byte[] fixedInfo;using(var m=new MemoryStream())using(var w=new BinaryWriter(m)){foreach(uint n in new uint[]{0xFEEF04BD,0x00010000,2,0x00030000,2,0x00030000,0x3f,0,0x40004,1,0,0,0})w.Write(n);fixedInfo=m.ToArray();}
    var table=Block("040904B0",1,new byte[0],Text("CompanyName","Rustify contributors"),Text("FileDescription","ARC Music"),Text("FileVersion","0.2.3"),Text("InternalName","ARC Music"),Text("LegalCopyright","Copyright (c) 2026 Rustify"),Text("OriginalFilename","Arc.exe"),Text("ProductName","ARC Music"),Text("ProductVersion","0.2.3"),Text("Comments","Arc - personal branding of Rustify (MIT)"));
    var sf=Block("StringFileInfo",1,new byte[0],table);
    var vf=Block("VarFileInfo",1,new byte[0],Block("Translation",0,new byte[]{9,4,0xb0,4}));
    return Block("VS_VERSION_INFO",0,fixedInfo,sf,vf);
  }
  [DllImport("kernel32",SetLastError=true,CharSet=CharSet.Unicode)]static extern IntPtr BeginUpdateResource(string filename,bool delete);
  [DllImport("kernel32",SetLastError=true,CharSet=CharSet.Unicode)]static extern bool UpdateResource(IntPtr h,IntPtr type,IntPtr name,ushort lang,byte[] data,uint length);
  [DllImport("kernel32",SetLastError=true,CharSet=CharSet.Unicode)]static extern bool EndUpdateResource(IntPtr h,bool discard);
  static void Put(IntPtr h,int type,int name,byte[] b){if(!UpdateResource(h,(IntPtr)type,(IntPtr)name,0x0409,b,(uint)b.Length))throw new System.ComponentModel.Win32Exception(Marshal.GetLastWin32Error());}
  static void Main(string[] args){byte[][] pics=new byte[sizes.Length][];using(var r=new BinaryReader(File.OpenRead(args[0]))){for(int i=0;i<sizes.Length;i++){r.BaseStream.Position=6+16*i+8;int len=r.ReadInt32();r.BaseStream.Position=r.ReadInt32();pics[i]=r.ReadBytes(len);}}   if(args.Length>1){IntPtr h=BeginUpdateResource(args[1],false);if(h==IntPtr.Zero)throw new System.ComponentModel.Win32Exception(Marshal.GetLastWin32Error());bool good=false;try{for(int i=0;i<pics.Length;i++)Put(h,3,i+1,pics[i]);Put(h,14,1,Group(pics));Put(h,16,1,Version());good=true;}finally{if(!EndUpdateResource(h,!good))throw new System.ComponentModel.Win32Exception(Marshal.GetLastWin32Error());}}
  }
}
