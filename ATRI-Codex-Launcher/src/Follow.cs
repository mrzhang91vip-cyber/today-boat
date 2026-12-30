using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using System.Windows.Forms;

sealed partial class Atri {
    [DllImport("user32.dll")] static extern bool SetProcessDpiAwarenessContext(IntPtr value);
    [DllImport("user32.dll")] static extern bool GetWindowRect(IntPtr hwnd,out RECT r);
    [DllImport("user32.dll")] static extern bool IsZoomed(IntPtr hwnd);
    [DllImport("dwmapi.dll",EntryPoint="DwmGetWindowAttribute")]
    static extern int GetFrameBounds(IntPtr hwnd,int attribute,out RECT r,int bytes);

    Bitmap surface;
    int layoutChanges, inputSkipped;
    void MatchWindow(){
        Rectangle next=Screen.FromRectangle(picture).Bounds;
        if(next==picture)return;
        bool resize=picture.Size!=next.Size;
        picture=next;
        if(resize){
            // The previous image stays in the compositor until the entire replacement is ready.
            ReleaseSurface();
            CreateSurface();
        }
        layoutChanges++;
    }
    static Rectangle Crop(Size dest){
        double aspect=(double)dest.Width/dest.Height;
        int sw=Math.Min(W,(int)Math.Round(H*aspect));
        int sh=Math.Min(H,(int)Math.Round(W/aspect));
        int sx=(int)Math.Round(830-sw*(.5+.25*Ease((aspect-.77)/.56)));
        int sy=(int)Math.Round(403-sh*.46);
        return new Rectangle(Math.Min(W-sw,Math.Max(0,sx)),Math.Min(H-sh,Math.Max(0,sy)),sw,sh);
    }
    // Sample pixel centers. Reuse horizontal/vertical interpolation weights until the size changes.
    struct Sample {
        public int a,b;
        public uint weight;
    }
    Sample[] cols,rows;
    static Sample[] Samples(int count,int offset,int span,int stride){
        var result=new Sample[count];
        for(int n=0;n<count;n++){
            double f=Math.Max(0, Math.Min(span-1,(n+.5)*span/count-.5));
            int i=(int)f;
            result[n]=new Sample{a=(i+offset)*stride,b=(Math.Min(span-1,i+1)+offset)*stride,
                                 weight=(uint)((f-i)*256+.5)};
        }
        return result;
    }
    [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]
    static uint BlendPixels(uint a,uint b,uint t){
        const uint pair=0x00ff00ff;
        uint rb=((a&pair)*(256-t)+(b&pair)*t+0x800080)>>8;
        uint g=((a&0xff00)*(256-t)+(b&0xff00)*t+0x8000)>>8;
        return (rb&pair)|(g&0xff00)|0xff000000;
    }
    unsafe void ResizeFrame(Surface source,Size size){
        if(cols==null || cols.Length!=size.Width || rows.Length!=size.Height){
            var rect=Crop(size);
            cols=Samples(size.Width,rect.Left,rect.Width,1);
            rows=Samples(size.Height,rect.Top,rect.Height,W);
        }
        // Source is pinned for the lifetime of the renderer. The UI owns the destination DIB.
        var address=source.handle.AddrOfPinnedObject();
        var destination=bits;
        int width=size.Width;
        System.Threading.Tasks.Parallel.For(0,size.Height,y=>{
            var row=rows[y];
            uint* top=(uint*)address+row.a;
            uint* lower=(uint*)address+row.b;
            uint* output=(uint*)destination+y*width;
            for(int x=0;x<width;x++){
                var c=cols[x];
                uint v0=BlendPixels(top[c.a],top[c.b],c.weight);
                uint v1=BlendPixels(lower[c.a],lower[c.b],c.weight);
                output[x]=BlendPixels(v0,v1,row.weight);
            }
        });
    }
    void Compose(){
        var source=slots[current%slots.Length];
        var size=picture.Size;
        if(size.Width==W && size.Height==H){
            Marshal.Copy(source.rgba,0,bits,source.rgba.Length);
        }else{
            ResizeFrame(source,size);
        }
        using(var g=Graphics.FromImage(surface))Scene.DrawOverlay(g,visualIndex/(float)FPS,size.Width,size.Height);
    }
    void InspectLayouts(){
        int saved=current;
        var previous=picture;
        current=visualIndex=300;
        slots[current%slots.Length].Render(current);
        foreach(var size in new[]{new Size(1920,1200),new Size(1280,720),new Size(750,1080),new Size(1366,560),new Size(620,570)}){
            picture=new Rectangle(Point.Empty,size);
            CreateSurface();
            Compose();
            surface.Save("layout-"+size.Width+".png",ImageFormat.Png);
            ReleaseSurface();
        }
        current=visualIndex=saved;
        picture=previous;
    }
    // Only consume keys delivered to our own window. Do not register global hotkeys.
    protected override bool ProcessCmdKey(ref Message msg,Keys keys){
        if(keys==Keys.Escape){SkipAnimation();return true;}
        if(keys==Keys.LWin || keys==Keys.RWin)return base.ProcessCmdKey(ref msg,keys);
        if((keys&Keys.Alt)!=0)return base.ProcessCmdKey(ref msg,keys);
        return true;
    }
    protected override void OnKeyDown(KeyEventArgs e){
        if(e.KeyCode==Keys.LWin || e.KeyCode==Keys.RWin){base.OnKeyDown(e);return;}
        e.Handled=true;
        e.SuppressKeyPress=true;
        if(e.KeyData==Keys.Escape)SkipAnimation();
    }
    protected override void OnKeyPress(KeyPressEventArgs e){e.Handled=true;}
    void SkipAnimation(){
        if(stopping||inputSkipped!=0)return;
        inputSkipped=1;
        if(!preview && !IsWindow(target))target=FindClient();
        Close();
    }
}




