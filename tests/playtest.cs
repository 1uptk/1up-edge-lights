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

 Bitmap map=new Bitmap(320,320);
 Rectangle area;
 struct Marker {public bool possession;public double angle,range;}
 List<Marker> angles=new List<Marker>();
 bool bars;
 static double Brightness(double r){return .48+.52*Math.Min(1,Math.Max(0,(150-r)/137));}
Color color=Color.FromArgb(156,255,49);
 public Color tint {get{return color;}set{color=value;}}
 int gain=100,factor=100;
 public int power {get{return gain;}set{gain=value;}}
 public int scale {get{return factor;}set{factor=value;}}
 public bool paused;
 public bool Bars {get{return bars;}set{bars=value;}}
 public void Changed(){lastWidth=-1;}
 public IntPtr manual;
 [DllImport("user32.dll")] public static extern IntPtr GetForegroundWindow();
 [DllImport("user32.dll")] static extern bool GetClientRect(IntPtr h,out Rectangle rect);
 [DllImport("user32.dll")] static extern bool ClientToScreen(IntPtr h,ref Point p);
 [DllImport("user32.dll",CharSet=CharSet.Unicode)] static extern int GetWindowText(IntPtr h,System.Text.StringBuilder title,int count);
 [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr h,out uint pid);
 [DllImport("user32.dll")] static extern bool IsWindow(IntPtr h);
 [DllImport("user32.dll")] static extern bool SetWindowPos(IntPtr hwnd,IntPtr after,int x,int y,int w,int h,uint flags);

 protected override bool ShowWithoutActivation{get{return true;}}
 public Edge(){
 FormBorderStyle=FormBorderStyle.None;StartPosition=FormStartPosition.Manual;
 ShowInTaskbar=false;TopMost=true;
 }
 static readonly int ownPid=System.Diagnostics.Process.GetCurrentProcess().Id;
 public bool Eligible(IntPtr h,bool bind){
 if(h==IntPtr.Zero)return false;
 uint pid;GetWindowThreadProcessId(h,out pid);
 if(pid==ownPid)return false;
 if(bind)manual=h;
 if(manual!=IntPtr.Zero&&!IsWindow(manual))manual=IntPtr.Zero;
 if(manual!=IntPtr.Zero)return h==manual;
 var title=new System.Text.StringBuilder(256);GetWindowText(h,title,256);
 string name=title.ToString().Trim().ToUpperInvariant();
 return name=="REMATCH"||name.StartsWith("REMATCH (")||name.StartsWith("REMATCH  ")||name.StartsWith("REMATCH 64")||name.StartsWith("REMATCH-WIN64")||name.StartsWith("REMATCH - DIRECTX");
 }
 public double right=.24305556,bottom=.24305556,radius=.195833333;
 public long debugUntil,testUntil;

 public bool pitch;
 public bool reverse=true;
 Color possColor=Color.FromArgb(255,180,25);
 public Color carrierColor{get{return possColor;}set{possColor=value;Changed();}}
 List<Point> dots=new List<Point>();
 string headingState="";
 Color selected=Color.Empty,candidate=Color.Empty;
 int votes,missing,coneRun;
 bool mapDirections,headingReady;
 int lostCone;
 void Direction(bool relative,double angle){
 if(!headingReady||relative!=mapDirections){
 target=angle;pending=0;previous=angle;
 foreach(var lamp in lamps)lamp.strength=0;
 foreach(var t in tracks){t.zone=-1;t.display=t.pos-angle;}
 }
 headingReady=true;mapDirections=relative;camera=angle;
 }
 public static void Check(){
 int tests=0;
 foreach(bool fixedMode in new[]{true,false})foreach(bool bar in new[]{true,false})foreach(bool reversed in new[]{true,false})foreach(bool mapMode in new[]{true,false}){
 var f=new Edge();f.Size=new Size(720,720);f.bars=bar;f.reverse=reversed;f.fixedLights=fixedMode;f.carrierColor=Color.Orange;f.tint=Color.Cyan;
 for(int i=0;i<8;i++){
 f.Relearn();f.Direction(mapMode,-Math.PI/2);
 f.angles.Add(new Marker{angle=i*sector-Math.PI/2,range=60,possession=true});f.UpdateTracks();
 for(int k=0;k<15;k++)f.Glide(.04);
 using(var b=new Bitmap(720,720))using(var g=Graphics.FromImage(b)){
 f.OnPaint(new PaintEventArgs(g,f.ClientRectangle));
 int index=(i+(reversed&&!mapMode?4:0))%8;
 int x=new int[]{360,719,719,719,360,0,0,0}[index],y=new int[]{0,0,360,719,719,719,360,0}[index];
 Color p=b.GetPixel(x,y);if(p.A<50||p.R<180||p.B>90)throw new Exception("render failed "+p+" "+i);
 f.angles.Clear();f.angles.Add(new Marker{angle=i*sector-Math.PI/2,range=60});f.camera=-Math.PI/2;f.UpdateTracks();f.Glide(.05);
 g.Clear(Color.Transparent);f.OnPaint(new PaintEventArgs(g,f.ClientRectangle));p=b.GetPixel(x,y);
 if(p.B<180||p.R>90)throw new Exception("release failed");tests++;}
 }}
 Console.WriteLine("Direction and release checks "+tests);
 var edge=new Edge();edge.Size=new Size(1146,720);edge.calibrated=true;
 var buf=new byte[320*320*4];var pin=GCHandle.Alloc(buf,GCHandleType.Pinned);
 using(var b=new Bitmap(320,320,1280,System.Drawing.Imaging.PixelFormat.Format32bppRgb,pin.AddrOfPinnedObject()))
 using(var stream=System.IO.File.OpenRead("work/maps.raw")){
 int n=0,seenBall=0;
 while(n<180&&stream.Read(buf,0,buf.Length)==buf.Length){
 edge.angles.Clear();edge.seen=false;edge.Read(b,new Rectangle(0,0,320,320),false);edge.UpdateTracks();edge.Glide(.05);
 if(edge.seen&&edge.carrier){seenBall++;if(edge.tracks.FindAll(t=>t.possession).Count!=1||Array.FindAll(edge.lamps,l=>l.possession).Length!=1)throw new Exception("carrier count "+n);}
 n++;}
 Console.WriteLine("carrier samples "+seenBall);}
 pin.Free();}
 public void Relearn(){
 headingReady=false;lostCone=0;selected=candidate=Color.Empty;votes=missing=coneRun=0;tracks.Clear();angles.Clear();
 foreach(var lamp in lamps)lamp.strength=0;
 }
 static bool Similar(Color a,Color b,int tol){
 int r=a.R-b.R,g=a.G-b.G,bl=a.B-b.B;
 int hi=Math.Max(r,Math.Max(g,bl)),lo=Math.Min(r,Math.Min(g,bl));
 return hi<=tol&&lo>=-tol&&hi-lo<=tol;
 }
 bool IsTeam(Color c){return !selected.IsEmpty&&Similar(selected,c,52);}
 Color LearnCenter(){
 // Favor a compact, uniformly colored patch inside the player arrow.
 int best=0;Color result=Color.Empty;
 for(int y=-4;y<=4;y+=2)for(int x=-4;x<=4;x+=2){
 Color seed=Color.FromArgb(pixels[(160+y)*320+160+x]);
 int n=0,inner=0,outside=0,r=0,g=0,b=0;
 for(int j=-13;j<=13;j++)for(int i=-13;i<=13;i++){
 int d=i*i+j*j;if(d>169)continue;
 Color c=Color.FromArgb(pixels[(160+j)*320+160+i]);
 if(!Similar(seed,c,30))continue;
 if(d>100){outside++;continue;}
 if(d<=18)inner++;
 n++;r+=c.R;g+=c.G;b+=c.B;
 }
 if(n<24||n>205||inner<9||outside>38)continue;
 int score=inner*4+Math.Min(n,95)-outside*3-x*x-y*y;
 if(score>best){best=score;result=Color.FromArgb(r/n,g/n,b/n);}
 }
 return result;
 }
 void Observe(Color sample){
 if(sample.IsEmpty){
 votes=0;if(++missing>=30&&!selected.IsEmpty)Relearn();return;}
 missing=0;
 if(!selected.IsEmpty&&Similar(selected,sample,44)){votes=0;return;}
 if(candidate.IsEmpty||!Similar(candidate,sample,36)){candidate=sample;votes=1;}
 else votes++;
 if(votes<(selected.IsEmpty?3:14))return;
 Relearn();selected=sample;
 }

 public string reason="Waiting for map";
 public string fault="";
 const int Side=540;
 struct Circle{public int x,y,r,score;}
 Circle prior;
 bool calibrated,forced,seen;
 long scanAt;
 int losses,unclear; long lastFrame;
 Size gameSize;
 static readonly int[] offsets=BuildOffsets();
 static int[] BuildOffsets(){
 var result=new int[265*96];
 for(int r=0;r<265;r++)for(int i=0;i<96;i++){
 double a=i*Math.PI/48;
 result[r*96+i]=(int)Math.Round(Math.Cos(a)*r)+Side*(int)Math.Round(Math.Sin(a)*r);}
 return result;
 }
 int[] scanPixels=new int[Side*Side];
 int RimScore(int x,int y,int r,int gap,int stride){
 int boundary=r+Math.Max(gap,10);
 if(x<boundary||y<boundary||x+boundary>=Side||y+boundary>=Side)return -1;
 int center=y*Side+x,score=0;
 for(int i=0;i<96;i+=stride){
 int d=scanPixels[center+offsets[(r+gap)*96+i]]-scanPixels[center+offsets[(r-gap)*96+i]];
 int sustained=scanPixels[center+offsets[(r+10)*96+i]]-scanPixels[center+offsets[(r-10)*96+i]];
 score+=Math.Max(-20,Math.Min(24,d))+Math.Max(-16,Math.Min(16,sustained))/2;}
 return score*stride*3/4;
 }
 Circle Locate(Bitmap source){
 using(var small=new Bitmap(Side,Side,System.Drawing.Imaging.PixelFormat.Format32bppRgb)){
 using(var g=Graphics.FromImage(small))g.DrawImage(source,new Rectangle(0,0,Side,Side),0,0,source.Width,source.Height,GraphicsUnit.Pixel);
 var data=small.LockBits(new Rectangle(0,0,Side,Side),System.Drawing.Imaging.ImageLockMode.ReadOnly,small.PixelFormat);
 try{Marshal.Copy(data.Scan0,scanPixels,0,scanPixels.Length);}finally{small.UnlockBits(data);}
 }
 var colors=(int[])scanPixels.Clone();for(int i=0;i<scanPixels.Length;i++){
 int v=scanPixels[i];scanPixels[i]=((v&255)+((v>>8)&255)*2+((v>>16)&255))/4;}
 Circle best=new Circle();
 for(int step=6;step>=1;step=step==6?2:step-1){
 Circle prev=best;best=new Circle();
 int gap=step==6?7:step==2?4:2;
 int spread=step==2?10:4;
 int low=step==6?48:prev.r-spread,high=step==6?246:prev.r+spread;
 for(int r=Math.Max(40,low);r<=Math.Min(252,high);r+=step){
 int start=step==6?Math.Max(175,r+gap):prev.x-spread;
 int end=step==6?Side-r-gap-1:prev.x+spread;
 int top=step==6?Math.Max(175,r+gap):prev.y-spread;
 int bottomEdge=step==6?Side-r-gap-1:prev.y+spread;
 for(int y=top;y<=bottomEdge;y+=step)for(int x=start;x<=end;x+=step){
 int score=RimScore(x,y,r,gap,step==6?3:1);
 if(score>best.score)best=new Circle{x=x,y=y,r=r,score=score};
 }}
 if(best.score<700)return new Circle();
 }
 // Refine the center on the compact colored arrow, allowing for a soft rim.
 int reach=Math.Max(2,(int)Math.Round(best.r*.069));
 int stride=Math.Max(3,(int)Math.Round(best.r*.091));
 int peak=0,px=best.x,py=best.y;
 for(int dy=-reach;dy<=reach;dy++)for(int dx=-reach;dx<=reach;dx++){
 int h=(best.y+dy)*Side+best.x+dx;
 Color seed=Color.FromArgb(colors[h]);
 int distinct=0,same=0;
 for(int i=0;i<96;i+=6){
 Color outer=Color.FromArgb(colors[h+offsets[stride*96+i]]);
 if(!Similar(seed,outer,50))distinct++;
 if(Similar(seed,Color.FromArgb(colors[h+offsets[Math.Max(1,stride/4)*96+i]]),32))same++;}
 int weight=distinct*4+same*3-(dx*dx+dy*dy)*14/(reach*reach);
 if(distinct>=12&&same>=11&&weight>peak){peak=weight;px=best.x+dx;py=best.y+dy;}
 }
 if(best.score<1200){best.x=px;best.y=py;}
 return best;
 }
 bool Confirm(Circle c){
 bool ok=c.score>=850&&prior.score>=850&&Math.Abs(c.x-prior.x)<=4&&Math.Abs(c.y-prior.y)<=4&&Math.Abs(c.r-prior.r)<=4;
 prior=c;if(!ok)return false;
 bool nearby=calibrated&&Math.Abs(right*720-(Side-c.x))<=5&&Math.Abs(bottom*720-(Side-c.y))<=5&&Math.Abs(radius*720-c.r)<=5;
 if(nearby&&losses<12)return true;
 right=(Side-c.x)/720.0;bottom=(Side-c.y)/720.0;radius=c.r/720.0;
 calibrated=true;losses=unclear=0;prior=new Circle();if(!nearby){Relearn();absent=9;pending=0;}return true;
 }
 void SearchAgain(){prior=new Circle();calibrated=false;scanAt=0;losses=unclear=0;Relearn();}
 bool FindMap(Rectangle rect,long now){
 if(forced||calibrated&&(losses<6&&unclear<12))return true;
 if(now<scanAt)return calibrated;
 int side=(int)Math.Round(rect.Height*.75);
 using(var shot=new Bitmap(side,side,System.Drawing.Imaging.PixelFormat.Format32bppRgb)){
 using(var g=Graphics.FromImage(shot))g.CopyFromScreen(new Point(rect.Right-side,rect.Bottom-side),Point.Empty,shot.Size);
 Circle c=Locate(shot);scanAt=now+(c.score>=850?155:540);
 return Confirm(c)||calibrated;}
 }

 public Rectangle MapRegion(int w,int h){
 int side=Math.Max(32,(int)Math.Round(h*radius*320/141));
 return new Rectangle((int)Math.Round(w-h*right-side*.5),(int)Math.Round(h-h*bottom-side*.5),side,side);}
 public void ResetMap(){forced=false;SearchAgain();right=bottom=175.0/720;radius=141.0/720;manual=IntPtr.Zero;StopView("");}
 public bool Calibrate(){
 IntPtr win=GetForegroundWindow();Rectangle r;Point pt=Point.Empty;
 if(!Eligible(win,true)||!GetClientRect(win,out r)||!ClientToScreen(win,ref pt)||r.Height<360||r.Width<r.Height)return false;
 StopView("");r.Location=pt;
 using(var frame=new Bitmap(r.Width,r.Height,System.Drawing.Imaging.PixelFormat.Format32bppRgb)){
 using(var g=Graphics.FromImage(frame))g.CopyFromScreen(pt,Point.Empty,r.Size);
 using(var pick=new Picker(frame,r)){
 if(pick.ShowDialog()!=DialogResult.OK)return false;
 Point point=pick.center;right=(r.Width-point.X)/(double)r.Height;
 bottom=(r.Height-point.Y)/(double)r.Height;
 radius=pick.radius/r.Height;forced=true;gameSize=r.Size;
 return true;}}
 }
 bool inspecting,testing;
 void Guide(Graphics g){
 if(testing){
 using(var brush=new SolidBrush(Color.Cyan)){
 g.FillRectangle(brush,Width/2-94,0,188,18);g.FillRectangle(brush,Width/2-94,Height-18,188,18);
 g.FillRectangle(brush,0,Height/2-94,18,188);g.FillRectangle(brush,Width-18,Height/2-94,18,188);}
 }
 if(headingReady&&mapDirections&&tracks.Count>0){
 using(var font=new Font("Segoe UI",15,FontStyle.Bold,GraphicsUnit.Pixel)){
 int x=Width/2-80;
 g.FillRectangle(Brushes.Black,x,32,160,29);
 g.DrawString("MAP DIRECTIONS",font,Brushes.Cyan,x+11,36);}}
 if(!inspecting)return;
 g.FillRectangle(Brushes.Black,24,54,284,370);
 g.DrawImage(map,38,65,240,240);
 g.DrawEllipse(Pens.Cyan,52,79,212,212);
 g.DrawEllipse(Pens.Cyan,150,177,16,16);
 using(var font=new Font("Segoe UI",14,FontStyle.Bold,GraphicsUnit.Pixel)){
 foreach(var dot in dots)using(var pen=new Pen(Color.Lime,2))g.DrawEllipse(pen,38+dot.X*.75f-9,65+dot.Y*.75f-9,18,18);
 if(carrier)using(var pen=new Pen(Color.Gold,3))g.DrawEllipse(pen,38+ball.X*.75f-12,65+ball.Y*.75f-12,24,24);
 using(var swatch=new SolidBrush(selected))g.FillRectangle(swatch,284,66,18,36);
 g.DrawString(reason,font,Brushes.White,34,311);
 g.DrawString(headingState,font,Brushes.Yellow,34,335);
 g.DrawString("Ctrl + Alt + K   Rescan triangle",font,Brushes.Cyan,34,359);
 g.DrawString("Ctrl + Alt + M   Align map",font,Brushes.Cyan,34,383);}
 }

 long last,next;
 bool drawn;
 public string StopView(string status){
 if(Visible)Hide();Relearn();pending=0;absent=9;previous=double.NaN;next=0;drawn=false;return status;
 }
 public string TickFrame(long now){
 if(paused)return StopView("Paused");
 var win=GetForegroundWindow();
 testing=now<testUntil;inspecting=now<debugUntil;
 if(!testing&&!Eligible(win,false))return StopView(manual==IntPtr.Zero?"Waiting for REMATCH to be in focus":"Waiting for selected window");
 Rectangle rect;Point pt=Point.Empty;
 if(!GetClientRect(win,out rect)||!ClientToScreen(win,ref pt)||rect.Height<360||rect.Width<rect.Height)return StopView("Waiting for game window");
 rect.Location=pt;
 if(rect!=Bounds){
 StopView("");Bounds=rect;
 if(canvas!=null){canvas.Dispose();canvas=null;}Changed();
 }
 if(!testing){
 if(gameSize!=rect.Size){gameSize=rect.Size;forced=false;SearchAgain();}
 try{if(!FindMap(rect,now))return StopView("Searching for circular minimap");}
 catch(ExternalException){return StopView("Capture unavailable");}}
 area=MapRegion(rect.Width,rect.Height);area.Offset(pt);
 if(!testing&&now>=next){
 if(lastFrame>0&&now-lastFrame>650){tracks.Clear();foreach(var lamp in lamps)lamp.strength=0;absent=9;coneRun=0;}
 next=now+66;angles.Clear();
 try{
 using(var b=new Bitmap(area.Width,area.Height,System.Drawing.Imaging.PixelFormat.Format32bppRgb)){
 using(var g=Graphics.FromImage(b)){var crop=Rectangle.Intersect(rect,area);if(crop.IsEmpty||crop.Width<=0||crop.Height<=0)return StopView("Recalibrate the map");g.CopyFromScreen(crop.Location,new Point(crop.X-area.X,crop.Y-area.Y),crop.Size);}
 seen=false;Read(b,new Rectangle(Point.Empty,b.Size),false);
 if(seen)losses=0;else losses++;
 if(!seen||dots.Count==0)unclear++;else unclear=0;
 if(losses==6||unclear==12){prior=new Circle();scanAt=0;}
 if(losses>6)reason="Looking for minimap";
 lastFrame=now;}
 }catch(ExternalException){
 if(now-lastFrame>600)return StopView("Capture unavailable");
 angles.Clear();dots.Clear();carrier=false;ball=Point.Empty;camera=double.NaN;seen=false;reason="Retrying capture";losses++;}
 UpdateTracks();}
 Glide(Math.Min(.05,(now-last)*.001));last=now;
 bool active=testing||inspecting||tracks.Exists(t=>t.active)||(fixedLights&&Array.Exists(lamps,l=>l.strength>0));
 if(active||drawn){
 if(!Visible){Show();SetWindowPos(Handle,new IntPtr(-1),0,0,0,0,19);}
 Present();}
 drawn=active;
 return testing?"Test lights":reason;
 }
 public void Preview(Graphics g,int width){
 for(int i=0;i<2;i++){
 using(var light=MakeLight(520,i==1?carrierColor:tint)){
 using(var a=new System.Drawing.Imaging.ImageAttributes()){
 var m=new System.Drawing.Imaging.ColorMatrix();m.Matrix33=power/100f;
 a.SetColorMatrix(m);
 g.DrawImage(light,new Rectangle(width*(1+i*2)/4-light.Width/2,0,light.Width,light.Height),0,0,light.Width,light.Height,GraphicsUnit.Pixel,a);
 }}}
 }
 Bitmap MakeLight(int height,Color tint){
 int radius=Math.Max(8,(bars?height/10:height/5)*scale/100);
 int depth=Math.Max(4,(bars?height/55:height/10)*scale/100);
 var img=new Bitmap(2*radius,depth);
 if(bars){using(var g=Graphics.FromImage(img))g.Clear(tint);return img;}
 for(int y=0;y<depth;y++)for(int x=0;x<2*radius;x++){
 double u=(x-radius)/(double)radius,v=y/(double)depth;
 double a=Math.Pow(Math.Max(0,1-u*u),3)*(.72*Math.Exp(-5*v*v)+.28*Math.Exp(-110*v*v))*(1-v*v);
 img.SetPixel(x,y,Color.FromArgb((int)(248*a),tint));}
 return img;
 }

 static Rectangle Crop(int w,int h){int s=(int)Math.Round(h*320.0/720);return new Rectangle(w-(int)Math.Round(h*335.0/720),h-(int)Math.Round(h*335.0/720),s,s);}
 int[,] lum=new int[320,320];
 int Sample(double a,int r){return lum[160+(int)Math.Round(r*Math.Cos(a)),160+(int)Math.Round(r*Math.Sin(a))];}
 // Look for the yellow rim independently of connected team-color blobs.
 static readonly Point[] ring=MakeRing();
 static Point[] MakeRing(){
 var points=new Point[32];
 for(int i=0;i<32;i++)points[i]=new Point((int)Math.Round(9.5*Math.Cos(i*Math.PI/16)),(int)Math.Round(9.5*Math.Sin(i*Math.PI/16)));
 return points;}
 readonly byte[] votesAt=new byte[320*320];
 bool carrier;
 Point ball;
 static bool Gold(Color c){return c.R>165&&c.G>132&&c.B<145&&Math.Min(c.R,c.G)-c.B>60;}
 void CheckBall(){
 carrier=false;ball=Point.Empty;
 Array.Clear(votesAt,0,votesAt.Length);
 int peak=0,bx=0,by=0;
 for(int k=0;k<pixels.Length;k++){
 Color c=Color.FromArgb(pixels[k]);if(!Gold(c))continue;
 int x=k%320,y=k/320;
 foreach(var p in ring){
 int a=x-p.X,b=y-p.Y;
 if(a<3||b<3||a>=317||b>=317)continue;
 int count=++votesAt[b*320+a];
 if(count>peak){peak=count;bx=a;by=b;}
 }}
 if(peak<10)return;
 int dx=bx-160,dy=by-160;double dist=Math.Sqrt(dx*dx+dy*dy);
 if(dist<18||dist>160)return;
 int teamPixels=0,inner=0,whiteBall=0,yellowFill=0;
 for(int y=-6;y<=6;y++)for(int x=-6;x<=6;x++){
 int d=x*x+y*y;
 if(d>36||bx+x<0||bx+x>319||by+y<0||by+y>319)continue;
 Color c=Color.FromArgb(pixels[(by+y)*320+bx+x]);
 if(Gold(c))yellowFill++;
 if(c.R>229&&c.G>229&&c.B>229){whiteBall++;continue;}
 if(Similar(selected,c,37)){teamPixels++;if(d<=16)inner++;}
 }
 if(yellowFill>70){
 int border=0;
 foreach(var p in ring){
 int ix=bx+(int)Math.Round(.76*p.X),iy=by+(int)Math.Round(.76*p.Y);
 if(ix>=0&&iy>=0&&ix<320&&iy<320&&!Gold(Color.FromArgb(pixels[iy*320+ix])))border++;}
 if(border<9)return;
 }
 ball=new Point(bx,by);
 bool nearby=tracks.Exists(t=>t.hits>=2&&t.miss<=6&&Math.Abs(t.range-dist)<19&&Math.Abs(Wrap(t.pos-Math.Atan2(dy,dx)))*dist<20);
 bool carries=teamPixels>=29&&inner>=12&&whiteBall<40||nearby&&teamPixels>=14&&inner>=5&&whiteBall<65;
 for(int i=dots.Count-1;i>=0;i--){
 int x=dots[i].X-bx,y=dots[i].Y-by;
 if(x*x+y*y<100){dots.RemoveAt(i);angles.RemoveAt(i);}}
 if(!carries)return;
 // In a five-a-side match, prioritize confirmed dots and the ball carrier.
 while(dots.Count>=4){
 int discard=0;double worst=-1;
 for(int i=0;i<angles.Count;i++){
 double cost=10000;
 foreach(var t in tracks){
 double da=Wrap(t.pos-angles[i].angle);
 cost=Math.Min(cost,Math.Abs(t.range-angles[i].range)+Math.Abs(da)*angles[i].range+t.miss*2);}
 if(cost>worst){discard=i;worst=cost;}}
 dots.RemoveAt(discard);angles.RemoveAt(discard);}
 carrier=true;
 dots.Add(ball);angles.Add(new Marker{angle=Math.Atan2(dy,dx),range=dist,possession=true});
 }

 void Read(Bitmap b,Rectangle rect,bool debug){
 using(var g=Graphics.FromImage(map))g.DrawImage(b,new Rectangle(0,0,320,320),rect,GraphicsUnit.Pixel);
 bool[,] white=new bool[320,320];
 int center=0;
 var data=map.LockBits(new Rectangle(0,0,320,320),System.Drawing.Imaging.ImageLockMode.ReadOnly,System.Drawing.Imaging.PixelFormat.Format32bppArgb);
 try{Marshal.Copy(data.Scan0,pixels,0,pixels.Length);}finally{map.UnlockBits(data);}
 Color sample=LearnCenter();
 Observe(sample);
 bool centered=!selected.IsEmpty&&!sample.IsEmpty&&Similar(selected,sample,52);
 dots.Clear();carrier=false;ball=Point.Empty;camera=double.NaN;
 if(selected.IsEmpty){reason="Reading triangle color";headingState="Keep the map centered";return;}
  for(int y=0;y<320;y++)for(int x=0;x<320;x++){
 Color c=Color.FromArgb(pixels[y*320+x]);lum[x,y]=(c.R+c.G+c.B*2)/4;
 if(IsTeam(c))white[x,y]=true;
 if(Math.Abs(x-160)<14&&Math.Abs(y-160)<14&&(white[x,y]||(c.B>145&&c.G>150&&c.R>150&&Math.Abs(c.R-c.B)<44)))center++;}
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
 dots.Clear();carrier=false;ball=Point.Empty;camera=double.NaN;
 bool cone=best>=975||(best>=760&&absent<3&&tracks.Exists(t=>t.active)&&Math.Abs(Wrap(heading*deg-target))<.25);
 coneRun=cone?Math.Min(8,coneRun+1):0;
 // Mask only the central arrow core so a neighboring dot can be found separately.
 for(int yy=-8;yy<=8;yy++)for(int xx=-8;xx<=8;xx++)if(xx*xx+yy*yy<=64)white[160+xx,160+yy]=false;
 var q=new List<Point>();
 for(int y=1;y<319;y++)for(int x=1;x<319;x++)if(white[x,y]){
 q.Clear();q.Add(new Point(x,y)); white[x,y]=false;
 int sx=0,sy=0,l=x,t=y,h=y,u=x;
 for(int n=0;n<q.Count;n++){
 Point p=q[n];sx+=p.X;sy+=p.Y;l=Math.Min(l,p.X);u=Math.Max(u,p.X);t=Math.Min(t,p.Y);h=Math.Max(h,p.Y);
 for(int j=Math.Max(0,p.Y-1);j<=Math.Min(319,p.Y+1);j++)for(int k=Math.Max(0,p.X-1);k<=Math.Min(319,p.X+1);k++)
 if(white[k,j]){white[k,j]=false;q.Add(new Point(k,j));}}
 if(q.Count<16||q.Count>236||u-l>21||h-t>21||u-l<3||h-t<3||q.Count<.32*(u-l+1)*(h-t+1))continue;
 double dx=(double)sx/q.Count-160,dy=(double)sy/q.Count-160,r=Math.Sqrt(dx*dx+dy*dy);
 if(r<10||r>161)continue;
 if(q.Count<29||u-l<4||h-t<4){
 if(r>19&&r<143)continue;
 if(r>=143&&r<=154&&q.Count<23)continue;
 }
 int yellow=0;
 for(int i=0;i<24;i++){Color c=map.GetPixel(Math.Max(0,Math.Min(319,(int)(160+dx+10*Math.Cos(i*Math.PI/12)))),Math.Max(0,Math.Min(319,(int)(160+dy+10*Math.Sin(i*Math.PI/12)))));if(c.R>180&&c.G>150&&c.B<120)yellow++;}
 if(debug)Console.WriteLine("{0:F0},{1:F0} area {2} yellow {3}",dx,dy,q.Count,yellow);
 if(yellow<4){angles.Add(new Marker{angle=Math.Atan2(dy,dx),range=r});dots.Add(new Point(sx/q.Count,sy/q.Count));}
 }
 
 CheckBall();
 int rim=0,strong=0;
 for(int i=0;i<360;i+=3){
 int d=Sample(i*deg,146)-Sample(i*deg,136);
 if(d>10)strong++;rim+=Math.Max(-30,Math.Min(30,d));}
 bool mapSeen=(center>=15&&center<=370||dots.Count>=2&&rim>1500)&&rim>794&&strong>=58;
 if(centered&&center>=22&&center<=290&&dots.Count>=1&&dots.Count<=5&&strong>=25)mapSeen=true;
 if(!mapSeen&&centered&&center>=20&&center<285&&strong>=18&&cone&&tracks.Exists(t=>t.active))mapSeen=true;
 if(centered&&(calibrated||forced)&&strong>=18&&rim>230&&center>=18&&center<300&&dots.Count>0&&dots.Count<=5)mapSeen=true;
 if(votes>2&&!centered)mapSeen=false;
 if((calibrated||forced)&&rim>1050&&strong>=70&&dots.Count>0&&dots.Count<=6&&tracks.Count>0)mapSeen=true;
 if(!mapSeen){
 coneRun=0;headingState="Check map position";angles.Clear();
 reason="Map unclear   /   "+dots.Count+" possible dots";return;}
 seen=true;
 if(cone)lostCone=0;else lostCone++;
 if(pitch){Direction(true,-Math.PI/2);headingState="Map mode   /   top = map up";}
 else if(cone&&(!headingReady||!mapDirections||coneRun>=4)){
 Direction(false,heading*deg);headingState="Camera direction found";}
 else if(headingReady&&!mapDirections&&lostCone<=5){
 Direction(false,target);headingState="Holding camera direction";}
 else{Direction(true,-Math.PI/2);headingState="Map directions   /   camera unclear";}
 }  class Track {public bool possession;public int zone=-1,slot,group=1; public double pos,display,strength,range,level; public int hits,miss; public bool active;}
 List<Track> tracks=new List<Track>();
 double camera=double.NaN,target,previous=double.NaN;
 int absent;
 static double Wrap(double a){return Math.Atan2(Math.Sin(a),Math.Cos(a));}
 int[] pixels=new int[320*320];
 bool locked=true; public bool fixedLights{get{return locked;}set{locked=value;}}
 int pending;
 Track[] lamps=Array.ConvertAll(new int[32],i=>new Track{active=true,level=1});
 const double sector=Math.PI/4;
 void UpdateTracks(){
 if(absent>=7&&double.IsNaN(camera)){tracks.Clear();foreach(var lamp in lamps)lamp.strength=0;coneRun=0;}
 if(double.IsNaN(camera)){absent++;previous=double.NaN;pending=0;}
 else{
 double delta=Wrap(camera-target);
 if(absent>=8||double.IsNaN(previous)&&tracks.Count==0){target=camera;pending=0;}
 else if(Math.Abs(delta)<.65){
 if(Math.Abs(delta)>.041)target+=delta*(Math.Abs(delta)>.19?.92:.6);
 pending=0;
 }else{
 pending=(!double.IsNaN(previous)&&Math.Abs(Wrap(camera-previous))<.48)?pending+1:1;
 if(pending>=4){target=camera;pending=0;}
 }
 previous=camera;absent=0;
 } camera=double.NaN;
 foreach(var t in tracks){t.miss++;t.possession=false;}
 while(angles.Count>0){
 Track found=null;double best=1;int index=-1;
 foreach(var t in tracks)if(t.miss>0)
 for(int i=0;i<angles.Count;i++){double turn=Wrap(angles[i].angle-t.pos),radial=t.range-angles[i].range;
 double distance=Math.Sqrt(radial*radial+2*t.range*angles[i].range*(1-Math.Cos(turn)));
 double gate=19+Math.Min(7,t.miss)*3+Math.Min(t.range,angles[i].range)*.105;
 double diff=distance/gate+.018*Math.Min(t.miss,9);if(diff<best){found=t;best=diff;index=i;}}
 if(found==null)break;
 found.pos+=Wrap(angles[index].angle-found.pos)*(found.range<24?1:.72);found.range=angles[index].range;found.possession=angles[index].possession;found.miss=0;found.hits++;angles.RemoveAt(index);
 }
 // Retain established tracks across short gaps. A stale track never blocks a new detection.
 tracks.RemoveAll(t=>t.miss>0&&t.hits==1||t.miss>=Hold(t)+4);
 foreach(var a in angles)tracks.Add(new Track{possession=a.possession,pos=a.angle,hits=1,range=a.range,
 level=Brightness(a.range),active=true,display=a.angle-target,strength=.52});
 int live=tracks.FindAll(t=>t.miss==0).Count;
 while(tracks.Count>Math.Max(live,4)){
 Track oldest=null;
 foreach(var t in tracks)if(t.miss>0&&(oldest==null||t.miss>oldest.miss))oldest=t;
 if(oldest==null)break;tracks.Remove(oldest);}
 if(seen){
 int held=tracks.Count-live;
 reason=dots.Count+" found   "+live+" tracked"+(held>0?"   "+held+" held":"");}
 }
 int Hold(Track t){
 if(t.hits<3)return 5;
 if(t.range<32||t.range>=132)return 18;
 foreach(var other in tracks)if(other!=t&&other.miss==0&&Math.Abs(other.range-t.range)<22&&Math.Abs(Wrap(other.pos-t.pos))<.25)return 18;
 return 11;}
 void Glide(double dt){
 foreach(var t in tracks)if(t.active){
 double diff=Wrap(t.pos-target-t.display);
 if(Math.Abs(diff)>.048)t.display+=Math.Sign(diff)*Math.Min(Math.Abs(diff)*(1-Math.Exp(-dt*10)),dt*3.4);
 t.level+=(Brightness(t.range)-t.level)*(1-Math.Exp(-dt*9));double goal=t.miss>=Hold(t)||absent>=8?0:t.miss>=5?.72:1;
 t.strength+=Math.Sign(goal-t.strength)*Math.Min(Math.Abs(goal-t.strength),dt*7);
 }
 tracks.RemoveAll(t=>t.active&&t.strength<=0&&t.miss>0);
 foreach(var t in tracks)if(t.active){
 double angle=Wrap(t.pos-target);
 if(t.zone<0||Math.Abs(Wrap(angle-t.zone*sector))>sector*.65)
 t.zone=((int)Math.Round(angle/sector)+8)%8;
 }
 for(int i=0;i<8;i++){
 var group=tracks.FindAll(t=>t.active&&t.zone==i&&t.strength>0);
 group.Sort((a,b)=>a.range.CompareTo(b.range));
 int count=Math.Min(4,group.Count);
 for(int j=0;j<4;j++){
 var lamp=lamps[i*4+j];lamp.display=i*sector;
 double level=0;lamp.possession=j<count&&group[j].possession;
 if(j<count){lamp.slot=j;lamp.group=count;level=group[j].level*group[j].strength;}
 else if(count>0){lamp.strength=0;continue;}
 lamp.strength+=(level-lamp.strength)*(1-Math.Exp(-dt*14));
 if(lamp.strength<.012&&level==0)lamp.strength=0;
 }}
 } Bitmap halo,carrierHalo,canvas;
 int lastWidth;
 Bitmap Light(bool possession){
 if(halo==null||lastWidth!=Height){
 if(halo!=null)halo.Dispose();if(carrierHalo!=null)carrierHalo.Dispose();
 halo=MakeLight(Height,tint);carrierHalo=MakeLight(Height,carrierColor);lastWidth=Height;}
 return possession?carrierHalo:halo;}
  protected override void OnPaint(PaintEventArgs e){
 int w=Width,h=Height,p=2*(w+h);
 var g=e.Graphics;
 foreach(var t in (fixedLights?(IEnumerable<Track>)lamps:tracks))if(t.active&&t.strength>0){
 double x=Math.Sin(t.display),y=-Math.Cos(t.display);
 double d=Math.Min(w/(2*Math.Abs(x)),h/(2*Math.Abs(y)));
 double cx=w*.5+x*d,cy=h*.5+y*d;
 double s=cy<.01?cx:cx>w-.01?w+cy:cy>h-.01?2*w+h-cx:p-cy;
 if(fixedLights){int i=(int)Math.Round(t.display/sector);s=new double[]{w*.5,w,w+h*.5,w+h,w*1.5+h,2*w+h,2*w+h*1.5,0}[i];}
 if(reverse&&!mapDirections)s=(s+p*.5)%p;
 Bitmap light=Light(t.possession);
 int span=light.Width;
 if(fixedLights&&t.group>1){
 int spacing=Math.Min((int)(h*.43/t.group),(int)(light.Width*(bars?1.1:.66)));
 s+=(t.slot-(t.group-1)*.5)*spacing;
 span=Math.Max(6,(int)(spacing*(bars?.86:1.46)));
 }
 using(var attr=new System.Drawing.Imaging.ImageAttributes()){
 var matrix=new System.Drawing.Imaging.ColorMatrix();matrix.Matrix33=(float)(t.strength*t.level*power/100.0);
 attr.SetColorMatrix(matrix);
 int offset=0;
 for(int side=0;side<4;side++){
 int length=side%2==0?w:h;
 double center=s-offset;
 if(center>p*.5)center-=p;if(center< -p*.5)center+=p;
 if(center>=-span/2&&center<=length+span/2){
 var state=g.Save();
 g.TranslateTransform(side==1||side==2?w:0,side>=2?h:0);
 g.RotateTransform(side*90);
 g.DrawImage(light,new Rectangle((int)Math.Round(center)-span/2,0,span,light.Height),0,0,light.Width,light.Height,GraphicsUnit.Pixel,attr);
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
 using(var g=Graphics.FromImage(canvas)){g.Clear(Color.Transparent);OnPaint(new PaintEventArgs(g,ClientRectangle));Guide(g);}
 IntPtr dc=CreateCompatibleDC(IntPtr.Zero),bmp=canvas.GetHbitmap(Color.FromArgb(0)),old=SelectObject(dc,bmp);
 Point pos=Location,origin=Point.Empty;Size size=Size;int blend=0x01ff0000;
 if(!UpdateLayeredWindow(Handle,IntPtr.Zero,ref pos,ref size,dc,ref origin,0,ref blend,2))fault="Windows could not draw the overlay";
 SelectObject(dc,old);DeleteObject(bmp);DeleteDC(dc);
 }
}

class Picker:Form{
 public Point center;
 public double radius;
 Point cursor;
 bool first=true;
 public Picker(Bitmap frame,Rectangle area){
 FormBorderStyle=FormBorderStyle.None;StartPosition=FormStartPosition.Manual;Bounds=area;
 TopMost=true;DoubleBuffered=true;Cursor=Cursors.Cross;KeyPreview=true;
 BackgroundImage=frame;BackgroundImageLayout=ImageLayout.None;
 KeyDown+=delegate(object sender,KeyEventArgs e){if(e.KeyCode==Keys.Escape)DialogResult=DialogResult.Cancel;};
 MouseMove+=delegate(object o,MouseEventArgs e){cursor=e.Location;Invalidate();};
 MouseDown+=delegate(object o,MouseEventArgs e){
 if(e.Button==MouseButtons.Right){first=true;Invalidate();return;}
 if(first){center=e.Location;first=false;Invalidate();return;}
 radius=Distance(e.Location);
 if(radius<Height*.04||radius>Height*.44)return;
 DialogResult=DialogResult.OK;};
 }
 double Distance(Point p){return Math.Sqrt(Math.Pow(center.X-p.X,2)+Math.Pow(center.Y-p.Y,2));}
 protected override void OnPaint(PaintEventArgs e){
 base.OnPaint(e);var g=e.Graphics;
 g.FillRectangle(Brushes.Black,12,12,Math.Min(Width-24,730),78);
 using(var font=new Font("Segoe UI",18,FontStyle.Bold,GraphicsUnit.Pixel)){
 g.DrawString(first?"1   Click the center of the circular minimap":"2   Click the rim of the circle, away from any arrows",font,Brushes.Cyan,24,20);
 g.DrawString("Right click to start over. Esc to cancel.",font,Brushes.White,24,51);}
 if(!first){int r=(int)Distance(cursor);using(var pen=new Pen(Color.Cyan,3))g.DrawEllipse(pen,center.X-r,center.Y-r,2*r,2*r);}
 }}

class Settings:Form{
 Edge edge=new Edge();
 Color bg=Color.FromArgb(10,13,11),ink=Color.FromArgb(247,250,245),muted=Color.FromArgb(183,196,184),accent=Color.FromArgb(156,255,49);
 Panel stage=new Panel(),preview=new Panel();
 Button glow,bar,custom,pause,ballButton;
 CheckBox rotate;
 Label status,bright,size,note;
 TrackBar light,span;
 Timer tick=new Timer(),save=new Timer();
 string path=System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"EdgeLights","settings.txt");
 CheckBox mapMode;bool ready,selecting;
 void Sample(){edge.Relearn();edge.paused=false;edge.debugUntil=clock.ElapsedMilliseconds+20000;RefreshView();}
 System.Diagnostics.Stopwatch clock=System.Diagnostics.Stopwatch.StartNew();
 void Test(){edge.paused=false;edge.testUntil=clock.ElapsedMilliseconds+8000;RefreshView();}
 void Align(){
 if(selecting)return;selecting=true;
 try{if(edge.Calibrate()){edge.paused=false;edge.debugUntil=clock.ElapsedMilliseconds+12000;RefreshView();SavePrefs();}}
 catch(Exception){note.Text="Could not capture. Try borderless mode.";}
 finally{selecting=false;}}
 
 T Add<T>(T c,int x,int y,int w,int h) where T:Control{c.SetBounds(x,y,w,h);stage.Controls.Add(c);return c;}
 Label TextAt(string s,int x,int y,int w,int h,int px,Color color){
 return Add(new Label{Text=s,ForeColor=color,TextAlign=ContentAlignment.MiddleLeft,Font=new Font("Segoe UI",px,px>=19?FontStyle.Bold:FontStyle.Regular,GraphicsUnit.Pixel)},x,y,w,h);}
 Button Btn(string s,int x,int y,int w,int h,EventHandler fn){
 var b=Add(new Button{Text=s,FlatStyle=FlatStyle.Flat,BackColor=Color.FromArgb(38,46,40),ForeColor=ink,Cursor=Cursors.Hand,UseVisualStyleBackColor=false},x,y,w,h);
 b.FlatAppearance.BorderSize=0;b.Click+=fn;return b;}
 TrackBar Slider(int y,int min,int max,int value){
 var t=Add(new TrackBar{Minimum=min,Maximum=max,Value=value,TickStyle=TickStyle.None,LargeChange=10,SmallChange=5,AutoSize=false,AccessibleName=y<500?"Brightness":"Size"},24,y,478,36);
 t.ValueChanged+=delegate{RefreshView();};return t;}
 void LoadPrefs(){
 try{var v=System.IO.File.ReadAllLines(path);int c=int.Parse(v[0]),p=int.Parse(v[1]),s=int.Parse(v[2]);bool b=bool.Parse(v[3]);if(v.Length>=10){edge.pitch=bool.Parse(v[9]);}if(v.Length>=12){edge.carrierColor=Color.FromArgb(255,Color.FromArgb(int.Parse(v[10])));edge.reverse=bool.Parse(v[11]);}if(v.Length>4)edge.fixedLights=bool.Parse(v[4]);
 if(p<5||p>100||s<50||s>180)return;
 edge.tint=Color.FromArgb(255,Color.FromArgb(c));edge.power=p;edge.scale=s;edge.Bars=b;if(v.Length>=8){var ci=System.Globalization.CultureInfo.InvariantCulture;double x=double.Parse(v[5],ci),y=double.Parse(v[6],ci),r=double.Parse(v[7],ci);if(x>0&&x<8&&y>0&&y<1&&r>=.04&&r<=.44){edge.right=x;edge.bottom=y;edge.radius=r;}}}catch(Exception){}}
 void SavePrefs(){
 save.Stop();
 try{System.IO.Directory.CreateDirectory(System.IO.Path.GetDirectoryName(path));
 System.IO.File.WriteAllLines(path,new[]{edge.tint.ToArgb().ToString(),edge.power.ToString(),edge.scale.ToString(),edge.Bars.ToString(),edge.fixedLights.ToString(),((double)edge.right).ToString("R",System.Globalization.CultureInfo.InvariantCulture),((double)edge.bottom).ToString("R",System.Globalization.CultureInfo.InvariantCulture),((double)edge.radius).ToString("R",System.Globalization.CultureInfo.InvariantCulture),"0",((bool)edge.pitch).ToString(),edge.carrierColor.ToArgb().ToString(),((bool)edge.reverse).ToString()});}
 catch(Exception){note.Text="Could not save settings. Changes apply this session.";}}
 void RefreshView(){
 edge.power=light.Value;edge.scale=span.Value;edge.Changed();
 bright.Text=edge.power+"%";size.Text=edge.scale+"%";
 glow.BackColor=bar.BackColor=Color.FromArgb(38,46,40);glow.ForeColor=bar.ForeColor=ink;
 var chosen=edge.Bars?bar:glow;chosen.BackColor=accent;chosen.ForeColor=bg;
 custom.Text="Pick";custom.AccessibleName="Custom teammate color";
 custom.BackColor=edge.tint;custom.ForeColor=edge.tint.R*.299+edge.tint.G*.587+edge.tint.B*.114>140?Color.Black:Color.White;
 Color c= edge.carrierColor;
 ballButton.Text="Pick   #"+(c.ToArgb()&0xffffff).ToString("X6");
 ballButton.BackColor=c;ballButton.ForeColor=c.R*.299+c.G*.587+c.B*.114>140?Color.Black:Color.White;
 pause.Text=edge.paused?"Resume":"Pause";
 preview.Invalidate();if(ready){save.Stop();save.Start();}}
 void Toggle(){edge.Bars=!edge.Bars;RefreshView();}
 void Pause(){edge.paused=!edge.paused;RefreshView();}
 protected override void WndProc(ref Message m){
 if(m.Msg==0x312){switch(m.WParam.ToInt32()){
 case 1:Close();return;case 2:Pause();break;case 3:span.Value=span.Value>100?100:150;break;case 4:Toggle();break;
 case 5:if(edge.Eligible(Edge.GetForegroundWindow(),true)){edge.paused=false;edge.debugUntil=clock.ElapsedMilliseconds+12000;RefreshView();}break;
 case 6:Align();break;case 7:Test();break;case 8:Sample();break;case 10:rotate.Checked=!rotate.Checked;SavePrefs();break;case 9:mapMode.Checked=!mapMode.Checked;edge.debugUntil=clock.ElapsedMilliseconds+20000;break;}}
 base.WndProc(ref m);}
 public Settings(bool test){
 Text="1up Edge Lights";Icon=Icon.ExtractAssociatedIcon(Application.ExecutablePath);BackColor=bg;Font=new Font("Segoe UI",17,FontStyle.Regular,GraphicsUnit.Pixel);
 AutoScaleMode=AutoScaleMode.None;StartPosition=FormStartPosition.CenterScreen;MaximizeBox=false;FormBorderStyle=FormBorderStyle.FixedSingle;
 AutoScroll=true;int h=Math.Min(794,Screen.PrimaryScreen.WorkingArea.Height-65);
 ClientSize=new Size(h<794?550:528,h);Controls.Add(stage);stage.Size=new Size(528,794);
 if(!test)LoadPrefs();
 var badge=TextAt("1up",28,14,74,44,28,bg);badge.BackColor=accent;badge.TextAlign=ContentAlignment.MiddleCenter;
 TextAt("Edge Lights",112,10,190,34,25,ink);
 TextAt("Made by 1up TK",114,44,178,23,16,ink);
 var contact=TextAt("Discord: TK.comp",295,44,205,23,16,accent);contact.TextAlign=ContentAlignment.MiddleRight;
 Btn("Test lights",369,9,131,33,delegate{Test();});
 status=TextAt("Waiting for REMATCH to be in focus",28,68,470,23,15,muted);
 preview=Add(new Panel{BackColor=Color.FromArgb(25,33,28)},28,96,472,101);
 preview.Paint+=delegate(object o,PaintEventArgs e){edge.Preview(e.Graphics,preview.Width);
 using(var brush=new SolidBrush(ink)){e.Graphics.DrawString("Teammate",Font,brush,76,66);e.Graphics.DrawString("Ball carrier",Font,brush,309,66);}};
 TextAt("Light style",28,207,300,30,19,ink);
 glow=Btn("Soft glow",28,244,230,44,delegate{edge.Bars=false;RefreshView();});
 bar=Btn("Full bar",270,244,230,44,delegate{edge.Bars=true;RefreshView();});
 TextAt("Teammate color",28,299,220,30,19,ink);
 TextAt("Ball carrier color",270,299,220,30,19,ink);
 ballButton=Btn("",270,336,230,42,delegate{using(var d=new ColorDialog{FullOpen=true,Color=edge.carrierColor})if(d.ShowDialog(this)==DialogResult.OK){edge.carrierColor=d.Color;RefreshView();}});
 ballButton.AccessibleName="Ball carrier color";
 Color[] colors={Color.FromArgb(0,240,255),accent,Color.Gold,Color.FromArgb(255,113,184),Color.White};
 for(int i=0;i<5;i++){Color c=colors[i];var b=Btn("",28+i*35,338,29,38,delegate{edge.tint=c;RefreshView();});b.BackColor=c;b.AccessibleName=new[]{"Cyan","Green","Yellow","Pink","White"}[i];}
 custom=Btn("Custom",205,336,53,42,delegate{using(var d=new ColorDialog{FullOpen=true,Color=edge.tint})if(d.ShowDialog(this)==DialogResult.OK){edge.tint=d.Color;RefreshView();}});
 TextAt("Brightness",28,391,300,30,19,ink);bright=TextAt("",427,391,73,30,18,accent);bright.TextAlign=ContentAlignment.MiddleRight;
 light=Slider(427,5,100,edge.power);
 TextAt("Size",28,466,300,30,19,ink);size=TextAt("",427,466,73,30,18,accent);size.TextAlign=ContentAlignment.MiddleRight;
 span=Slider(502,50,180,edge.scale);
 TextAt("Share the whole display to include lights. Ctrl + Alt + T tests.",28,539,480,27,15,muted);
 note=TextAt("Ctrl + Alt + R   Preview      Ctrl + Alt + M   Manual alignment",28,565,480,27,15,muted);
 rotate=Add(new CheckBox{Text="Rotate camera lights 180 degrees   (Ctrl + Alt + D)",Checked=edge.reverse,ForeColor=ink},28,591,480,34);
 rotate.CheckedChanged+=delegate{edge.reverse=rotate.Checked;RefreshView();};
 var fixedBox=Add(new CheckBox{Text="Fixed positions   (8 directions, no sliding)",Checked=edge.fixedLights,ForeColor=ink},28,626,472,40);
 fixedBox.CheckedChanged+=delegate{edge.fixedLights=fixedBox.Checked;RefreshView();};
 mapMode=Add(new CheckBox{Text="Map directions (top = map up, ignores camera)",Checked=edge.pitch,ForeColor=ink},28,669,472,40);
 mapMode.CheckedChanged+=delegate{edge.pitch=mapMode.Checked;edge.StopView("");RefreshView();};
 pause=Btn("Pause",28,724,112,46,delegate{Pause();});
 Btn("Rescan map",150,724,142,46,delegate{edge.ResetMap();SavePrefs();});
 var start=Btn("Minimize to play",302,724,198,46,delegate{WindowState=FormWindowState.Minimized;});start.BackColor=accent;start.ForeColor=bg;
 RefreshView();if(test)return;
 ready=true;save.Interval=350;save.Tick+=delegate{SavePrefs();};
 Shown+=delegate{
 string missing="";string keys="QPWBRMTKFD";for(int i=0;i<10;i++)if(!RegisterHotKey(Handle,i+1,0x4003,keys[i]))missing+=" "+keys[i];
 if(missing!="")note.Text="Unavailable Ctrl + Alt shortcuts  "+missing;
 tick.Interval=16;
 tick.Tick+=delegate{if(selecting)return;try{string s=edge.TickFrame(clock.ElapsedMilliseconds);if(edge.fault!="")s=edge.fault;if(status.Text!=s){status.Text=s;Text="1up Edge Lights  -  "+s;}tick.Interval=s.StartsWith("Searching")?80:s.StartsWith("Waiting")||s=="Paused"?200:16;}
 catch(Exception){status.Text=edge.StopView("Capture interrupted. Check the game window.");}};tick.Start();};
 FormClosed+=delegate{tick.Stop();SavePrefs();edge.Dispose();};}
 [DllImport("user32.dll")]static extern bool RegisterHotKey(IntPtr h,int id,uint mod,uint key);
 [DllImport("user32.dll")]static extern bool SetProcessDPIAware();
 [STAThread]static void Main(){SetProcessDPIAware();Application.EnableVisualStyles();
 var f=new Settings(true);f.Controls.Remove(f.stage);f.stage.BackColor=f.bg;f.stage.Font=f.Font;f.stage.CreateControl();
 using(var b=new Bitmap(528,794)){f.stage.DrawToBitmap(b,new Rectangle(0,0,528,794));b.Save("outputs/1up-menu.png");}
 f.path=System.IO.Path.GetFullPath("work/playprefs.txt");f.edge.carrierColor=Color.Lime;f.rotate.Checked=false;f.SavePrefs();
 var t=new Settings(true);t.path=f.path;t.LoadPrefs();Console.WriteLine(t.edge.carrierColor+" "+t.edge.reverse);Edge.Check();}}
