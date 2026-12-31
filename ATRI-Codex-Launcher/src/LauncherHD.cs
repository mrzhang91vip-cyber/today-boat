using System;
using System.IO;


using System.Drawing;
using System.Drawing.Imaging;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Forms;

[assembly: System.Reflection.AssemblyProduct("ATRI Codex Launcher")]
[assembly: System.Reflection.AssemblyVersion("1.0.0.2")]
[assembly: System.Reflection.AssemblyFileVersion("1.0.0.2")]
[assembly: System.Reflection.AssemblyInformationalVersion("1.0.0-beta.2")]

sealed partial class Atri : Form {
    const int FPS=30, Count=255;
    const string AppId="OpenAI.Codex_2p2nqsd0c76g0!App";
    [DllImport("user32.dll")] static extern bool SetProcessDPIAware();
    [DllImport("user32.dll")] static extern bool IsIconic(IntPtr h);
    [DllImport("user32.dll")] static extern bool ShowWindowAsync(IntPtr h,int state);
    [DllImport("user32.dll")] static extern bool SetForegroundWindow(IntPtr h);
    [DllImport("user32.dll")] static extern IntPtr GetForegroundWindow();
    [DllImport("user32.dll")] static extern bool IsWindow(IntPtr h);
    [DllImport("user32.dll")] static extern bool IsWindowVisible(IntPtr h);
    [DllImport("user32.dll")] static extern bool IsHungAppWindow(IntPtr h);
    [DllImport("user32.dll")] static extern bool GetClientRect(IntPtr h,out RECT box);

    [DllImport("dwmapi.dll")] static extern int DwmGetWindowAttribute(IntPtr h,int attr,out int val,int size);
    [StructLayout(LayoutKind.Sequential)] struct RECT {public int left,top,right,bottom;}
    const int W=1600,H=900;
    const double Fade=7.96, End=8.50;
    static bool testWait;
    volatile IntPtr checking, discovered;
    int visualIndex;
    bool geometryReady;
    volatile bool interactive;
    long checkedAt,observedFrom;
    int paintedChecks,blankChecks,rechecks;
    double stableVisualAt=-1;
    IntPtr activeSeen;
    bool foregroundBelongs;
    int foreignFrames;
    bool background;
    double foreignSince=-1;
    int transfers;
    double checkAt,visibleAt=-1,stagedAt=-1,fadeAt=double.PositiveInfinity;
    bool activated;
    IntPtr focusRequestedFor;

