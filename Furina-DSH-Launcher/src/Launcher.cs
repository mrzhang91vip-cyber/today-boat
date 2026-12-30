using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.Drawing.Drawing2D;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Reflection;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using UIA = System.Windows.Automation;
using System.Collections.Generic;

static class Launcher {
    internal static string Target;
    const string ExeName="DeepSeek Harness.exe";
    internal static readonly string Settings=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"Furina-DSH");
    static bool Valid(string path){
        return !String.IsNullOrEmpty(path) && Path.IsPathRooted(path) && !path.StartsWith(@"\\") &&
            String.Equals(Path.GetFileName(path),ExeName,StringComparison.OrdinalIgnoreCase) && File.Exists(path);
    }
    static string Locate(){
        string config=Path.Combine(Settings,"target.txt");
        try {
            string saved=File.ReadAllText(config).Trim();
            if(Valid(saved))return saved;
        } catch {}
        foreach(var folder in new[]{Environment.SpecialFolder.Programs,Environment.SpecialFolder.CommonPrograms,Environment.SpecialFolder.DesktopDirectory}){
            try {
                string name=Path.Combine(Environment.GetFolderPath(folder),"DeepSeek Harness.lnk");
                if(!File.Exists(name))continue;
                dynamic shell=Activator.CreateInstance(Type.GetTypeFromProgID("WScript.Shell"));
                string candidate=shell.CreateShortcut(name).TargetPath;
                if(Valid(candidate))return candidate;
            }catch{}
        }
        foreach(var root in new[]{Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"Programs"),Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles)}){
            foreach(string name in new[]{"DeepSeek Harness","dsh"}){
                string candidate=Path.Combine(root,name,ExeName);
                if(Valid(candidate))return candidate;
            }
        }
        return null;
    }
    static string SelectApp(){
        using(var dlg=new OpenFileDialog()){
            dlg.Filter="DeepSeek Harness|DeepSeek Harness.exe";
            dlg.Title="Select your installed DeepSeek Harness.exe";
            if(dlg.ShowDialog()!=DialogResult.OK || !Valid(dlg.FileName))return null;
            Directory.CreateDirectory(Settings);
            File.WriteAllText(Path.Combine(Settings,"target.txt"),dlg.FileName);
            return dlg.FileName;
        }
    }
    static int Shortcut(bool remove,string desktop){
        string path=Path.Combine(desktop,"Furina for DeepSeek Harness.lnk");
        dynamic shell=Activator.CreateInstance(Type.GetTypeFromProgID("WScript.Shell"));
        dynamic link=shell.CreateShortcut(path);
        if(File.Exists(path) && !String.Equals((string)link.TargetPath,Application.ExecutablePath,StringComparison.OrdinalIgnoreCase)){
            MessageBox.Show("An unrelated shortcut already uses this name. No changes were made.");
            return 1;
        }
        if(remove){
            if(File.Exists(path))File.Delete(path);
        }else{
            link.TargetPath=Application.ExecutablePath;
            link.WorkingDirectory=AppDomain.CurrentDomain.BaseDirectory;
            link.IconLocation=Target+",0";
            link.Description="Furina for DeepSeek Harness";
            link.Save();
        }
        return 0;
    }
    internal const string AppId = "electron.app.DeepSeek Harness";
    [DllImport("shell32.dll",CharSet=CharSet.Unicode,ExactSpelling=true)]
    static extern int SetCurrentProcessExplicitAppUserModelID(string id);
    [DllImport("user32.dll")] static extern bool GetWindowRect(IntPtr h,out RectangleNative rect);
    [StructLayout(LayoutKind.Sequential)]
    struct RectangleNative {public int l,t,r,b;}
    [DllImport("user32.dll")] static extern bool GetWindowPlacement(IntPtr h,[In,Out]int[] placement);
    [DllImport("user32.dll")] internal static extern bool IsWindowVisible(IntPtr h);
    [DllImport("user32.dll")] static extern bool IsHungAppWindow(IntPtr h);
    internal static bool Preview;
    static bool check;
    static readonly Stopwatch session=Stopwatch.StartNew();
    [DllImport("user32.dll")] static extern bool SetProcessDPIAware();
    [DllImport("user32.dll")] internal static extern bool IsIconic(IntPtr hwnd);
    [DllImport("user32.dll")] static extern bool ShowWindowAsync(IntPtr hwnd,int command);
    [DllImport("user32.dll")] static extern bool SetForegroundWindow(IntPtr hwnd);
    [DllImport("user32.dll")] static extern bool SetWindowPos(IntPtr hwnd,IntPtr after,int x,int y,int w,int h,uint flags);
    [DllImport("user32.dll")] static extern bool AllowSetForegroundWindow(int pid);
    [DllImport("user32.dll")] internal static extern IntPtr GetForegroundWindow();
    [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr hwnd,out int id);
    internal static void Trace(string message) {
        if (!check) return;
        try {File.AppendAllText(Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"check.txt"),
          DateTime.Now.ToString("HH:mm:ss.fff")+" +"+session.ElapsedMilliseconds+" "+message+Environment.NewLine);} catch {}
    }
    internal static IntPtr Window() {
        IntPtr result=IntPtr.Zero;
        foreach(Process p in Process.GetProcessesByName("DeepSeek Harness")) {
            using(p) {
                try {
                    var h=p.MainWindowHandle;
                    if(h!=IntPtr.Zero && String.Equals(p.MainModule.FileName,Target,StringComparison.OrdinalIgnoreCase)) result=h;
                } catch {}
            }
        }
        return result;
    }
    internal static bool Running(){
        bool running=false;
        foreach(Process p in Process.GetProcessesByName("DeepSeek Harness")){
            using(p)try{
                if(String.Equals(p.MainModule.FileName,Target,StringComparison.OrdinalIgnoreCase))running=true;
            }catch{}
        }
        return running;
    }
    internal static Rectangle BoundsFor(IntPtr h,Rectangle original) {
        if(h==IntPtr.Zero)return original;
        Rectangle rect;
        if(IsIconic(h)){
            var pos=new int[11];pos[0]=44;
            if(!GetWindowPlacement(h,pos))return original;
            rect=Rectangle.FromLTRB(pos[7],pos[8],pos[9],pos[10]);
            var screen=Screen.FromRectangle(rect);
            if((pos[1]&2)!=0)return screen.WorkingArea;
            rect.Offset(screen.WorkingArea.Left-screen.Bounds.Left,screen.WorkingArea.Top-screen.Bounds.Top);
        } else {
            RectangleNative p;
            if(!GetWindowRect(h,out p))return original;
            rect=Rectangle.FromLTRB(p.l,p.t,p.r,p.b);
        }
        rect.Intersect(Screen.FromRectangle(rect).WorkingArea);
        return rect.Width<480||rect.Height<270 ? original : rect;
    }
    internal static bool VisibleWindow(IntPtr h) {
        return h!=IntPtr.Zero && IsWindowVisible(h) && !IsIconic(h) && !IsHungAppWindow(h);
    }
    internal static void ActivateTarget(IntPtr h) {
        if(h==IntPtr.Zero)return;
        int pid; GetWindowThreadProcessId(h,out pid);
        AllowSetForegroundWindow(pid);
        if(IsIconic(h))ShowWindowAsync(h,9);
        bool activated=SetForegroundWindow(h);
        // Place the non-topmost app directly beneath the topmost splash, even
        // if Windows keeps keyboard focus with a different application.
        if(!activated && VisibleWindow(h))SetWindowPos(h,IntPtr.Zero,0,0,0,0,0x0013);
        Trace("activate="+activated+" hwnd="+h+" currentForeground="+GetForegroundWindow());
    }
    internal static volatile string startError;
    static void StartApp() {
        try {
            if (Preview) return;
            IntPtr h=Window();
            if(h!=IntPtr.Zero){Trace("reuse visible app "+h);return;}
            var info=new ProcessStartInfo(Target) {
                WorkingDirectory=Path.GetDirectoryName(Target),UseShellExecute=false
            };
            using(Process p=Process.Start(info)) Trace("started app pid "+p.Id);
        } catch(Exception e) {startError=e.Message;}
    }
    [STAThread] static int Main(string[] args) {
        Preview=Array.IndexOf(args,"--preview")>=0;
        check=Array.IndexOf(args,"--check")>=0;
        SetProcessDPIAware();
        try{
            string desktop=Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory);
            if(Array.IndexOf(args,"--uninstall")>=0)return Shortcut(true,desktop);
            if(!Preview){
                Target=Array.IndexOf(args,"--choose")>=0 ? null : Locate();
                if(Target==null)Target=SelectApp();
                if(Target==null)return 1;
                if(Array.IndexOf(args,"--install")>=0)return Shortcut(false,desktop);
            }
        }catch(Exception e){MessageBox.Show(e.Message,"Furina for DeepSeek Harness");return 1;}
        int identity=SetCurrentProcessExplicitAppUserModelID(AppId);
        Trace("taskbar identity result="+identity);
        bool first;
        int workers,io;
        ThreadPool.GetMinThreads(out workers,out io);
        if(workers<6)ThreadPool.SetMinThreads(6,io);
        using(var gate=new Mutex(true,@"Local\DeepSeekHarness_Furina_7FA3889642E7"+(Preview?"Preview":""),out first)) {
            if(!first) {Trace("duplicate ignored");return 0;}
            try {
                Trace(Preview?"preview":"launch");
                Thread launch=new Thread(StartApp);
                launch.Start();
                try {
                    Application.SetUnhandledExceptionMode(UnhandledExceptionMode.ThrowException);
                    Application.EnableVisualStyles();
                    using(var splash=new Splash()) Application.Run(splash);
                } catch(Exception e) {Trace("animation fallback "+e.GetType().Name);}
                launch.Join();
                if(Preview)return 0;
                if(startError!=null) {
                    MessageBox.Show("无法打开 DeepSeek Harness。请检查安装路径。\r\n"+Target+"\r\n"+startError,"DeepSeek Harness",MessageBoxButtons.OK,MessageBoxIcon.Warning);
                    return 1;
                }
                var h=Window();
                if(h!=GetForegroundWindow())ActivateTarget(h);
                Trace("handoff hwnd="+h+" foreground="+GetForegroundWindow());
                return 0;
            } finally {gate.ReleaseMutex();}
        }
    }
}

