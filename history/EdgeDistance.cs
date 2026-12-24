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
 struct Marker {public double angle,range;}
 List<Marker> angles=new List<Marker>();
 bool bars;
 static double Brightness(double r){return .32+.68*Math.Min(1,Math.Max(0,(141-r)/118));}
 bool paused=false;
 int thick=12;
 protected override void WndProc(ref Message m){
 if(m.Msg==0x312){int k=m.WParam.ToInt32();if(k==1)Close();if(k==2)paused=!paused;if(k==4){bars=!bars;lastWidth=-1;}if(k==3)thick=thick==12?22:12;}
 base.WndProc(ref m);}
 Edge(){
 FormBorderStyle=FormBorderStyle.None;StartPosition=FormStartPosition.Manual;
 Bounds=Screen.PrimaryScreen.Bounds;TopMost=true;ShowInTaskbar=false;
 
 area=Crop(Width,Height);
 Shown+=delegate{
 for(int i=1;i<=4;i++)if(!RegisterHotKey(Handle,i,0x4003,(uint)(i==1?'Q':i==2?'P':i==3?'W':'B'))){MessageBox.Show("Shortcut unavailable. Close other shortcut apps and retry.");Close();return;}
 var clock=System.Diagnostics.Stopwatch.StartNew();long last=0,next=0;timer.Interval=15;timer.Tick+=delegate{
 long now=clock.ElapsedMilliseconds;
 if(paused){tracks.Clear();absent=5;Present();return;}
 if(now>=next){next=now+65;
 angles.Clear();
 if(!paused)try{
 using(var b=new Bitmap(area.Width,area.Height)){
 using(var g=Graphics.FromImage(b))g.CopyFromScreen(area.Location,Point.Empty,b.Size);
 Read(b,new Rectangle(Point.Empty,b.Size),false);}
 }catch(ExternalException){}
 UpdateTracks();}Glide(Math.Min(.05,(now-last)*.001));last=now;Present();};timer.Start();};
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
 camera=heading*deg;var q=new List<Point>();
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
 if(yellow<4)angles.Add(new Marker{angle=Math.Atan2(dy,dx),range=r});
 }
 }
 class Track {public double pos,display,strength,range,level; public int hits,miss; public bool active;}
 List<Track> tracks=new List<Track>();
 double camera=double.NaN,target,previous=double.NaN;
 int absent;
 static double Wrap(double a){return Math.Atan2(Math.Sin(a),Math.Cos(a));}
 void UpdateTracks(){
 if(double.IsNaN(camera)){absent++;previous=double.NaN;}
 else{
 if(absent>=4||double.IsNaN(previous)&&tracks.Count==0)target=camera;
 if(Math.Abs(Wrap(camera-target))<.62||(!double.IsNaN(previous)&&Math.Abs(Wrap(camera-previous))<.36))target+=Wrap(camera-target);
 previous=camera;absent=0;
 }
 camera=double.NaN;
 foreach(var t in tracks)t.miss++;
 while(angles.Count>0){
 Track found=null;double best=.29;int index=-1;
 foreach(var t in tracks)if(t.miss>0)
 for(int i=0;i<angles.Count;i++){double diff=Math.Abs(Wrap(angles[i].angle-t.pos));if(diff<best){found=t;best=diff;index=i;}}
 if(found==null)break;
 found.pos+=Wrap(angles[index].angle-found.pos)*.72;found.range=angles[index].range;found.miss=0;found.hits++;angles.RemoveAt(index);
 }
 tracks.RemoveAll(t=>!t.active&&t.miss>0);
 foreach(var a in angles)tracks.Add(new Track{pos=a.angle,hits=1,range=a.range,level=Brightness(a.range)});
 foreach(var t in tracks)if(!t.active&&t.hits>=4&&tracks.FindAll(k=>k.active&&k.miss<4).Count<4){
 t.active=true;t.display=t.pos-target;}
 }
 void Glide(double dt){
 foreach(var t in tracks)if(t.active){
 double diff=Wrap(t.pos-target-t.display);
 t.display+=Math.Sign(diff)*Math.Min(Math.Abs(diff)*(1-Math.Exp(-dt*12)),dt*5.5);
 t.level+=(Brightness(t.range)-t.level)*(1-Math.Exp(-dt*9));t.strength=Math.Max(0,Math.Min(1,t.strength+dt*(t.miss>=4||absent>=3?-6:8)));
 }
 tracks.RemoveAll(t=>t.active&&t.strength<=0&&t.miss>0);
 }
 Bitmap halo,canvas;
 int lastWidth;
 Bitmap Light(){
 int radius=bars?Height/10:Height/4,depth=bars?thick:Height*thick/120;
 if(halo!=null&&lastWidth==depth)return halo;
 if(halo!=null)halo.Dispose();
 lastWidth=depth;
 halo=new Bitmap(2*radius,depth);
 if(bars){using(var graphics=Graphics.FromImage(halo))graphics.Clear(Color.Cyan);return halo;}
 for(int y=0;y<depth;y++)for(int x=0;x<2*radius;x++){
 double u=(x-radius)/(double)radius,v=y/(double)depth;
 double a=Math.Pow(Math.Max(0,1-u*u),3)*(.72*Math.Exp(-5*v*v)+.28*Math.Exp(-110*v*v))*(1-v*v);
 halo.SetPixel(x,y,Color.FromArgb((int)(243*a),30+(int)(102*a*a),248,255));}
 return halo;
 }
 protected override void OnPaint(PaintEventArgs e){
 int w=Width,h=Height,p=2*(w+h);
 var g=e.Graphics;
 foreach(var t in tracks)if(t.active&&t.strength>0){
 double x=Math.Sin(t.display),y=-Math.Cos(t.display);
 double d=Math.Min(w/(2*Math.Abs(x)),h/(2*Math.Abs(y)));
 double cx=w*.5+x*d,cy=h*.5+y*d;
 double s=cy<.01?cx:cx>w-.01?w+cy:cy>h-.01?2*w+h-cx:p-cy;
 Bitmap light=Light();
 using(var attr=new System.Drawing.Imaging.ImageAttributes()){
 var matrix=new System.Drawing.Imaging.ColorMatrix();matrix.Matrix33=(float)(t.strength*t.level);
 attr.SetColorMatrix(matrix);
 int offset=0;
 for(int side=0;side<4;side++){
 int length=side%2==0?w:h;
 double center=s-offset;
 if(center>p*.5)center-=p;if(center< -p*.5)center+=p;
 if(center>=-light.Width/2&&center<=length+light.Width/2){
 var state=g.Save();
 g.TranslateTransform(side==1||side==2?w:0,side>=2?h:0);
 g.RotateTransform(side*90);
 g.DrawImage(light,new Rectangle((int)Math.Round(center)-light.Width/2,0,light.Width,light.Height),0,0,light.Width,light.Height,GraphicsUnit.Pixel,attr);
 g.Restore(state);}
 offset+=length;
 }}}}
 [DllImport("user32.dll")]static extern bool UpdateLayeredWindow(IntPtr win,IntPtr dst,ref Point pos,ref Size size,IntPtr src,ref Point origin,uint key,ref int blend,uint flags);
 [DllImport("gdi32.dll")]static extern IntPtr CreateCompatibleDC(IntPtr dc);
 [DllImport("gdi32.dll")]static extern IntPtr SelectObject(IntPtr dc,IntPtr obj);
 [DllImport("gdi32.dll")]static extern bool DeleteObject(IntPtr obj);
 [DllImport("gdi32.dll")]static extern bool DeleteDC(IntPtr dc);
 void Present(){
 if(canvas==null)canvas=new Bitmap(Width,Height,System.Drawing.Imaging.PixelFormat.Format32bppPArgb);
 using(var g=Graphics.FromImage(canvas)){g.Clear(Color.Transparent);OnPaint(new PaintEventArgs(g,ClientRectangle));}
 IntPtr dc=CreateCompatibleDC(IntPtr.Zero),bmp=canvas.GetHbitmap(Color.FromArgb(0)),old=SelectObject(dc,bmp);
 Point pos=Location,origin=Point.Empty;Size size=Size;int blend=0x01ff0000;
 UpdateLayeredWindow(Handle,IntPtr.Zero,ref pos,ref size,dc,ref origin,0,ref blend,2);
 SelectObject(dc,old);DeleteObject(bmp);DeleteDC(dc);
 }
 [STAThread]static void Main(string[] args){SetProcessDPIAware();var f=new Edge();if(args.Length==0)Application.Run(f);else foreach(string path in args)using(var b=new Bitmap(path)){f.angles.Clear();f.Read(b,Crop(b.Width,b.Height),true);}}
}



