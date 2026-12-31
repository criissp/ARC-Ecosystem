using System;
using System.Windows.Media;
using System.Windows.Media.Imaging;

// Sample the cover once per track, using the same 18px wash and saturation weighting as Norbanner.
static class CoverPalette {
 const int Side=18;
 static int Clamp(int x){return Math.Max(0,Math.Min(Side-1,x));}
 public static Color Hue(BitmapSource image){
  var src=new FormatConvertedBitmap(image,PixelFormats.Bgra32,null,0);
  int w=src.PixelWidth,h=src.PixelHeight; var pixels=new byte[w*h*4];src.CopyPixels(pixels,w*4,0);
  var wash=new byte[Side*Side*3];var temp=new byte[wash.Length];
  for(int y=0;y<Side;y++)for(int x=0;x<Side;x++){
   int x0=x*w/Side,x1=Math.Min(w,Math.Max(x0+1,(x+1)*w/Side));
   int y0=y*h/Side,y1=Math.Min(h,Math.Max(y0+1,(y+1)*h/Side));
   int n=(x1-x0)*(y1-y0);if(n==0)continue;
   for(int c=0;c<3;c++){int sum=0;for(int yy=y0;yy<y1;yy++)for(int xx=x0;xx<x1;xx++)sum+=pixels[(yy*w+xx)*4+c];wash[(y*Side+x)*3+c]=(byte)(sum/n);}
  }
  for(int pass=0;pass<3;pass++){Blur(wash,temp,true);Blur(temp,wash,false);}
  double r=0,g=0,b=0,total=0;
  for(int p=0;p<wash.Length;p+=3){
   double br=wash[p]/255.0,gr=wash[p+1]/255.0,rr=wash[p+2]/255.0;
   double max=Math.Max(rr,Math.Max(gr,br)),min=Math.Min(rr,Math.Min(gr,br));
   double sat=max>0?(max-min)/max:0,weight=sat*sat*max+.0005;
   r+=rr*weight;g+=gr*weight;b+=br*weight;total+=weight;
  }
  r/=total;g/=total;b/=total;double hi=Math.Max(r,Math.Max(g,b)),lo=Math.Min(r,Math.Min(g,b));
  if(hi<.02||(hi-lo)/hi<.12)return Colors.White;
  return Color.FromRgb((byte)Math.Round(r/hi*255),(byte)Math.Round(g/hi*255),(byte)Math.Round(b/hi*255));
 }
 static void Blur(byte[] src,byte[] dst,bool horizontal){
  for(int y=0;y<Side;y++)for(int x=0;x<Side;x++)for(int c=0;c<3;c++){
   int sum=0;for(int k=-3;k<=3;k++){int xx=horizontal?Clamp(x+k):x,yy=horizontal?y:Clamp(y+k);sum+=src[(yy*Side+xx)*3+c];}
   dst[(y*Side+x)*3+c]=(byte)((sum+3)/7);
  }
 }
 public static Color Shade(Color original,Color hue,double mix){
  double l=.2126*original.R+.7152*original.G+.0722*original.B;
  return Color.FromArgb(original.A,(byte)Math.Round(l*(1-mix+mix*hue.R/255.0)),(byte)Math.Round(l*(1-mix+mix*hue.G/255.0)),(byte)Math.Round(l*(1-mix+mix*hue.B/255.0)));
 }
 public static LinearGradientBrush Tint(LinearGradientBrush original,Color hue,double mix){
  var copy=original.Clone();foreach(var stop in copy.GradientStops)stop.Color=Shade(stop.Color,hue,mix);copy.Freeze();return copy;
 }
}