    int extendedFrames, editorChecks, changedFrames;
    int sampled=-1;
    void MonitorClient(){
        IntPtr last=IntPtr.Zero;
        int successes=0;
        long initial=-1;
        while(!stopping){
            var handle=checking;
            if(handle==IntPtr.Zero){
                discovered=FindClient();
            }
            if(handle!=last){last=handle;successes=0;initial=-1;interactive=false;}
            bool success=false;
            long before=clock.ElapsedMilliseconds;
            if(handle!=IntPtr.Zero){
                try {success=Workspace.IsClient(handle) && Workspace.Interactive(handle);}
                catch(Exception){success=false;}
                Interlocked.Increment(ref editorChecks);
            }
            if(stopping)return;
            if(testWait && clock.Elapsed.TotalSeconds<15.5)success=false;
            if(handle==checking && success){
                if(successes==0 || before-Interlocked.Read(ref checkedAt)>1450){successes=0;initial=before;}
                successes++;
                Interlocked.Increment(ref paintedChecks);
                Interlocked.Exchange(ref observedFrom,before);
                Interlocked.Exchange(ref checkedAt,clock.ElapsedMilliseconds);
                interactive=successes>=3 && clock.ElapsedMilliseconds-initial>=1100;
            }else{
                successes=0;initial=-1;interactive=false;
                if(handle!=IntPtr.Zero)Interlocked.Increment(ref blankChecks);
            }
            Thread.Sleep(370);
        }
    }
    Rectangle picture;
    IntPtr memoryDC,dib,oldBitmap,bits;
    bool restoreRequested;
    int lastAlpha=-1,alphaReversals,frameErrors;
    long lastSubmit,peakGap;
    [StructLayout(LayoutKind.Sequential,Pack=1)]
    struct Blend { public byte operation,flags,opacity,format; }
    [DllImport("gdi32.dll",SetLastError=true)] static extern IntPtr CreateCompatibleDC(IntPtr dc);
    [DllImport("gdi32.dll",SetLastError=true)] static extern IntPtr CreateDIBSection(IntPtr dc,ref Info header,uint mode,out IntPtr pixels,IntPtr section,uint offset);
    [DllImport("gdi32.dll")] static extern IntPtr SelectObject(IntPtr dc, IntPtr obj);
    [DllImport("gdi32.dll")] static extern bool DeleteObject(IntPtr obj);
    [DllImport("gdi32.dll")] static extern bool DeleteDC(IntPtr dc);
    [DllImport("user32.dll",SetLastError=true)] static extern bool UpdateLayeredWindow(IntPtr hwnd,IntPtr dest,ref Point location,ref Size size,IntPtr src,ref Point origin,uint key,ref Blend blend,uint flags);
    [DllImport("dwmapi.dll")] static extern int DwmSetWindowAttribute(IntPtr hwnd,int attr,ref int value,int size);
    protected override CreateParams CreateParams {
        get {
            var cp=base.CreateParams;
            cp.ExStyle|=0x80000 | 0x80; // Layered tool window, no separate taskbar button.
            return cp;
        }
    }
    void CreateSurface(){
        memoryDC=CreateCompatibleDC(IntPtr.Zero);
        var header=new Info{size=40,width=picture.Width,height=-picture.Height,planes=1,bpp=32};
        dib=CreateDIBSection(memoryDC,ref header,0,out bits,IntPtr.Zero,0);
        if(memoryDC==IntPtr.Zero||dib==IntPtr.Zero||bits==IntPtr.Zero)
            throw new System.ComponentModel.Win32Exception();
        oldBitmap=SelectObject(memoryDC,dib);
        if(oldBitmap==IntPtr.Zero)throw new System.ComponentModel.Win32Exception();
        surface=new Bitmap(picture.Width,picture.Height,picture.Width*4,PixelFormat.Format32bppRgb,bits);
    }
    void ReleaseSurface(){
        if(surface!=null){surface.Dispose();surface=null;}
        if(oldBitmap!=IntPtr.Zero)SelectObject(memoryDC,oldBitmap);
        if(dib!=IntPtr.Zero)DeleteObject(dib);
        if(memoryDC!=IntPtr.Zero)DeleteDC(memoryDC);
        oldBitmap=dib=memoryDC=bits=IntPtr.Zero;
    }
    static double Ease(double u){
        u=Math.Max(0,Math.Min(1,u));
        return u*u*(3-2*u);
    }
    void Present(double t){
        long start=clock.ElapsedMilliseconds;
        MatchWindow();
        Compose();
        Point origin=Point.Empty,location=picture.Location;
        Size size=picture.Size;
        int alpha=(int)Math.Round(255*Ease(t/.32)*(1-Ease((t-Fade)/(8.5-Fade))));
        if(lastAlpha>=0 && ((t<=Fade && alpha<lastAlpha)||(t>Fade && alpha>lastAlpha)))alphaReversals++;
        var blend=new Blend{opacity=(byte)alpha};
        if(!UpdateLayeredWindow(Handle,IntPtr.Zero,ref location,ref size,memoryDC,ref origin,0,ref blend,2)){
            frameErrors++;
            throw new System.ComponentModel.Win32Exception();
        }
        lastAlpha=alpha;
        long stamp=clock.ElapsedMilliseconds;
        peakGap=Math.Max(peakGap,stamp-lastSubmit);
        lastSubmit=stamp;
        paintMs+=stamp-start;
        displayed++;
    }
    protected override void OnPaintBackground(PaintEventArgs e){}
    protected override void OnPaint(PaintEventArgs e){}
    protected override void OnLoad(EventArgs e){
        base.OnLoad(e);
        int disable=1;
        DwmSetWindowAttribute(Handle,3,ref disable,4);
        CreateSurface();
        Present(0);
    }
    void RestoreOnce(){
        if(!restoreRequested && target!=IntPtr.Zero && IsIconic(target)){
            restoreRequested=true;
            ShowWindowAsync(target,3);
        }
    }

