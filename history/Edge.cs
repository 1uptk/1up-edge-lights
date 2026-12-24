using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using System.Collections.Generic;
using System.Runtime.InteropServices;
class Edge:Form {
 [DllImport("user32.dll")] static extern bool SetProcessDPIAware();
 [DllImport("user32.dll")] static extern bool RegisterHotKey(IntPtr h,int id,uint mod,uint key);
 protected override CreateParams CreateParams {get{var p=base.CreateParams;p.ExStyle|=0x80020|0x8000000;return p;}}
 Timer timer=new Timer();
 Bitmap map=new Bitmap(320,320);
 Rectangle area;
 List<double> angles=new List<double>();
 bool paused=false;
 int thick=12;
 protected override void WndProc(ref Message m){
 if(m.Msg==0x312){int k=m.WParam.ToInt32();if(k==1)Close();if(k==2)paused=!paused;if(k==3)thick=thick==12?22:12;}
 base.WndProc(ref m);}
 Edge(){
 FormBorderStyle=FormBorderStyle.None;StartPosition=FormStartPosition.Manual;
 Bounds=Screen.PrimaryScreen.Bounds;TopMost=true;ShowInTaskbar=false;
 BackColor=TransparencyKey=Color.Magenta;DoubleBuffered=true;Opacity=.88;
 area=Crop(Width,Height);
 Shown+=delegate{
 for(int i=1;i<=3;i++)if(!RegisterHotKey(Handle,i,0x4003,(uint)(i==1?'Q':i==2?'P':'W'))){MessageBox.Show("Shortcut unavailable. Close other shortcut apps and retry.");Close();return;}
 timer.Interval=65;timer.Tick+=delegate{
 angles.Clear();
 if(!paused)try{
 using(var b=new Bitmap(area.Width,area.Height)){
 using(var g=Graphics.FromImage(b))g.CopyFromScreen(area.Location,Point.Empty,b.Size);
 Read(b,new Rectangle(Point.Empty,b.Size),false);}
 }catch(ExternalException){}
 Invalidate();};timer.Start();};
 }
 static Rectangle Crop(int w,int h){int s=(int)Math.Round(h*320.0/720);return new Rectangle(w-(int)Math.Round(h*335.0/720),h-(int)Math.Round(h*335.0/720),s,s);}
 int[,] lum=new int[320,320];
 int Sample(double a,int r){return lum[160+(int)Math.Round(r*Math.Cos(a)),160+(int)Math.Round(r*Math.Sin(a))];}
 void Read(Bitmap b,Rectangle rect,bool debug){
 using(var g=Graphics.FromImage(map))g.DrawImage(b,new Rectangle(0,0,320,320),rect,GraphicsUnit.Pixel);
 bool[,] white=new bool[320,320];
 int center=0;
 for(int y=0;y<320;y++)for(int x=0;x<320;x++){
 Color c=map.GetPixel(x,y);lum[x,y]=(c.R+c.G+c.B*2)/4;
 if(c.B>148 && c.G>155 && c.R>155 && Math.Max(c.R,Math.Max(c.G,c.B))-Math.Min(c.R,Math.Min(c.G,c.B))<40){
 white[x,y]=true;if(Math.Abs(x-160)<12&&Math.Abs(y-160)<12)center++;}
 }
 double deg=Math.PI/180;
 int[] edge=new int[360];
 for(int i=0;i<360;i++)for(int r=24;r<132;r+=2){
 int d=Sample((i+3)*deg,r)-Sample((i-3)*deg,r);
 edge[i]+=Math.Max(-14,Math.Min(14,d));}
 int best=0;double heading=0;
 for(int i=0;i<360;i++)for(int w=70;w<=90;w++){
 int a=edge[i],z=-edge[(i+w)%360],score=a+z+Math.Min(a,z)-Math.Abs(w-80)*8;
 if(a>185&&z>185&&score>best){best=score;heading=i+w*.5;}}
 if(debug)Console.WriteLine("center {0} cone {1} score {2}",center,heading,best);
 if(center<35||center>260||best<1050)return;
 var q=new List<Point>();
 for(int y=1;y<319;y++)for(int x=1;x<319;x++)if(white[x,y]){
 q.Clear();q.Add(new Point(x,y)); white[x,y]=false;
 int sx=0,sy=0,l=x,t=y,h=y,u=x;
 for(int n=0;n<q.Count;n++){
 Point p=q[n];sx+=p.X;sy+=p.Y;l=Math.Min(l,p.X);u=Math.Max(u,p.X);t=Math.Min(t,p.Y);h=Math.Max(h,p.Y);
 for(int j=Math.Max(0,p.Y-1);j<=Math.Min(319,p.Y+1);j++)for(int k=Math.Max(0,p.X-1);k<=Math.Min(319,p.X+1);k++)
 if(white[k,j]){white[k,j]=false;q.Add(new Point(k,j));}}
 if(q.Count<45||q.Count>185||u-l>19||h-t>19||u-l<4||h-t<4)continue;
 double dx=(double)sx/q.Count-160,dy=(double)sy/q.Count-160,r=Math.Sqrt(dx*dx+dy*dy);
 if(r<17||r>157)continue;
 int yellow=0;
 for(int i=0;i<24;i++){Color c=map.GetPixel(Math.Max(0,Math.Min(319,(int)(160+dx+10*Math.Cos(i*Math.PI/12)))),Math.Max(0,Math.Min(319,(int)(160+dy+10*Math.Sin(i*Math.PI/12)))));if(c.R>180&&c.G>150&&c.B<120)yellow++;}
 if(debug)Console.WriteLine("{0:F0},{1:F0} area {2} yellow {3}",dx,dy,q.Count,yellow);
 if(yellow<4)angles.Add(Math.Atan2(dy,dx)-heading*deg);
 }
 }
 protected override void OnPaint(PaintEventArgs e){
 foreach(double a in angles){
 double x=Math.Sin(a),y=-Math.Cos(a),d=Math.Min(Width/(2*Math.Abs(x)),Height/(2*Math.Abs(y)));
 int cx=(int)(Width*.5+x*d),cy=(int)(Height*.5+y*d);
 for(int i=3;i>=0;i--){
 int size=thick+i*2,len=Height/10+i*6;
 using(var brush=new SolidBrush(new Color[]{Color.Cyan,Color.DarkTurquoise,Color.Teal,Color.FromArgb(8,60,72)}[i])){
 if(cx<=1||cx>=Width-1)e.Graphics.FillRectangle(brush,cx<2?0:Width-size,cy-len,size,2*len);
 if(cy<=1||cy>=Height-1)e.Graphics.FillRectangle(brush,cx-len,cy<2?0:Height-size,2*len,size);}
 }}}
 [STAThread]static void Main(string[] args){SetProcessDPIAware();var f=new Edge();if(args.Length==0)Application.Run(f);else foreach(string path in args)using(var b=new Bitmap(path)){f.angles.Clear();f.Read(b,Crop(b.Width,b.Height),true);}}
}
