using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Windows.Automation;

internal static class Workspace {
    delegate bool WindowCallback(IntPtr h,IntPtr data);
    [DllImport("user32.dll")] static extern bool EnumWindows(WindowCallback cb,IntPtr data);
    [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr h,out int id);
    [DllImport("user32.dll")] static extern int GetWindowLong(IntPtr h,int index);
    [DllImport("user32.dll")] static extern bool IsWindowVisible(IntPtr h);
    [DllImport("user32.dll")] static extern bool IsIconic(IntPtr h);
    [DllImport("user32.dll")] static extern IntPtr GetWindow(IntPtr h,int cmd);
    [DllImport("user32.dll")] static extern bool GetClientRect(IntPtr h,out Rect box);
    [StructLayout(LayoutKind.Sequential)] struct Rect {public int x,y,w,h;}

    internal static bool IsClientPath(string path,bool includeWorker){
        return !string.IsNullOrEmpty(path) &&
            path.IndexOf(@"\OpenAI.Codex_",StringComparison.OrdinalIgnoreCase)>=0 &&
            (path.EndsWith(@"\app\ChatGPT.exe",StringComparison.OrdinalIgnoreCase) ||
             path.EndsWith(@"\app\Codex.exe",StringComparison.OrdinalIgnoreCase) ||
             (includeWorker && path.EndsWith(@"\app\resources\codex.exe",StringComparison.OrdinalIgnoreCase)));
    }
    // A tray-only client or an active app worker may have no top-level window.
    internal static bool IsRunning(){
        int session;
        using(var self=Process.GetCurrentProcess())session=self.SessionId;
        foreach(string name in new[]{"ChatGPT","Codex"}){
            var processes=Process.GetProcessesByName(name);
            try{
                foreach(var p in processes){
                    try{
                        if(p.SessionId==session && IsClientPath(p.MainModule.FileName,true) && !p.HasExited)
                            return true;
                    }catch(System.ComponentModel.Win32Exception){}catch(InvalidOperationException){}
                }
            }finally{foreach(var p in processes)p.Dispose();}
        }
        return false;
    }
    internal static bool IsClient(IntPtr h){
        int id;
        if(h==IntPtr.Zero||GetWindowThreadProcessId(h,out id)==0)return false;
        try{
            using(var proc=Process.GetProcessById(id)){
                string name=proc.ProcessName;
                if(!name.Equals("ChatGPT",StringComparison.OrdinalIgnoreCase)&&!name.Equals("Codex",StringComparison.OrdinalIgnoreCase))return false;
                return IsClientPath(proc.MainModule.FileName,false);
            }
        }catch(ArgumentException){return false;}catch(InvalidOperationException){return false;}catch(System.ComponentModel.Win32Exception){return false;}
    }
    internal static IntPtr Find(){
        var ids=new HashSet<int>();
        foreach(string name in new[]{"ChatGPT","Codex"})
            foreach(Process p in Process.GetProcessesByName(name))using(p){
                try{
                    if(p.MainWindowHandle==IntPtr.Zero)continue;
                    if(IsClientPath(p.MainModule.FileName,false))ids.Add(p.Id);
                }catch(System.ComponentModel.Win32Exception){}catch(InvalidOperationException){}
            }
        if(ids.Count==0)return IntPtr.Zero;
        IntPtr result=IntPtr.Zero;
        long highest=-1;
        EnumWindows(delegate(IntPtr h,IntPtr unused){
            int id;GetWindowThreadProcessId(h,out id);
            if(!ids.Contains(id)||!IsWindowVisible(h)||GetWindow(h,4)!=IntPtr.Zero)return true;
            int flags=GetWindowLong(h,-20);
            if((flags & (0x80|0x08000000))!=0)return true; // skip tool windows and nonactivating overlays
            Rect size;
            if(!GetClientRect(h,out size))return true;
            if(!IsIconic(h)&&(size.w<300||size.h<180))return true;
            long score=(IsIconic(h)?0:100000000L)+((flags&0x40000)!=0?200000000L:0)+(long)size.w*size.h;
            if(score>highest){highest=score;result=h;}
            return true;
        },IntPtr.Zero);
        return result;
    }
    static Condition Available(ControlType kind){
        return new AndCondition(new PropertyCondition(AutomationElement.ControlTypeProperty,kind),
            new PropertyCondition(AutomationElement.IsOffscreenProperty,false),
            new PropertyCondition(AutomationElement.IsEnabledProperty,true));
    }
    // Read only control capabilities. Never request the user's text or the document contents.
    internal static int controlCount;
    internal static Painted.Stats stats;
    static Rectangle Bounds(AutomationElement.AutomationElementInformation item){
        var r=item.BoundingRectangle;
        return r.IsEmpty?Rectangle.Empty:Rectangle.FromLTRB((int)r.Left,(int)r.Top,(int)r.Right,(int)r.Bottom);
    }
    internal static bool Interactive(IntPtr hwnd){
        stats=new Painted.Stats();controlCount=0;
        var root=AutomationElement.FromHandle(hwnd);
        if(root==null||!root.Current.IsEnabled)return false;
        var edits=root.FindAll(TreeScope.Descendants,new AndCondition(Available(ControlType.Edit),
            new PropertyCondition(AutomationElement.IsKeyboardFocusableProperty,true)));
        foreach(AutomationElement el in edits){
            var info=el.Current;
            if(info.ClassName==null||info.ClassName.IndexOf("ProseMirror",StringComparison.OrdinalIgnoreCase)<0)continue;
            if(info.BoundingRectangle.Width<110||info.BoundingRectangle.Height<10)continue;
            var editor=Bounds(info);
            var content=Bounds(root.Current);
            var nearby=new List<Rectangle>();
            var candidates=root.FindAll(TreeScope.Descendants,Available(ControlType.Button));
            foreach(AutomationElement button in candidates){
                var r=Bounds(button.Current);
                if(r.Width<10||r.Height<10||r.Width>content.Width*.45||r.Height>content.Height*.18)continue;
                if(r.Top<content.Top+50||r.Bottom<editor.Top-110||r.Top>editor.Bottom+140)continue;
                if(r.Right<editor.Left-120||r.Left>editor.Right+120)continue;
                if(nearby.Contains(r))continue;
                nearby.Add(r);
            }
            controlCount=nearby.Count;
            stats=Painted.Check(hwnd,editor,nearby.ToArray());
            return stats.Passed;
        }
        return false;
    }
}


