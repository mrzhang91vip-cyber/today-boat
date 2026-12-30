using System;
using System.Drawing;
using System.IO;
using System.Windows.Forms;
using System.Runtime.InteropServices;
sealed partial class Atri {
    [DllImport("user32.dll")] static extern bool ClientToScreen(IntPtr h,ref Point p);
    [DllImport("user32.dll")] static extern IntPtr WindowFromPoint(Point p);
    [DllImport("user32.dll")] static extern IntPtr GetAncestor(IntPtr h,uint type);
    [ComImport,Guid("602D4995-B13A-429B-A66E-1935E44F4317"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface ITaskbarList2 {
        void HrInit();
        void AddTab(IntPtr h);
        void DeleteTab(IntPtr h);
        void ActivateTab(IntPtr h);
        void SetActiveAlt(IntPtr h);
        void MarkFullscreenWindow(IntPtr h,[MarshalAs(UnmanagedType.Bool)] bool fullscreen);
    }
    static bool MarkDisplay(IntPtr h,bool full){
        if(h==IntPtr.Zero || !IsWindow(h))return false;
        object obj=null;
        try{
            obj=Activator.CreateInstance(Type.GetTypeFromCLSID(new Guid("56FDF344-FD6D-11D0-958A-006097C9A090")));
            var taskbar=(ITaskbarList2)obj;
            taskbar.HrInit();
            taskbar.MarkFullscreenWindow(h,full);
            return true;
        }catch(COMException){return false;}
        finally{ if(obj!=null)Marshal.FinalReleaseComObject(obj); }
    }
    IntPtr expanded;
    int changes;
    double adjustedAt=-10, stableSince=-1;
    Rectangle previousBox;

    static Rectangle ActualFrame(IntPtr h){
        RECT b;
        if(h==IntPtr.Zero||IsIconic(h)||!IsWindowVisible(h))return Rectangle.Empty;
        if(GetFrameBounds(h,9,out b,16)!=0 && !GetWindowRect(h,out b))return Rectangle.Empty;
        return Rectangle.FromLTRB(b.left,b.top,b.right,b.bottom);
    }
    static Rectangle ClientBox(IntPtr h){
        RECT r;
        var p=Point.Empty;
        if(!GetClientRect(h,out r)||!ClientToScreen(h,ref p))return Rectangle.Empty;
        return new Rectangle(p.X,p.Y,r.right,r.bottom);
    }
    static bool Covers(Rectangle r, Rectangle display){
        return !r.IsEmpty && r.Left<=display.Left && r.Top<=display.Top &&
                r.Right>=display.Right && r.Bottom>=display.Bottom;
    }
    bool Filled(){return Covers(ClientBox(target),picture);}
    // Finalize geometry while the splash is opaque. Do not resize again on dismissal.
    bool SizeSettled(double now){
        if(!CanPresent())return false;
        var box=ClientBox(target);
        if(box.Width<100||box.Height<80)return false;
        if(expanded!=target){
            expanded=target; changes=0; adjustedAt=-10;
            stableSince=now;previousBox=box;

        }
        if(previousBox!=box){stableSince=now;previousBox=box;}
        var screen=Screen.FromHandle(target);
        bool full=Covers(box,screen.Bounds);
        bool sized=full||IsZoomed(target)||Covers(box,screen.WorkingArea);
        if(!sized && changes<2 && now-adjustedAt>1.4){
            // Use the final safe area right away; the taskbar used to obscure the bottom of an
            // artificially stretched window. Leave an existing genuine fullscreen window intact.
            ShowWindowAsync(target,3);
            changes++;adjustedAt=stableSince=now;
            return false;
        }
        return (sized || (changes>=2 && now-adjustedAt>1.4)) && now-stableSince>=.65;
    }
    void FinishAfterSkip(){
        if(preview||inputSkipped==0||problem!=null)return;
        // If Esc preceded creation of the client, find it once without holding the splash open.
        var wait=System.Diagnostics.Stopwatch.StartNew();
        while(!IsWindow(target) && wait.ElapsedMilliseconds<12000){
            target=FindClient();
            if(target==IntPtr.Zero)System.Threading.Thread.Sleep(150);
        }
        if(IsWindow(target)&&!IsZoomed(target)&&!Filled()&&changes==0)ShowWindowAsync(target,3);
    }
    string ScreenReport(){
        var p=new Point(picture.Left+picture.Width/2,picture.Bottom-15);
        return " frame="+ActualFrame(target)+" client="+ClientBox(target)+" display="+picture+
            " covered="+Filled()+" adjustments="+changes+" bottom_is_client="+
            (GetAncestor(WindowFromPoint(p),2)==target);
    }
}