// Check only the native accessibility structure. Do not retrieve names,
// editor contents, labels, values or screenshots of the user's workspace.
static class Workspace {
    static UIA.Condition TypeOf(UIA.ControlType type){
        return new UIA.PropertyCondition(UIA.AutomationElement.ControlTypeProperty,type);
    }
    public static bool HasEditor(IntPtr hwnd){
        try {
            if(!Launcher.VisibleWindow(hwnd))return false;
            var root=UIA.AutomationElement.FromHandle(hwnd);
            var doc=root.FindFirst(UIA.TreeScope.Descendants,TypeOf(UIA.ControlType.Document));
            if(doc==null || !doc.Current.IsEnabled || doc.Current.IsOffscreen)return false;
            var bounds=doc.Current.BoundingRectangle;
            if(bounds.IsEmpty || bounds.Width<300 || bounds.Height<200)return false;
            var edits=doc.FindAll(UIA.TreeScope.Descendants,TypeOf(UIA.ControlType.Edit));
            foreach(UIA.AutomationElement edit in edits){
                var info=edit.Current;
                if(!info.IsEnabled || !info.IsKeyboardFocusable || info.IsOffscreen)continue;
                if(Object.Equals(edit.GetCurrentPropertyValue(UIA.ValuePattern.IsReadOnlyProperty,true),true))continue;
                var r=info.BoundingRectangle;
                if(!r.IsEmpty && r.Width>=Math.Min(240,bounds.Width*.30) && r.Height>=20 &&
                   r.IntersectsWith(bounds) && doc.FindFirst(UIA.TreeScope.Descendants,TypeOf(UIA.ControlType.Button))!=null)
                    return true;
            }
        }catch(Exception e){
            Launcher.Trace("accessibility probe "+e.GetType().Name);
        }
        return false;
    }
}