    bool CanPresent(){
        if(target==IntPtr.Zero || !IsWindow(target) || !IsWindowVisible(target) ||
           IsIconic(target) || IsHungAppWindow(target))return false;
        RECT size;
        int cloaked;
        return GetClientRect(target,out size) && size.right>120 && size.bottom>100 &&
            (DwmGetWindowAttribute(target,14,out cloaked,4)!=0 || cloaked==0);
    }
    void PollClient(double now){
        if(now<checkAt)return;
        checkAt=now+.32;
        if(!IsWindow(target)||!IsWindowVisible(target)){target=discovered;restoreRequested=false;geometryReady=false;}
        if(!CanPresent()){
            visibleAt=-1;
            checking=IntPtr.Zero;
            interactive=false;
            if(GetForegroundWindow()==Handle)RestoreOnce();
            return;
        }
        if(now>=.32)geometryReady=SizeSettled(now);
        if(visibleAt<0)visibleAt=now;
        if(checking!=target){
            interactive=false;
            checking=target;
            visibleAt=now;
        }
    }
    // Only opacity depends on readiness. The image and overlay clocks never pause.
    double Transition(double elapsed){
        if(preview || problem!=null)return elapsed;

        PollClient(elapsed);
        bool recent=clock.ElapsedMilliseconds-Interlocked.Read(ref checkedAt)<1300;
        bool gate=interactive && checking==target && recent && visibleAt>=0 && elapsed-visibleAt>=.95 && geometryReady;
        if(stagedAt>=0 && (!gate || !CanPresent() || previousBox!=ClientBox(target) ||
            (elapsed>=fadeAt && !background && GetForegroundWindow()!=target))){
            stagedAt=-1;fadeAt=double.PositiveInfinity;
            background=false;geometryReady=false;
            stableSince=elapsed;
            stableVisualAt=-1;
            return Math.Min(elapsed,Fade);
        }
        if(elapsed>=fadeAt)return Fade+elapsed-fadeAt;
        if(stagedAt<0){
            if(elapsed>=7.42 && gate && CanPresent()){
                var active=GetForegroundWindow();
                // A user who switched to a different app should not get focus stolen. Check
                // the actual painted workspace twice more before closing in the background.
                background=yielded && foreignSince>=0 && elapsed-foreignSince>1.6 &&
                    active!=target && active!=Handle && active!=IntPtr.Zero && !Workspace.IsClient(active);
                if(background || active==target || (active==Handle && SetForegroundWindow(target))){
                    stagedAt=elapsed;
                    activated=!background;
                    transfers++;
                }
            }
        }else if(background && !yielded){
            background=false;
            stagedAt=-1;
        }else if(!background && GetForegroundWindow()!=target){
            // A splash host, replaced window, or user switching apps is not a successful handoff.
            if(elapsed-stagedAt>.18){ stagedAt=-1;activated=false; }
        }else if(Interlocked.Read(ref observedFrom)>=(stagedAt+(background?1.15:.25))*1000){
            // A fresh visual check must START after staging. A pre-existing positive sample is insufficient.
            rechecks++;
            stableVisualAt=elapsed;
            fadeAt=elapsed;
        }
        return Math.Min(elapsed,Fade);
    }
    sealed class Surface : IDisposable {
        public readonly byte[] rgba=new byte[W*H*4];
        public readonly GCHandle handle;
        public readonly Bitmap canvas;
        public Surface(){
            handle=GCHandle.Alloc(rgba,GCHandleType.Pinned);
            canvas=new Bitmap(W,H,W*4,PixelFormat.Format32bppArgb,handle.AddrOfPinnedObject());
        }
        public void Render(int n,bool labels=false){Scene.Paint(rgba,canvas,n,labels);}
        public void Dispose(){canvas.Dispose();handle.Free();}
    }
    readonly Surface[] slots=new Surface[4];
    readonly AutoResetEvent advance=new AutoResetEvent(false);
    volatile int ready=-1,current=0;
    volatile bool stopping;
    Thread renderer;
    void Produce(){
        for(int n=ready+1;!stopping;n++){
            while(n-current>=slots.Length&&!stopping)advance.WaitOne();
            if(stopping)return;
            long start=clock.ElapsedMilliseconds;
            slots[n%slots.Length].Render(n);
            decodeMs+=clock.ElapsedMilliseconds-start;
            ready=n;
        }
    }
    readonly Stopwatch clock=new Stopwatch();
    System.Threading.Timer timer;
    int pending;
    long decodeMs, paintMs;
    [StructLayout(LayoutKind.Sequential)]
    struct Info {
        public int size,width,height;
        public short planes,bpp;
        public int compression,imageSize,xppm,yppm,used,important;
    }
    void Tick(object state){
        if(stopping||Interlocked.Exchange(ref pending,1)!=0)return;
        try{BeginInvoke((MethodInvoker)NextFrame);}
        catch(InvalidOperationException){}
    }
    bool yielded;
    void RespectShell(){
        IntPtr active=GetForegroundWindow();
        if(active==IntPtr.Zero)return;
        if(active!=activeSeen){
            activeSeen=active;
            foregroundBelongs=active==Handle||active==target||Workspace.IsClient(active);
        }
        if(foregroundBelongs||active==target){
            foreignSince=-1;
            foreignFrames=0;
            if(yielded){
                yielded=false;
                TopMost=true;
                MarkDisplay(Handle,true);
            }
            if(active!=Handle && focusRequestedFor!=active && stagedAt<0){
                focusRequestedFor=active;
                Activate();
            }
        }else if(!yielded && ++foreignFrames>=3){
            foreignSince=clock.Elapsed.TotalSeconds;
            // Only yield to the shell or to a genuinely different program.
            MarkDisplay(Handle,false);
            TopMost=false;
            yielded=true;
            focusRequestedFor=IntPtr.Zero;
        }
    }
    void NextFrame(){
        try{
            if(stopping)return;
            double elapsed=clock.Elapsed.TotalSeconds;
            if(elapsed>.25)RespectShell();
            double seconds=Transition(elapsed);
            if(seconds>=End || (diagnostics && elapsed>28)){Close();return;}
            int index=(int)(elapsed*FPS);
            if(index<=visualIndex)return;
            if(index>visualIndex+1)missed+=index-visualIndex-1;
            visualIndex=index;
            int next=Math.Min(index,ready);
            if(next>current){current=next;advance.Set();}
            Present(seconds);
            if(index>=Count){
                extendedFrames++;
                if(diagnostics){
                    int v=0;
                    var pixels=slots[current%slots.Length].rgba;
                    for(int i=8192;i<pixels.Length;i+=65536)v=unchecked(v*31+pixels[i]);
                    if(sampled!=v)changedFrames++;
                    sampled=v;
                }
            }
        }finally{Interlocked.Exchange(ref pending,0);}
    }
    int displayed,missed;
    IntPtr target;
    bool preview, started, diagnostics;
    string problem;
    static IntPtr FindClient(){return Workspace.Find();}
    static void OpenClient(){
        var shell=new ProcessStartInfo(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows),"explorer.exe"),
            @"shell:AppsFolder\"+AppId){UseShellExecute=true};
        using(Process launch=Process.Start(shell)){}
    }
    static void ResumeClient(){
        var window=FindClient();
        if(window!=IntPtr.Zero && Workspace.IsClient(window)){
            if(IsIconic(window))ShowWindowAsync(window,9); // SW_RESTORE
            if(SetForegroundWindow(window))return;
        }
        // Let the packaged app handle activation when only a background process exists.
        OpenClient();
    }
    void StartClient(){
        if(!IsWindow(target))target=FindClient();
        if(target!=IntPtr.Zero){
            RestoreOnce();
            return;
        }
        try{
            OpenClient();
        }catch(Exception ex){problem=ex.Message;}
    }
    Atri(bool onlyPreview,bool log) {
        preview=onlyPreview; diagnostics=log;
        Text="ATRI · Codex";
        AutoScaleMode=AutoScaleMode.None;
        FormBorderStyle=FormBorderStyle.None;
        StartPosition=FormStartPosition.Manual;
        ShowInTaskbar=false;TopMost=true;
        SetStyle(ControlStyles.Opaque | ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint,true);
        if(!preview)target=FindClient();
        picture=(target!=IntPtr.Zero ? Screen.FromHandle(target) : Screen.FromPoint(Cursor.Position)).Bounds;
        Bounds=picture;
        Scene.Prepare();
        for(int n=0;n<slots.Length;n++){
            slots[n]=new Surface();
            slots[n].Render(n);
            ready=n;
        }
        Shown+=delegate{
            renderer=new Thread(Produce){IsBackground=true};
            renderer.Start();
            MarkDisplay(Handle,true);
            started=true;clock.Start();timer=new System.Threading.Timer(Tick,null,12,10);
            if(!preview){
                Activate();
                StartClient();
                discovered=target;
                var monitor=new Thread(MonitorClient){IsBackground=true};
                monitor.SetApartmentState(ApartmentState.MTA);
                monitor.Start();
            }
        };
    }
    protected override void OnFormClosing(FormClosingEventArgs e){
        if(timer!=null)timer.Change(Timeout.Infinite,Timeout.Infinite);
        if(!preview&&started){
            if(!IsWindow(target))target=FindClient();
            IntPtr active=GetForegroundWindow();
            if(target!=IntPtr.Zero && (active==Handle||active==target||active==IntPtr.Zero)){
                RestoreOnce();
                MarkDisplay(Handle,false);

                activated=active==target||SetForegroundWindow(target);
            }
        }
        if(diagnostics)File.WriteAllText(Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"playback-test.txt"),
            "elapsed_ms="+clock.ElapsedMilliseconds+" painted="+displayed+" paint_ms="+paintMs+" render_ms="+decodeMs+" skipped="+missed+" window="+ClientSize.Width+"x"+ClientSize.Height+" last_frame="+current+" overlay_frame="+visualIndex+" stable_since="+stableSince+" client_window="+(target!=IntPtr.Zero)+" preview="+preview+" picture="+picture.Width+"x"+picture.Height+" staged_s="+stagedAt+" activated="+activated+" foreground_client="+(target!=IntPtr.Zero&&GetForegroundWindow()==target)+" alpha_reversals="+alphaReversals+" layer_errors="+frameErrors+" max_gap_ms="+peakGap+" extra_frames="+extendedFrames+" changed_frames="+changedFrames+" editor_checks="+editorChecks+" interactive="+interactive+" layout_changes="+layoutChanges+" esc="+inputSkipped+" shell_in_front="+yielded+" background="+background+" transfers="+transfers+" painted_checks="+paintedChecks+" rejected_checks="+blankChecks+" verified_s="+stableVisualAt+" rechecks="+rechecks+" icons="+Workspace.stats.buttonIcons+" regions="+Workspace.stats.regions+" handle="+target+ScreenReport()+" error="+problem);
        base.OnFormClosing(e);
    }
    protected override void Dispose(bool disposing){
        if(disposing && !stopping){
            stopping=true;
            if(timer!=null)timer.Dispose();
            advance.Set();
            if(renderer!=null)renderer.Join();
            advance.Dispose();
            ReleaseSurface();
            foreach(var slot in slots)if(slot!=null)slot.Dispose();}
        base.Dispose(disposing);
    }
    [STAThread] static int Main(string[] args){
        if(!SetProcessDpiAwarenessContext(new IntPtr(-4)))SetProcessDPIAware();
        bool test=Array.IndexOf(args,"--verify")>=0;
        bool preview=Array.IndexOf(args,"--preview")>=0;
        bool report=Array.IndexOf(args,"--test-playback")>=0;
        testWait=report && Array.IndexOf(args,"--test-wait")>=0;
        try{
            using(var single=new Mutex(true,@"Local\AtriBlueHourLauncher_0319",out acquired)){
                if(!acquired)return test?3:0;
                if(!test && !preview && Workspace.IsRunning()){
                    ResumeClient();
                    return 0;
                }
                using(var a=new Atri(preview,report)){
                    if(test){
                        for(int i=0;i<Count;i++){
                            a.slots[0].Render(i,true);
                            if(i==128)a.slots[0].canvas.Save(Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"verify-frame.png"),ImageFormat.Png);
                            if(i==254 && a.slots[0].canvas.GetPixel(840,520).R<100)throw new InvalidDataException("End frame unexpectedly dark");
                        }
                        foreach(int n in new[]{270,300,540,900,3600,18000}){
                            a.slots[0].Render(n,true);
                            if(a.slots[0].canvas.GetPixel(350,535).G<120)throw new InvalidDataException("Bar missing");
                            if(n==300)a.slots[0].canvas.Save(Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"wait.png"),ImageFormat.Png);
                        }
                        a.InspectLayouts();
                        return 0;
                    }
                    Application.Run(a);
                    a.FinishAfterSkip();

                    if(a.problem!=null){MessageBox.Show("无法启动桌面客户端。"+a.problem,"ATRI · Codex");return 2;}
                }
            }
            return 0;
        }catch(Exception ex){
            if(!test)MessageBox.Show(ex.Message,"ATRI · Codex");
            return 1;
        }
    }
    static bool acquired;
}


















