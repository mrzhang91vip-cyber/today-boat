using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;

internal static class Painted {
    [StructLayout(LayoutKind.Sequential)] struct Bounds {public int l,t,r,b;}
    [DllImport("user32.dll")] static extern bool GetClientRect(IntPtr hwnd,out Bounds rect);
    [DllImport("user32.dll")] static extern bool ClientToScreen(IntPtr h,ref Point p);
    [DllImport("user32.dll")] static extern bool PrintWindow(IntPtr hwnd,IntPtr dc,uint flags);
    internal struct Stats {
        public int regions,edges,columns,rows,editorEdges,buttonIcons;
        public bool Passed {get{return regions>=4&&columns>=3&&rows>=2&&edges>=50&&editorEdges>=18&&buttonIcons>=2;}}
        public override string ToString(){return String.Format("regions={0} edges={1} cols={2} rows={3} composer={4} controls={5} visible={6}",regions,edges,columns,rows,editorEdges,buttonIcons,Passed);}
    }
    static int Count(int flags){int n=0;while(flags!=0){n+=flags&1;flags>>=1;}return n;}
    static unsafe bool Contrast(byte* p,byte* q){
        return Math.Max(Math.Abs(p[0]-q[0]),Math.Max(Math.Abs(p[1]-q[1]),Math.Abs(p[2]-q[2])))>24;
    }
    internal static unsafe Stats Evaluate(Bitmap b,Rectangle editor,Rectangle[] controls){
        var result=new Stats();
        int w=b.Width,h=b.Height;
        int[] cells=new int[12*9];
        var data=b.LockBits(new Rectangle(0,0,w,h),ImageLockMode.ReadOnly,PixelFormat.Format32bppRgb);
        try{
            int stride=data.Stride;
            byte* start=(byte*)data.Scan0;
            int step=Math.Max(2,Math.Min(w,h)/320);
            var composer=Rectangle.Inflate(editor,Math.Min(w/16,94),Math.Min(h/8,102));
            for(int y=Math.Max(48,h/14);y<h-5;y+=step){
                for(int x=6;x<w-5;x+=step){
                    // Ignore the central loading emblem, title bar and outer border.
                    if(Math.Abs(x-w/2)<w*.135 && Math.Abs(y-h/2)<h*.17)continue;
                    byte* p=start+y*stride+x*4;
                    if(!Contrast(p,p+8)&&!Contrast(p,p+stride*2))continue;
                    result.edges++;
                    cells[(y*9/h)*12+(x*12/w)]++;
                    if(composer.Contains(x,y))result.editorEdges++;
                }
            }
            int xs=0,ys=0;
            for(int k=0;k<cells.Length;k++)if(cells[k]>=5){xs|=1<<(k%12);ys|=1<<(k/12);result.regions++;}
            result.columns=Count(xs);result.rows=Count(ys);
            foreach(var rect in controls){
                var area=Rectangle.Intersect(rect,new Rectangle(2,2,w-5,h-5));
                if(area.Width<9||area.Height<9)continue;
                if(Math.Abs(area.Left+area.Width/2-w/2)<w*.135 && Math.Abs(area.Top+area.Height/2-h/2)<h*.17)continue;
                int count=0;
                for(int y=area.Top+2;y<area.Bottom-2&&count<10;y+=2)
                    for(int x=area.Left+2;x<area.Right-2;x+=2){
                        byte* p=start+y*stride+x*4;
                        if(Contrast(p,p+8)||Contrast(p,p+stride*2))count++;
                    }
                if(count>=10)result.buttonIcons++;
            }
            return result;
        }finally{b.UnlockBits(data);}
    }
    internal static Stats Check(IntPtr h, Rectangle editor, Rectangle[] controls){
        Bounds bounds; Point origin=Point.Empty;
        if(!GetClientRect(h,out bounds)||!ClientToScreen(h,ref origin)||
           bounds.r<300||bounds.b<180||(long)bounds.r*bounds.b>40000000)return new Stats();
        editor.Offset(-origin.X,-origin.Y);
        if(!new Rectangle(0,0,bounds.r,bounds.b).Contains(editor.Left+editor.Width/2,editor.Top+editor.Height/2))return new Stats();
        for(int i=0;i<controls.Length;i++)controls[i].Offset(-origin.X,-origin.Y);
        // This transient surface contains only the client window, never the desktop or splash.
        using(var bmp=new Bitmap(bounds.r,bounds.b,PixelFormat.Format32bppRgb)){
            using(var g=Graphics.FromImage(bmp)){
                var dc=g.GetHdc();
                try{if(!PrintWindow(h,dc,3))return new Stats();}
                finally{g.ReleaseHdc(dc);}
            }
            return Evaluate(bmp,editor,controls);
        }
    }
}

