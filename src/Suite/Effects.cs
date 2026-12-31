using System;
using System.IO;
using System.Diagnostics;
using System.Drawing;
using System.Windows.Forms;
class Effects:Form {
 protected override void OnHandleCreated(EventArgs e){base.OnHandleCreated(e);Suite.DarkTitle(this);}
 Ambience cfg=Ambience.Read();
 CheckBox widgets,led;
 Button left,right;
 ComboBox monitor,side;
 NumericUpDown width,length,position,intensity,response;
 Label status;
 public Effects(){
  Text="ARC   /   Ambiente";ClientSize=new Size(490,580);StartPosition=FormStartPosition.CenterParent;
  BackColor=Color.FromArgb(10,16,26);ForeColor=Color.White;Font=new Font("Segoe UI",10);
  FormBorderStyle=FormBorderStyle.FixedDialog;MaximizeBox=MinimizeBox=false;ShowInTaskbar=false;
  led=Toggle("LED al ritmo del audio",20,cfg.Enabled);
  monitor=Choice("Pantalla",68,cfg.Monitor,"Secundaria","Principal","Ambas");
  side=Choice("Bordes",104,cfg.Side,"Ambos lados","Izquierdo","Derecho","Marco completo");
  Caption("Color por lado",140);
  left=Swatch("Izquierdo",225,cfg.Left);right=Swatch("Derecho",350,cfg.Right);
  width=Value("Grosor   ·   px",182,cfg.Width,1,22);
  length=Value("Altura   ·   %",218,cfg.Length,10,100);
  position=Value("Posición vertical   ·   %",254,cfg.Position,0,100);
  side.SelectedIndexChanged+=(s,e)=>length.Enabled=position.Enabled=side.SelectedIndex!=3;
  length.Enabled=position.Enabled=side.SelectedIndex!=3;
  intensity=Value("Intensidad   ·   %",290,cfg.Intensity,1,200);
  response=Value("Velocidad de caída   ·   %",326,cfg.Response,0,100);
  widgets=Toggle("Widgets de escritorio",382,Ambience.Desktop());
  var edit=ActionButton("Tamaño y posición",286,380,178);
  edit.Enabled=widgets.Checked; widgets.CheckedChanged+=(s,e)=>edit.Enabled=widgets.Checked;
  edit.Click+=async(s,e)=>{
   if(!Apply())return;
   edit.Enabled=false;
   try{
    for(int i=0;i<8;i++){
     await System.Threading.Tasks.Task.Delay(350);
     using(var p=Ambience.Nor("shell desktop edit on")){
      if(p.WaitForExit(1000)&&p.ExitCode==0){Owner.WindowState=FormWindowState.Minimized;Close();return;}
     }
    }
    status.Text="El editor no respondió. Vuelve a intentarlo.";
   }catch(Exception ex){MessageBox.Show(ex.Message);}finally{if(!IsDisposed)edit.Enabled=true;}
  };
  var guide=Caption("Selecciona un widget; arrastra la esquina inferior derecha para cambiar su tamaño. Arrastra el centro para mover. Esc sale del editor.",419);guide.Width=438;guide.Height=52; status=Caption("Guarda los ajustes antes de salir.",476);status.Width=438;
  var save=ActionButton("Guardar",301,521,163);save.Click+=(s,e)=>{if(Apply())Close();};
  var apply=ActionButton("Aplicar",154,521,135);apply.Click+=(s,e)=>Apply();
  var cancel=ActionButton("Cerrar",26,521,112);cancel.DialogResult=DialogResult.Cancel;CancelButton=cancel;
 }
 bool Apply(){
  try{
   cfg.Enabled=led.Checked;cfg.Monitor=monitor.SelectedIndex;cfg.Side=side.SelectedIndex;
   cfg.Width=(int)width.Value;cfg.Length=(int)length.Value;cfg.Position=(int)position.Value;
   cfg.Intensity=(int)intensity.Value;cfg.Response=(int)response.Value;
   cfg.Left=ColorTranslator.ToHtml(left.BackColor);cfg.Right=ColorTranslator.ToHtml(right.BackColor);
   Ambience.Write(Ambience.Led,cfg);
   if(!widgets.Checked && Ambience.Desktop())Ambience.Nor("shell desktop edit off").WaitForExit(900);
   if(Ambience.Desktop(widgets.Checked))Ambience.StartWidgets();
   if(Process.GetProcessesByName("ArcIsland").Length==0)Process.Start(Ambience.Dir+"ArcIsland.exe");
   status.Text="Ajustes guardados";return true;
  }catch(Exception ex){MessageBox.Show(ex.Message,"ARC");return false;}
 }
 Label Caption(string title,int y){
  var l=new Label{Text=title,Bounds=new Rectangle(26,y+3,195,28),ForeColor=Color.LightSteelBlue};Controls.Add(l);return l;
 }
 CheckBox Toggle(string title,int y,bool initial){
  var c=new CheckBox{Checked=initial,Text=title,Bounds=new Rectangle(26,y,260,31),Font=new Font("Segoe UI",12,FontStyle.Bold)};Controls.Add(c);return c;
 }
 ComboBox Choice(string title,int y,int index,params string[] options){
  Caption(title,y);var c=new ComboBox{DropDownStyle=ComboBoxStyle.DropDownList,Bounds=new Rectangle(225,y,239,29),FlatStyle=FlatStyle.Flat,BackColor=Color.FromArgb(25,40,60),ForeColor=Color.White,AccessibleName=title};
  c.Items.AddRange(options);c.SelectedIndex=index;Controls.Add(c);return c;
 }
 NumericUpDown Value(string title,int y,int value,int min,int max){
  Caption(title,y);var c=new NumericUpDown{Bounds=new Rectangle(225,y,239,29),Minimum=min,Maximum=max,Value=value,BackColor=Color.FromArgb(25,40,60),ForeColor=Color.White,BorderStyle=BorderStyle.FixedSingle,AccessibleName=title};Controls.Add(c);return c;
 }
 Button ActionButton(string name,int x,int y,int width){
  var b=new Button{Text=name,Bounds=new Rectangle(x,y,width,35),FlatStyle=FlatStyle.Flat,ForeColor=Color.LightCyan,BackColor=Color.FromArgb(23,48,67),Cursor=Cursors.Hand};b.FlatAppearance.BorderColor=Color.SteelBlue;Controls.Add(b);return b;
 }
 Button Swatch(string title,int x,string hex){
  var b=ActionButton(title,x,139,114);b.BackColor=ColorTranslator.FromHtml(hex);b.ForeColor=b.BackColor.GetBrightness()<.48?Color.White:Color.Black;
  b.Click+=(s,e)=>{using(var d=new ColorDialog{FullOpen=true,Color=b.BackColor})if(d.ShowDialog()==DialogResult.OK){b.BackColor=d.Color;b.ForeColor=d.Color.GetBrightness()<.48?Color.White:Color.Black;}};return b;
 }
}
