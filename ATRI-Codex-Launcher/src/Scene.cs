using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Runtime.InteropServices;
using System.Diagnostics;
using System.Threading.Tasks;
static class Scene {
const int W=1600,H=900,N=W*H,F=30;
static byte[] bg=new byte[N*4], pixels;
static float[] edge=new float[N], delay=new float[N], light=new float[N], sun=new float[N], sea=new float[N], mask=new float[N], lum=new float[N];
static float[] eye=new float[N],surf=new float[N],strand=new float[N];
static readonly float[] xa=new float[W],xb=new float[W],xc=new float[W],xd=new float[W];
static float S(float v){return v<0?0:v>1?1:v*v*(3-2*v);}
static float G(double v){return (float)Math.Exp(-v*v);}
static float Sin(double v){return (float)Math.Sin(v);}
static byte C(float x){return x>255?(byte)255:x<0?(byte)0:(byte)x;}
internal static void Prepare(){
for(int i=0;i<W;i++){
    xa[i]=Sin(i*.047);xb[i]=(float)Math.Cos(i*.047);
    xc[i]=Sin(i*.092);xd[i]=(float)Math.Cos(i*.092);
}
using(var file=typeof(Scene).Assembly.GetManifestResourceStream("source.png"))
using(Bitmap original=new Bitmap(file))
using(Bitmap b=new Bitmap(W,H)){
using(Graphics g=Graphics.FromImage(b)){g.InterpolationMode=InterpolationMode.HighQualityBicubic;g.PixelOffsetMode=PixelOffsetMode.Half;
using(var attrs=new ImageAttributes()){
    attrs.SetWrapMode(WrapMode.TileFlipXY);
    g.DrawImage(original,new Rectangle(0,0,W,H),0,0,original.Width,original.Height,GraphicsUnit.Pixel,attrs);
}}
var data=b.LockBits(new Rectangle(0,0,W,H),ImageLockMode.ReadOnly,PixelFormat.Format32bppArgb);
Marshal.Copy(data.Scan0,bg,0,bg.Length);b.UnlockBits(data);}
for(int i=0;i<N;i++)lum[i]=(bg[4*i]*.15f+bg[4*i+1]*.7f+bg[4*i+2]*.15f);
Parallel.For(0,H,y=>{
for(int x=0;x<W;x++){
int i=y*W+x;
float u=x/(float)W,v=y/(float)H,a=u-.596f,b=v-.442f;
float d=(float)Math.Sqrt(a*a*2.4+b*b);
delay[i]=d*1.26f+.03f*Sin(12*u+8*v)+.012f*Sin(50*u+v*18);
float cheek=G((u-.525)*6.3)*G((v-.53)*4.9);
eye[i]=G((u-.462)*48)*G((v-.521)*31)+G((u-.599)*45)*G((v-.449)*30);
light[i]=S((u-.18f)*4)*(1-S((lum[i]-215)/41))*(.47f+lum[i]/260)*(1-.86f*cheek);
surf[i]=S((v-.665f)*30)*(1-S((u-.23f)*20)+S((u-.806f)*19))*S((lum[i]-25)/55);
strand[i]=S((u-.22f)*9)*S((bg[4*i]-bg[4*i+2]+7)/53f)*S((lum[i]-42)/94f);
sun[i]=G((u-.884)*7)*G((v-.655)*12)*.8f+G((u-.89)*3)*G((v-.66)*86)*.48f;
sea[i]=surf[i];
mask[i]=.63f+.37f*S((u-.08f)*2.3f);
if(x>1&&y>1&&x<W-2&&y<H-2){
float local=lum[i]-(lum[i-1]+lum[i+1]+lum[i+W]+lum[i-W])*.25f;
float fine=Math.Max(-9,Math.Min(9,.32f*local));
for(int c=4*i;c<4*i+3;c++)bg[c]=C(bg[c]+fine+.5f);
float dx=lum[i+1]-lum[i-1],dy=lum[i+W]-lum[i-W];
edge[i]=S(((float)Math.Sqrt(dx*dx+dy*dy)-4)/43)*(.66f+.34f*S((.93f-v)*7));}
}});
}
static void Frame(float t, bool live=false){
float fade=S(t/.38f)*(live ? 1f : 1-S((t-7.77f)/.71f)), color=S((t-1.25f)/1.92f), peak=G((t-1.9)*2.9)+.34f*G((t-5.7)*1.8);
float phase=live ? t%7.5f : t;
float drift=live?S((t-6.4f)/1.2f):0;
float glance=G((phase-2.45)*3.2)+G((phase-5.61)*3.8)+.42f*G((phase-6.73)*5);
float breath=.924f+.026f*Sin(t*1.65);
float warmth=peak*130+color*(36+14*Sin(3*t));
bool revealed=t>4f;
float[] rays=new float[W+H+2],waves=new float[H],scan=new float[W+H+2];
for(int j=0;j<rays.Length;j++){
float k=j/1600f-.92f;
rays[j]=(G((k+.028*Sin(t*1.3))*22)*.85f+G((k+.082+.042*Sin(t*.8))*67)*.55f+G((k-.033+.019*Sin(t*1.7))*117)*.56f+G((k+.018*Sin(t))*6)*.41f)*(26+13*Sin(2*t)+20*peak);
scan[j]=G((k-1.14+phase*.40)*15)*71+G((k-2.48+phase*.44)*15)*59;
if(drift>0)rays[j]+=drift*(17*G((k+.22+.27*Sin(t*1.72))*17)+10*G((k-.12+.19*Sin(t*1.3))*32));}
for(int j=0;j<H;j++) waves[j]=Sin(.37*j+3*t+Sin(j*.11+2*t)*2)+.6f*Sin(.88*j-4*t);
Parallel.For(0,H,y=>{
int j=(int)(.82*y);
float w=waves[y];
float ca=.31f*(float)Math.Cos(y*.41+t*3.1),sa=.31f*Sin(y*.41+t*3.1);
float cb=.19f*(float)Math.Cos(-y*.09-4*t),sb=.19f*Sin(-y*.09-4*t);
for(int x=0,i=W*y;x<W;x++,i++){
int p=i*4;
float reveal=1, ink=0, wavefront=0;
if(!revealed){
    float dt=t-delay[i];
    reveal=S((dt-1.28f)*1.6f);
    ink=edge[i]*S((t-.04f-delay[i]*.98f)*2.45f)*(1-reveal);
    float r=(dt-1.5f)*3.8f;
    wavefront=(1-S(t-3))/(1+r*r*2);
}
float gain=mask[i]*(.036f+reveal*breath);
float shine=(rays[x+j]+scan[x+j])*light[i]*reveal;
float sparkle=0;
if(sea[i]>.008f){
float f=.53f+.29f*w+xa[x]*ca+xb[x]*sa+xc[x]*cb+xd[x]*sb;
sparkle=sea[i]*reveal*(S((f-.58f)*2.1f)*98-28+scan[x+j]);}
float warm=sun[i]*warmth;
float glint=eye[i]*reveal*(glance*68+6);
float shimmer=strand[i]*reveal*(scan[x+j]*.59f+rays[x+j]*.17f);
float blue=shine+shimmer+ink*175+wavefront*(26+edge[i]*74);
pixels[p]=C(fade*(bg[p]*gain+blue*1.25f+sparkle+glint*.86f+warm*.42f+7));
pixels[p+1]=C(fade*(bg[p+1]*gain+blue*.85f+sparkle*.94f+glint*.70f+warm*.72f+2));
pixels[p+2]=C(fade*(bg[p+2]*gain+blue*.44f+sparkle*.68f+glint+warm));
pixels[p+3]=255;
}});
}
static Color White(float a){return Color.FromArgb(C(a*255),228,248,255);}
static void Label(Graphics g,string s,Font font,float x,float y,float a){
using(Brush b=new SolidBrush(White(a)))g.DrawString(s,font,b,x,y,StringFormat.GenericTypographic);}
static void Draw(Graphics g,float t,bool live=false,bool withText=true){
g.SmoothingMode=SmoothingMode.AntiAlias;
g.TextRenderingHint=TextRenderingHint.AntiAliasGridFit;
Random r=new Random(2019);
float fade=S(t/.6f)*(live?1:1-S((t-7.70f)/.75f));
for(int i=0;i<115;i++){
float x=(float)r.NextDouble()*W+19*t,y=(float)r.NextDouble()*H-9*t,sz=(float)r.NextDouble()*2+.4f;
if(live){
    x=(x+30)%(W+60)-30;
    y=((y+30)%(H+60)+H+60)%(H+60)-30;
}
float alpha=fade*(.4f+.4f*Sin(i*11+t*(.9+sz*.4)))*S((x-390)/360+.36f);
x+=Sin(y+2*t)*4;
if(x>600&&x<1070&&y>265&&y<640)continue;
using(Brush br=new SolidBrush(White(alpha)))g.FillEllipse(br,x,y,sz,sz);
using(Brush br=new SolidBrush(White(alpha*.1f)))g.FillEllipse(br,x-sz,y-sz,sz*3,sz*3);}
for(int i=0;i<65;i++){
float z=(float)r.NextDouble(),x=(i%2==0?1365:117)+(float)r.NextDouble()*221,y=636+z*258;
float s=G((Sin(t*2.8+i*84)+1)*6)*S((t-1.5f)*1.2f)*fade;
if(s<.025f)continue;
float l=s*(1+z*6);x+=Sin(t*1.4+i)*6;y+=Sin(t*2.6+i*71)*2;
using(Pen p=new Pen(White(s),1.35f)){g.DrawLine(p,x-l,y,x+l,y);if(i%5==0)g.DrawLine(p,x,y-l*1.2f,x,y+l*1.2f);}}
for(int n=0;n<17;n++){
float size=(float)r.NextDouble()*14+3;
float bx=(n%2==0?1375:76)+250*(float)r.NextDouble()+Sin(t*.95+n*4)*18+t*9;
float by=1030-(float)r.NextDouble()*680-t*(14+size*1.45f);
if(live){
    bx-=9*t;
    bx+=58*Sin(9*t/58);
    float floor=n%2==0?-40:557,range=1050-floor;
    by=floor+((by-floor)%range+range)%range;
}
if(bx<500&&by<605)continue;
float strength=fade*S((t-1.55f)/1.2f)*(.44f+.24f*Sin(t*1.6+n))*.8f;
g.TranslateTransform(bx,by);g.RotateTransform(28);
using(var shape=new GraphicsPath()){
shape.AddEllipse(-size*.79f,-size,size*1.58f,size*2);
using(var paint=new PathGradientBrush(shape)){
paint.CenterColor=Color.FromArgb(0,30,113,214);paint.SurroundColors=new[]{Color.FromArgb(C(strength*148),76,180,255)};
g.FillPath(paint,shape);}}
using(var arc=new Pen(White(strength),1.15f))g.DrawArc(arc,-size*.79f,-size,size*1.58f,size*2,46,71);
using(var spot=new SolidBrush(White(strength*1.35f)))g.FillEllipse(spot,-size*.48f,-size*.89f,size*.53f,size*.41f);
g.ResetTransform();}
if(withText)DrawOverlay(g,t,W,H,live);
}
internal static void DrawOverlay(Graphics g,float t,int width,int height,bool live=true){
g.SmoothingMode=SmoothingMode.AntiAlias;
g.TextRenderingHint=TextRenderingHint.AntiAliasGridFit;
float a=S((t-.5f)/.86f)*(live?1:1-S((t-7.42f)/.59f)), b=S((t-1.28f)/.78f)*(live?1:1-S((t-7.35f)/.61f));
float ratio=(float)width/height;
float scale=Math.Min(width/1450f,height/900f);
if(ratio>1.78f)scale=Math.Min(width/1600f,height/650f);
float bottom=S((1.36f-ratio)/.18f);
if(bottom>0){
    float compact=Math.Min(width/560f,height/985f);
    scale=scale+(compact-scale)*bottom;
    var band=new Rectangle(0,(int)(height*.60f),width,height-(int)(height*.60f)+1);
    using(var shade=new LinearGradientBrush(band,Color.FromArgb(0,2,10,30),Color.FromArgb(C(bottom*215*a),2,10,30),90f))
        g.FillRectangle(shade,band);
}
float left=width*.055f-128*scale;
float top=height*.5f-450*scale;
top+=(height-648*scale-top)*bottom;
g.TranslateTransform(left,top);
g.ScaleTransform(scale,scale);
float Y=340+17*(1-S((t-.45f)/.85f));
using(var title=new Font("Segoe UI",98,FontStyle.Bold,GraphicsUnit.Pixel))
using(var sub=new Font("Microsoft YaHei UI",22,FontStyle.Regular,GraphicsUnit.Pixel))
using(var tiny=new Font("Consolas",16,FontStyle.Regular,GraphicsUnit.Pixel)){
float eyebrow=a*S((ratio-.84f)/.17f);
Label(g,"A T R I    /    BLUE HOUR",tiny,128,Y-25,eyebrow*.8f);
using(Pen pen=new Pen(White(eyebrow*.63f),1))g.DrawLine(pen,366,Y-15,411,Y-15);
using(var br=new LinearGradientBrush(new Point(126,0),new Point(470,0),White(a),Color.FromArgb(C(a*255),98,201,255))){
br.InterpolationColors=new ColorBlend(3){Colors=new[]{White(a),Color.FromArgb(C(a*255),123,210,255),White(a)},Positions=new[]{0f,.5f,1f}};
br.TranslateTransform(155*Sin(t*1.45),0);g.DrawString("Codex",title,br,120,Y-6,StringFormat.GenericTypographic);}
Label(g,"海风起了，欢迎回来。",sub,128,482+7*(1-b),b*.94f);
float progress=S((t-.55f)/6.86f)*.67f+.33f*S((t-.7f)/3.1f);

float X=129+282*progress;
using(Pen track=new Pen(White(b*.25f),2))g.DrawLine(track,129,535,411,535);
using(Pen fg=new Pen(White(b),2))g.DrawLine(fg,129,535,X,535);
for(int i=1;i<=9;i++)using(Brush br=new SolidBrush(White(b*.12f)))g.FillEllipse(br,X-i,535-i,i*2,i*2);
if(live && t>=7.42f){
    float f=S((t-7.42f)/.4f);
    // The bar stays full while a distinct point of light moves back and forth.
    float center=270-139*(float)Math.Cos((t-7.42f)*2.7);
    using(var fill=new SolidBrush(Color.FromArgb(C(203*f),37,114,184)))g.FillRectangle(fill,129,533,282,4);
    for(int j=14;j>=1;j--){
        using(var glow=new SolidBrush(Color.FromArgb(C(f*(7+19f/j)),84,214,255)))
            g.FillEllipse(glow,center-j*1.8f,535-j*.68f,3.6f*j,1.36f*j);
    }
    using(var dot=new SolidBrush(White(f)))g.FillEllipse(dot,center-3.7f,531.3f,7.4f,7.4f);
    float wait=S((t-8.45f)/.48f);
    if(wait>0)using(var hint=new Font("Microsoft YaHei UI",17,FontStyle.Regular,GraphicsUnit.Pixel)){
        Label(g,"正在等待工作区",hint,128,576,wait*.84f);
        for(int j=0;j<3;j++){
            float pulse=.5f+.5f*Sin(t*5.7-j*1.45);
            using(var dot=new SolidBrush(White(wait*(.35f+.65f*pulse))))
                g.FillEllipse(dot,257+9*j,588-4*pulse,4,4);
        }
        Label(g,"按 Esc 进入",hint,312,576,wait);
    }
}
}}
internal static void Paint(byte[] buffer, Bitmap canvas, int index,bool withText=true) {
    pixels=buffer;
    float time=index/30f;
    Frame(time,true);
    using(Graphics g=Graphics.FromImage(canvas)) Draw(g,time,true,withText);
}
static void Main(){
Prepare();
pixels=new byte[N*4]; var proc=Process.Start(new ProcessStartInfo("ffmpeg","-hide_banner -loglevel error -y -f rawvideo -pix_fmt bgra -s 1600x900 -r 30 -i pipe:0 -an -c:v libx264 -threads 6 -preset fast -crf 11 -pix_fmt yuv420p -movflags +faststart ATRI-HD.mp4"){UseShellExecute=false,RedirectStandardInput=true,CreateNoWindow=true});
var pin=GCHandle.Alloc(pixels,GCHandleType.Pinned);
using(var canvas=new Bitmap(W,H,W*4,PixelFormat.Format32bppArgb,pin.AddrOfPinnedObject()))
using(var output=proc.StandardInput.BaseStream){
for(int f=0;f<8.5*F;f++){
float t=f/(float)F;
Frame(t);
using(Graphics g=Graphics.FromImage(canvas))Draw(g,t);
if(f==128)canvas.Save("reference.png",ImageFormat.Png); output.Write(pixels,0,pixels.Length);
if(f%60==0)Console.WriteLine(t);
}}
pin.Free();proc.WaitForExit();Environment.ExitCode=proc.ExitCode;
}}