sealed class Splash:Form {
    const int Count=330,LoopStart=150,FullBar=217,LookAhead=6;
    readonly Stopwatch clock=new Stopwatch();
    readonly System.Windows.Forms.Timer timer=new System.Windows.Forms.Timer();
    readonly Stream data=Assembly.GetExecutingAssembly().GetManifestResourceStream("Furina.frames");
    readonly long[] offsets=new long[Count];
    readonly int[] sizes=new int[Count];
    readonly int[] overlaySizes=new int[Count];
    sealed class Job {
        public int number;
        public Task<Bitmap> task;
    }
    readonly List<Job> queue=new List<Job>(LookAhead);
    Bitmap screenFrame;
    int lastPaint=-1,uniquePaints;
    [StructLayout(LayoutKind.Sequential)]
    struct Dib {
        public int size,width,height;
        public ushort planes,bits;
        public int compression,bytes,xres,yres,colors,important;
    }
    [DllImport("gdi32.dll")] static extern int SetStretchBltMode(IntPtr dc,int mode);
    [DllImport("gdi32.dll")] static extern int StretchDIBits(IntPtr dc,int x,int y,int w,int h,
        int sx,int sy,int sw,int sh,IntPtr pixels,ref Dib header,uint usage,uint op);
    int current=-1,drawn;
    IntPtr target;
    long nextProbe,readyAt=-1,fadeAt=-1,nextFocus,nextEditorCheck=4350,checkedAt=-1;
    long lastPaintTime,largestGap,nextAlive=10000,stableSince;
    int missing,waitingFrames;
    bool sentFocus,restored;
    Size renderSize;
    Rectangle desired;
    readonly string layoutFile=Path.Combine(Launcher.Settings,"window.bounds");
    Task<IntPtr> discovery;
    Task<bool> alive;
    Task<bool> editorCheck;
    IntPtr checkedWindow;
    int hits;
    protected override CreateParams CreateParams {
        get {
            var p=base.CreateParams;
            p.ExStyle=(p.ExStyle|0x80)&~0x40000;
            return p;
        }
    }
    [DllImport("winmm.dll")] static extern uint timeBeginPeriod(uint period);
    [DllImport("winmm.dll")] static extern uint timeEndPeriod(uint period);
    bool precise;
    Rectangle LastBounds(Rectangle fallback){
        try{
            int[] a=Array.ConvertAll(File.ReadAllText(layoutFile).Trim().Split(','),int.Parse);
            if(a.Length!=4 || a[2]<480 || a[3]<270)return fallback;
            var r=new Rectangle(a[0],a[1],a[2],a[3]);
            if(Screen.FromRectangle(r).WorkingArea.Contains(r))return r;
        }catch{}
        return fallback;
    }
    void RememberBounds(){
        if(Launcher.Preview || !Launcher.VisibleWindow(target))return;
        try{
            var r=Launcher.BoundsFor(target,Bounds);
            if(r!=Bounds)return;
            Directory.CreateDirectory(Launcher.Settings);
            string value=String.Join(",",new int[]{r.Left,r.Top,r.Width,r.Height});
            if(!File.Exists(layoutFile) || File.ReadAllText(layoutFile).Trim()!=value)
                File.WriteAllText(layoutFile,value);
        }catch{}
    }
    public Splash() {
        FormBorderStyle=FormBorderStyle.None;
        StartPosition=FormStartPosition.Manual;
        AutoScaleMode=AutoScaleMode.None;
        BackColor=Color.FromArgb(1,5,14);
        Text="DeepSeek Harness · 芙宁娜";
        ShowInTaskbar=false;
        TopMost=true;
        KeyPreview=true;
        DoubleBuffered=true;
        var area=Screen.FromPoint(Cursor.Position).WorkingArea;
        int k=Math.Max(1,Math.Min(80,Math.Min(area.Width*60/1600,area.Height*68/900)));
        var fallback=new Rectangle(area.Left+(area.Width-16*k)/2,area.Top+(area.Height-9*k)/2,16*k,9*k);
        if(!Launcher.Preview)target=Launcher.Window();
        Bounds=Launcher.BoundsFor(target,LastBounds(fallback));
        desired=Bounds;
        renderSize=ClientSize;
        if(data==null)throw new InvalidDataException();
        var reader=new BinaryReader(data);
        for(int i=0;i<Count;i++) {
            int n=reader.ReadInt32();
            int o=reader.ReadInt32();
            if(n<32 || n>3000000 || o<32 || o>1000000 || n+o>data.Length-data.Position)throw new InvalidDataException();
            offsets[i]=data.Position;sizes[i]=n;overlaySizes[i]=o;
            data.Seek(n+o,SeekOrigin.Current);
        }
        screenFrame=Render(0,renderSize);
        current=0;
        Schedule(0);
        timer.Interval=8;
        timer.Tick+=Tick;
    }
    static void Drop(Job pending){
        pending.task.ContinueWith(t=>{
            if(t.Status==TaskStatus.RanToCompletion)t.Result.Dispose();
            else if(t.IsFaulted)Launcher.Trace(t.Exception.GetBaseException().Message);
        },TaskContinuationOptions.ExecuteSynchronously);
    }
    static int Background(int number){
        return number<Count?number:LoopStart+(number-LoopStart)%(Count-LoopStart);
    }
    void Schedule(int now){
        int last=queue.Count==0?current:queue[queue.Count-1].number;
        while(queue.Count<LookAhead && last<now+LookAhead){
            int id=Math.Max(last+1,now);
            Size size=renderSize;
            queue.Add(new Job{number=id,task=Task.Run(()=>Render(id,size))});
            last=id;
        }
    }
    void Present(int number){
        if(number<=current)return;
        int selected=-1;
        for(int i=0;i<queue.Count && queue[i].number<=number;i++)
            if(queue[i].task.IsCompleted)selected=i;
        if(selected<0)return;
        Job job=queue[selected];
        var next=job.task.GetAwaiter().GetResult();
        for(int i=0;i<selected;i++)Drop(queue[i]);
        queue.RemoveRange(0,selected+1);
        screenFrame.Dispose();
        screenFrame=next;
        current=job.number;
        if(Bounds!=desired && screenFrame.Size==desired.Size){
            Bounds=desired;
            Launcher.Trace("new size presented "+Bounds+" timeline="+current);
        }
        Schedule(number);
        Invalidate();
        Update();
    }
    Bitmap Render(int number,Size size){
        int i=Background(number),hud=Math.Min(number,FullBar);
        int total=sizes[i]+overlaySizes[hud];
        var buffer=new byte[total];
        using(var source=Assembly.GetExecutingAssembly().GetManifestResourceStream("Furina.frames")){
            source.Position=offsets[i];
            ReadExactly(source,buffer,0,sizes[i]);
            if(i!=hud)source.Position=offsets[hud]+sizes[hud];
            ReadExactly(source,buffer,sizes[i],overlaySizes[hud]);
        }
        using(var memory=new MemoryStream(buffer,0,sizes[i],false))
        using(var picture=(Bitmap)Image.FromStream(memory,false,false))
        using(var overlayStream=new MemoryStream(buffer,sizes[i],overlaySizes[hud],false))
        using(var overlay=(Bitmap)Image.FromStream(overlayStream,false,false)){
            var result=new Bitmap(size.Width,size.Height,PixelFormat.Format32bppRgb);
            try{
                using(var g=Graphics.FromImage(result))
                    Compose(g,size,picture,overlay);
                return result;
            }catch{result.Dispose();throw;}
        }
    }
    static void ReadExactly(Stream source,byte[] buffer,int start,int length){
        while(length>0){
            int n=source.Read(buffer,start,length);
            if(n==0)throw new EndOfStreamException();
            start+=n;length-=n;
        }
    }
    protected override void OnShown(EventArgs e){
        base.OnShown(e);
        Launcher.Trace("shown "+Bounds+" hwnd="+Handle);
        precise=timeBeginPeriod(1)==0;
        clock.Start();timer.Start();
    }
    void CheckWorkspace(long ms){
        if(editorCheck!=null && editorCheck.IsCompleted){
            bool ok=editorCheck.Status==TaskStatus.RanToCompletion && editorCheck.Result
                && checkedWindow==target && Launcher.VisibleWindow(target);
            editorCheck=null;
            if(ok){
                if(readyAt<0){
                    readyAt=ms;
                    Launcher.Trace("visible enabled editor found hwnd="+target);
                }
                hits++;
                checkedAt=ms;
            }else{
                if(readyAt>=0)Launcher.Trace("editor no longer ready");
                readyAt=-1;hits=0;
            }
        }
        if(editorCheck==null && ms>=nextEditorCheck && Launcher.VisibleWindow(target)){
            IntPtr h=target;
            checkedWindow=h;
            nextEditorCheck=ms+725;
            editorCheck=Task.Run(()=>Workspace.HasEditor(h));
        }
    }
    bool PageReady(long ms){
        return hits>=3 && readyAt>=0 && ms-readyAt>=1200 && ms-checkedAt<1300
            && Launcher.VisibleWindow(target) && Bounds==desired && ms-stableSince>=400;
    }
    void TrackWindow(long ms){
        nextProbe=ms+125;
        if(!Launcher.IsWindowVisible(target)){
            if(target!=IntPtr.Zero){
                readyAt=-1;hits=0;sentFocus=false;restored=false;
                target=IntPtr.Zero;
            }
            if(discovery==null)discovery=Task.Run(()=>Launcher.Window());
            if(!discovery.IsCompleted)return;
            if(discovery.Status==TaskStatus.RanToCompletion)target=discovery.Result;
            discovery=null;
            if(target==IntPtr.Zero)return;
        }
        var rect=Launcher.BoundsFor(target,Bounds);
        if(desired!=rect){
            desired=rect;stableSince=ms;
            Launcher.Trace("observed bounds="+rect);
        }
        // Keep playing the old queue while new frames are prepared off-thread.
        if(ms-stableSince>=150 && renderSize!=desired.Size){
            renderSize=desired.Size;
            Launcher.Trace("preparing size "+renderSize);
        }
        if(!restored && ms>=120){
            restored=true;
            if(Launcher.IsIconic(target)){
                Launcher.Trace("early restore behind splash");
                Launcher.ActivateTarget(target);
            }
        }
        if(!sentFocus && Launcher.GetForegroundWindow()==target)Activate();
    }
    void Tick(object sender,EventArgs e){
        long ms=clock.ElapsedMilliseconds;
        if(Launcher.Preview){
            if(ms>=14000){Close();return;}
        }else{
            if(Launcher.startError!=null){Close();return;}
            if(ms>=nextProbe)TrackWindow(ms);
            CheckWorkspace(ms);
            if(ms>=nextAlive && !Launcher.IsWindowVisible(target)){
                if(alive==null)alive=Task.Run(()=>Launcher.Running());
                if(alive.IsCompleted){
                    missing=alive.Status==TaskStatus.RanToCompletion && !alive.Result?missing+1:0;
                    alive=null;nextAlive=ms+1500;
                    if(missing>=2){Launcher.Trace("DSH exited");Close();return;}
                }
            }else if(Launcher.IsWindowVisible(target))missing=0;
            bool ready=PageReady(ms);
            if(!ready && fadeAt>=0){
                fadeAt=-1;Opacity=1;sentFocus=false;
                Launcher.Trace("workspace changed, keep playing");
            }
            if(ready && ms>=7270 && ms>=nextFocus && (!sentFocus || Launcher.GetForegroundWindow()!=target)){
                Launcher.ActivateTarget(target);
                nextFocus=ms+350;
                sentFocus=true;
            }
            if(fadeAt<0 && ms>=7740 && ready && sentFocus && current>=FullBar &&
                (Launcher.GetForegroundWindow()==target || ms>=7980)){
                fadeAt=ms;
                Launcher.Trace("reveal hwnd="+target+" foreground="+Launcher.GetForegroundWindow()+" frame="+current+" editorHits="+hits);
            }
            if(fadeAt>=0){
                double u=(ms-fadeAt)/260.0;
                if(u>=1){Close();return;}
                Opacity=1-u*u*(3-2*u);
            }
        }
        Present((int)(ms*30/1000));
    }
    static Rectangle Artwork(Size size) {
        double scale=Math.Max(size.Width/1672.0,size.Height/940.0);
        int w=Math.Max(size.Width,(int)Math.Round(1672*scale));
        int h=Math.Max(size.Height,(int)Math.Round(940*scale));
        double crop=w-size.Width;
        // Favour the whale on ordinary displays. Keep the face in view on narrow ones.
        double left=Math.Max(.17*crop,crop-229*scale);
        if(size.Width<1.04*size.Height)left=1185*scale-.5*size.Width;
        return new Rectangle(-(int)Math.Round(Math.Min(crop,Math.Max(0,left))),
            -(int)Math.Round((h-size.Height)*.46),w,h);
    }
    static void DrawTitle(Graphics g,Size size,Rectangle art,Bitmap ui){
        double scale=art.Width/1672.0;
        int margin=(int)Math.Round(size.Width*.045);
        double right=art.X+665*scale;
        bool narrow=right<size.Width*.285;
        double s=Math.Min(size.Width/1672.0,size.Height/940.0);
        if(narrow) {
            s=Math.Min(size.Width*.68/644.0,s*1.65);
            var bottom=new Rectangle(0,(int)(size.Height*.58),size.Width,size.Height);
            using(var shade=new LinearGradientBrush(bottom,Color.Transparent,Color.FromArgb(248,0,10,30),90f)){
                shade.InterpolationColors=new ColorBlend {Positions=new float[]{0,.4f,1},Colors=new Color[]{Color.Transparent,Color.FromArgb(222,0,11,26),Color.FromArgb(240,0,8,20)}};
                g.FillRectangle(shade,bottom);
            }
        } else s=Math.Min(s,(right-margin)/585.0);
        int x=(int)Math.Round(margin-37*s);
        int y=(int)Math.Round(narrow ? size.Height*.94-282*s : size.Height*.55-120*s);
        var rect=new Rectangle(x,y,Math.Max(1,(int)Math.Round(644*s)),Math.Max(1,(int)Math.Round(282*s)));
        g.InterpolationMode=InterpolationMode.HighQualityBicubic;
        g.PixelOffsetMode=PixelOffsetMode.Half;
        g.DrawImage(ui,rect,0,0,ui.Width,ui.Height,GraphicsUnit.Pixel);
    }
    static void Compose(Graphics g,Size size,Bitmap picture,Bitmap overlay){
        var dest=Artwork(size);
        var pixels=picture.LockBits(new Rectangle(0,0,picture.Width,picture.Height),ImageLockMode.ReadOnly,PixelFormat.Format24bppRgb);
        int copied=0;
        try{
            if(pixels.Stride>0){
                var header=new Dib {size=40,width=pixels.Width,height=-pixels.Height,planes=1,bits=24};
                var dc=g.GetHdc();
                try{
                    int old=SetStretchBltMode(dc,4);
                    copied=StretchDIBits(dc,dest.X,dest.Y,dest.Width,dest.Height,0,0,pixels.Width,pixels.Height,
                                        pixels.Scan0,ref header,0,0x00CC0020);
                    SetStretchBltMode(dc,old);
                }finally{g.ReleaseHdc(dc);}
            }
        }finally{picture.UnlockBits(pixels);}
        if(copied==0 || copied==-1)g.DrawImage(picture,dest);
        DrawTitle(g,size,dest,overlay);
    }
    protected override void OnPaint(PaintEventArgs e){
        if(screenFrame==null || ClientSize.Width<1 || ClientSize.Height<1)return;
        if(drawn==0)Launcher.Trace("native 1672x940 dest="+Artwork(ClientSize)+" client="+ClientSize);
        e.Graphics.CompositingMode=CompositingMode.SourceCopy;
        if(screenFrame.Size==ClientSize)e.Graphics.DrawImageUnscaled(screenFrame,0,0);
        else e.Graphics.DrawImage(screenFrame,ClientRectangle);
        if(!Launcher.Preview && clock.ElapsedMilliseconds>=13000 && fadeAt<0){
            e.Graphics.CompositingMode=CompositingMode.SourceOver;
            float fontSize=Math.Max(13,Math.Min(20,ClientSize.Width/88f));
            using(var font=new Font("Microsoft YaHei UI",fontSize,GraphicsUnit.Pixel))
            using(var textBrush=new SolidBrush(Color.FromArgb(229,201,238,255)))
            using(var bg=new SolidBrush(Color.FromArgb(180,0,14,30))){
                int x=(int)(ClientSize.Width*.045),y=(int)(ClientSize.Height*.90);
                string message="正在等待 DSH 工作区    Esc 直接进入";
                e.Graphics.FillRectangle(bg,x-6,y-3,fontSize*18,fontSize*1.9f);
                e.Graphics.DrawString(message,font,textBrush,x,y);
            }
        }
        if(lastPaint!=current){
            long now=clock.ElapsedMilliseconds;
            if(lastPaint>=0)largestGap=Math.Max(largestGap,now-lastPaintTime);
            lastPaintTime=now;
            if(current>FullBar)waitingFrames++;
            if(current/30!=lastPaint/30)Launcher.Trace("second="+(current/30)+" bg="+Background(current)+" bar="+Math.Min(FullBar,current)+" rendered="+uniquePaints+" maxGap="+largestGap);
            uniquePaints++;lastPaint=current;
        }
        drawn++;
    }
    protected override void OnMouseDown(MouseEventArgs e){
        base.OnMouseDown(e);
        Launcher.Trace("mouse "+e.Button+" playback continues frame="+current);
    }
    protected override bool ProcessCmdKey(ref Message m,Keys key){
        if(key==Keys.Escape){Launcher.Trace("Esc skip");Close();return true;}
        return base.ProcessCmdKey(ref m,key);
    }
    protected override void OnFormClosed(FormClosedEventArgs e){
        RememberBounds();
        Launcher.Trace("closed animatedAfterFull="+waitingFrames+" maxGap="+largestGap+" frame="+current+" paints="+drawn+" unique="+uniquePaints+" elapsed="+clock.ElapsedMilliseconds);
        base.OnFormClosed(e);
    }
    protected override void OnFormClosing(FormClosingEventArgs e){
        if(!Launcher.Preview && !sentFocus && e.CloseReason==CloseReason.UserClosing){
            if(!Launcher.IsWindowVisible(target))target=Launcher.Window();
            Launcher.ActivateTarget(target);
        }
        base.OnFormClosing(e);
    }
    protected override void Dispose(bool disposing){
        if(disposing){
            timer.Dispose();
            if(precise){timeEndPeriod(1);precise=false;}
            foreach(var job in queue)Drop(job);
            queue.Clear();
            if(screenFrame!=null){screenFrame.Dispose();screenFrame=null;}
            if(data!=null)data.Dispose();
        }
        base.Dispose(disposing);
    }
}
