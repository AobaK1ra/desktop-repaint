using System;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Forms;
using System.Diagnostics;

// Windows 10 desktop hover repaint helper. No hooks or injection. Optional per-user Startup shortcut.
internal static class DesktopRepaint
{
    [StructLayout(LayoutKind.Sequential)] struct PointXY { public int X, Y; }
    [StructLayout(LayoutKind.Sequential)] struct Rect { public int Left, Top, Right, Bottom; }
    [DllImport("user32.dll", CharSet=CharSet.Unicode)] static extern IntPtr FindWindowEx(IntPtr parent, IntPtr after, string kind, string title);
    [DllImport("user32.dll")] static extern IntPtr GetShellWindow();
    [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr h, out uint pid);
    [DllImport("user32.dll")] static extern bool GetCursorPos(out PointXY p);
    [DllImport("user32.dll")] static extern IntPtr WindowFromPoint(PointXY p);
    [DllImport("user32.dll")] static extern bool IsWindow(IntPtr h);
    [DllImport("user32.dll")] static extern bool IsWindowVisible(IntPtr h);
    [DllImport("user32.dll")] static extern bool IsHungAppWindow(IntPtr h);
    [DllImport("user32.dll")] static extern bool GetUpdateRect(IntPtr h, out Rect r, bool erase);
    [DllImport("user32.dll")] static extern bool UpdateWindow(IntPtr h);
    [DllImport("user32.dll")] static extern short GetAsyncKeyState(int key);
    [DllImport("user32.dll")] static extern bool SetProcessDPIAware();
    [DllImport("kernel32.dll", CharSet=CharSet.Unicode)] static extern IntPtr CreateWaitableTimerEx(IntPtr attrs,string name,uint flags,uint access);
    [DllImport("kernel32.dll")] static extern bool SetWaitableTimer(IntPtr timer,ref long due,int repeat,IntPtr callback,IntPtr arg,bool resume);
    [DllImport("kernel32.dll")] static extern uint WaitForSingleObject(IntPtr h,uint ms);
    [DllImport("kernel32.dll")] static extern bool CloseHandle(IntPtr h);
    static volatile bool enabled = true, quitting = false, found = false;
    static int count;
    static IntPtr FindDesktop()
    {
        uint shellId;
        IntPtr shell=GetShellWindow();
        if(shell==IntPtr.Zero || GetWindowThreadProcessId(shell,out shellId)==0) return IntPtr.Zero;
        foreach(string kind in new string[]{"Progman","WorkerW"})
        {
            IntPtr parent=IntPtr.Zero;
            while((parent=FindWindowEx(IntPtr.Zero,parent,kind,null))!=IntPtr.Zero)
            {
                IntPtr view=FindWindowEx(parent,IntPtr.Zero,"SHELLDLL_DefView",null);
                if(view==IntPtr.Zero) continue;
                IntPtr list=FindWindowEx(view,IntPtr.Zero,"SysListView32",null);
                uint pid;
                if(list!=IntPtr.Zero && GetWindowThreadProcessId(list,out pid)!=0 && pid==shellId) return list;
            }
        }
        return IntPtr.Zero;
    }
    static void SleepFor(IntPtr timer,int ms)
    {
        long due=-10000L*ms;
        if(timer!=IntPtr.Zero && SetWaitableTimer(timer,ref due,0,IntPtr.Zero,IntPtr.Zero,false))
            WaitForSingleObject(timer,(uint)(ms+80));
        else Thread.Sleep(ms);
    }
    static void Run()
    {
        // A private waitable timer avoids changing the system timer resolution.
        IntPtr timer=CreateWaitableTimerEx(IntPtr.Zero,null,2,0x100002);
        Stopwatch clock=Stopwatch.StartNew();
        IntPtr h=IntPtr.Zero;
        PointXY last=new PointXY();
        long lastMotion=-500, checkAt=0, lastDraw=-20;
        try
        {
            while(!quitting)
            {
                if(!enabled){Thread.Sleep(100);continue;}
                long now=clock.ElapsedMilliseconds;
                if(now>=checkAt || h==IntPtr.Zero || !IsWindow(h))
                {
                    h=FindDesktop(); checkAt=now+2500; found=h!=IntPtr.Zero;
                    if(!found){Thread.Sleep(500);continue;}
                }
                PointXY p;
                if(!GetCursorPos(out p)){Thread.Sleep(80);continue;}
                if(p.X!=last.X || p.Y!=last.Y) {last=p;lastMotion=now;}
                if(now-lastMotion>70) {SleepFor(timer,14);continue;}
                Rect dirty;
                if(now-lastDraw>=4 && GetUpdateRect(h,out dirty,false) && IsWindowVisible(h)
                     && GetAsyncKeyState(1)>=0 && GetAsyncKeyState(2)>=0 && GetAsyncKeyState(4)>=0
                     && WindowFromPoint(p)==h && !IsHungAppWindow(h) && enabled && !quitting)
                {
                    // Only flush the area Explorer has already marked for painting.
                    if(UpdateWindow(h)) Interlocked.Increment(ref count);
                    lastDraw=clock.ElapsedMilliseconds;
                }
                SleepFor(timer,3);
            }
        }
        finally {if(timer!=IntPtr.Zero)CloseHandle(timer);}
    }
    const string AppName="桌面图标重绘";
    const string Session=@"Local\DesktopHoverRepaint_4C156D69";
    static string LinkPath { get {return System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Startup),AppName+".lnk");} }
    static bool AutoStart(bool? change)
    {
        string path=LinkPath;
        if(!System.IO.File.Exists(path) && change!=true)return false;
        dynamic shell=Activator.CreateInstance(Type.GetTypeFromProgID("WScript.Shell"));
        dynamic link=shell.CreateShortcut(path);
        if(System.IO.File.Exists(path) && !String.Equals((string)link.TargetPath, Application.ExecutablePath,StringComparison.OrdinalIgnoreCase))
        {
            if(change.HasValue)throw new InvalidOperationException("启动文件夹中有同名快捷方式，已保留原文件。");
            return false;
        }
        if(change==false){System.IO.File.Delete(path);return false;}
        if(change==true)
        {
            link.TargetPath=Application.ExecutablePath;
            link.WorkingDirectory=System.IO.Path.GetDirectoryName(Application.ExecutablePath);
            link.Description="登录后在托盘运行桌面图标重绘，可随时退出。";
            link.Save();
        }
        return System.IO.File.Exists(path);
    }
    static Icon MakeIcon()
    {
        using(Bitmap b=new Bitmap(32,32))
        using(Graphics g=Graphics.FromImage(b))
        {
            g.SmoothingMode=System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
            g.Clear(Color.Transparent);
            using(Brush blue=new SolidBrush(Color.FromArgb(20,113,212)))g.FillEllipse(blue,0,0,32,32);
            g.FillRectangle(Brushes.White,7,7,8,8);g.FillRectangle(Brushes.White,17,7,8,8);
            g.FillRectangle(Brushes.White,7,17,8,8);
            g.FillPolygon(Brushes.Aquamarine,new Point[]{new Point(17,16),new Point(27,21),new Point(22,22),new Point(19,27)});
            IntPtr ptr=b.GetHicon();
            try{using(Icon tmp=Icon.FromHandle(ptr))return (Icon)tmp.Clone();}finally{DestroyIcon(ptr);}
        }
    }
    [DllImport("user32.dll")] static extern bool DestroyIcon(IntPtr h);
    static string State()
    {
        return !enabled?"已暂停":found?"运行中 · 已请求重绘 "+count+" 次":"等待桌面加载";
    }
    static int Tray()
    {
        bool first;
        using(Mutex single=new Mutex(true,Session,out first))
        using(EventWaitHandle exit=new EventWaitHandle(false,EventResetMode.ManualReset,Session+"_Exit"))
        using(EventWaitHandle ready=new EventWaitHandle(false,EventResetMode.ManualReset,Session+"_Ready"))
        using(Icon ico=MakeIcon())
        using(NotifyIcon tray=new NotifyIcon())
        using(ContextMenuStrip menu=new ContextMenuStrip())
        using(System.Windows.Forms.Timer tick=new System.Windows.Forms.Timer())
        {
            if(!first)return 0;
            ToolStripMenuItem status=new ToolStripMenuItem(AppName){Enabled=false};
            ToolStripMenuItem pause=new ToolStripMenuItem("暂停重绘");
            ToolStripMenuItem auto=new ToolStripMenuItem("登录时启动");
            ToolStripMenuItem close=new ToolStripMenuItem("退出本次运行");
            menu.Items.AddRange(new ToolStripItem[]{status,new ToolStripSeparator(),pause,auto,new ToolStripSeparator(),close});
            Action refresh=delegate{
                status.Text=State();
                pause.Text=enabled?"暂停重绘":"继续重绘";
                tray.Text=AppName+" · "+State();
            };
            auto.Click+=delegate{
                try{auto.Checked=AutoStart(!auto.Checked);}
                catch(Exception e){MessageBox.Show(e.Message,AppName);}
            };
            menu.Opening+=delegate{
                refresh();
                try{auto.Checked=AutoStart(null); auto.Enabled=true;}catch{auto.Enabled=false;}
            };
            pause.Click+=delegate{enabled=!enabled;refresh();};
            close.Click+=delegate{quitting=true;Application.ExitThread();};
            tray.DoubleClick+=delegate{enabled=!enabled;refresh();};
            tray.Icon=ico;tray.ContextMenuStrip=menu;refresh();tray.Visible=true;
            Thread worker=new Thread(Run){IsBackground=true,Name="Desktop paint"};
            worker.Start();
            tick.Interval=600;
            tick.Tick+=delegate{
                if(exit.WaitOne(0)){quitting=true;Application.ExitThread();return;}
                if(found)ready.Set();else ready.Reset();
                string text=AppName+" · "+State();
                if(tray.Text!=text)tray.Text=text;
            };
            tick.Start();
            try{Application.Run();}
            finally{quitting=true;tray.Visible=false;tick.Stop();worker.Join(650);}
            return 0;
        }
    }
    // The launcher sleeps until the tray process exits. A normal exit always ends the session.
    static int Supervise()
    {
        bool first;
        using(Mutex session=new Mutex(true,Session+"_Launcher",out first))
        {
            if(!first){MessageBox.Show("已在运行。请在任务栏右侧找到蓝色图标，右键可管理，双击可暂停或继续。",AppName);return 0;}
            int failures=0;
            while(true)
            {
                var info=new ProcessStartInfo(Application.ExecutablePath,"--tray"){UseShellExecute=false};
                Stopwatch lifetime=Stopwatch.StartNew();
                using(Process child=Process.Start(info))
                {
                    child.WaitForExit();
                    if(child.ExitCode==0 || Environment.HasShutdownStarted)return 0;
                }
                if(lifetime.Elapsed.TotalMinutes>=5)failures=0;
                if(++failures>5) {MessageBox.Show("连续多次异常退出，已停止重试。可稍后手动重新打开。",AppName);return 1;}
                Thread.Sleep(3000);
            }
        }
    }
    [STAThread] static int Main(string[] args)
    {
        SetProcessDPIAware();
        Application.EnableVisualStyles();
        string cmd=args.Length==0?"":args[0];
        if(cmd=="--tray")return Tray();
        if(cmd=="--exit" || cmd=="--status")
        {
            EventWaitHandle signal;
            if(!EventWaitHandle.TryOpenExisting(Session+(cmd=="--exit"?"_Exit":"_Ready"),out signal))return 2;
            using(signal){if(cmd=="--exit"){signal.Set();return 0;}return signal.WaitOne(0)?0:3;}
        }
        if(cmd=="--enable-autostart" || cmd=="--disable-autostart")
        {
            bool desired=cmd=="--enable-autostart";
            try{return AutoStart(desired)==desired?0:1;}catch{return 1;}
        }
        return Supervise();
    }
}
