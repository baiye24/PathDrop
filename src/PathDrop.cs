using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Threading;
using Forms = System.Windows.Forms;

[assembly: AssemblyTitle("PathDrop · 拖入路径")]
[assembly: AssemblyProduct("PathDrop")]
[assembly: AssemblyDescription("将本地拖放转换为只含文件名和路径的文字引用。")]
[assembly: AssemblyVersion("2.4.1.0")]

internal static class Win
{
    [StructLayout(LayoutKind.Sequential)]
    internal struct Pt {
        public int X,Y;
        public Pt(int x,int y) { X=x; Y=y; }
        public Point AsPoint { get { return new Point(X,Y); } }
    }
    [StructLayout(LayoutKind.Sequential)]
    internal struct Box { public int L,T,R,B; }
    internal delegate bool EnumFn(IntPtr window, IntPtr arg);
    [DllImport("user32.dll")] internal static extern bool EnumWindows(EnumFn cb, IntPtr arg);
    [DllImport("user32.dll")] internal static extern bool IsWindow(IntPtr h);
    [DllImport("kernel32.dll")] private static extern IntPtr OpenProcess(uint access,bool inherit,int id);
    [DllImport("kernel32.dll",CharSet=CharSet.Unicode)] private static extern bool QueryFullProcessImageName(IntPtr process,uint flags,StringBuilder fileName,ref int length);
    [DllImport("kernel32.dll")] private static extern bool CloseHandle(IntPtr handle);
    [DllImport("user32.dll")] internal static extern bool IsWindowVisible(IntPtr h);
    [DllImport("user32.dll")] internal static extern bool IsIconic(IntPtr h);
    [DllImport("user32.dll")] internal static extern bool IsWindowEnabled(IntPtr h);
    [DllImport("user32.dll")] internal static extern IntPtr GetWindow(IntPtr h, uint cmd);
    [DllImport("user32.dll")] internal static extern IntPtr GetForegroundWindow();
    [DllImport("user32.dll")] internal static extern bool SetForegroundWindow(IntPtr h);
    [DllImport("user32.dll")] internal static extern IntPtr GetAncestor(IntPtr h, uint flags);
    [DllImport("user32.dll")] internal static extern bool GetCursorPos(out Pt point);
    [DllImport("user32.dll")] internal static extern IntPtr WindowFromPoint(Pt point);
    [DllImport("user32.dll")] internal static extern short GetAsyncKeyState(int key);
    [DllImport("user32.dll")] internal static extern bool GetWindowRect(IntPtr h, out Box box);
    [DllImport("user32.dll")] internal static extern bool GetClientRect(IntPtr h, out Box box);
    [DllImport("user32.dll")] internal static extern bool ClientToScreen(IntPtr h, ref Pt point);
    [DllImport("user32.dll")] internal static extern bool ScreenToClient(IntPtr h, ref Pt point);
    [DllImport("user32.dll")] internal static extern bool PostMessage(IntPtr hwnd, uint msg, IntPtr wParam, IntPtr lParam);
    [DllImport("kernel32.dll")] internal static extern uint GetCurrentThreadId();
    [StructLayout(LayoutKind.Sequential)]
    internal struct GuiInfo {
        public int size,flags;
        public IntPtr active,focus,capture,menu,move,caret;
        public Box caretBox;
    }
    [DllImport("user32.dll")] internal static extern bool GetGUIThreadInfo(uint id, ref GuiInfo value);
    [DllImport("user32.dll")] internal static extern bool SetWindowPos(IntPtr h, IntPtr after, int x, int y, int w, int height, uint flags);
    [DllImport("user32.dll")] internal static extern int GetWindowLong(IntPtr h, int index);
    [DllImport("user32.dll")] internal static extern int SetWindowLong(IntPtr h, int index, int value);
    [DllImport("user32.dll",CharSet=CharSet.Unicode)] internal static extern int GetClassName(IntPtr h,StringBuilder name,int n);
    [DllImport("user32.dll")] internal static extern uint GetWindowThreadProcessId(IntPtr h, out int pid);
    [DllImport("user32.dll")] internal static extern uint GetDpiForWindow(IntPtr h);
    [DllImport("dwmapi.dll")] internal static extern int DwmGetWindowAttribute(IntPtr h, int attr, out int value, int cb);
    [DllImport("user32.dll",SetLastError=true)] internal static extern uint SendInput(uint n, Input[] data,int size);
    // x64 INPUT: union begins at offset 8; MOUSEINPUT is the largest member.
    [StructLayout(LayoutKind.Explicit,Size=40)]
    internal struct Input {
        [FieldOffset(0)] public uint type;
        [FieldOffset(10)] public ushort scan;
        [FieldOffset(12)] public uint keyFlags;
        [FieldOffset(20)] public uint mouseFlags;
    }
    internal static bool Down(int key) { return GetAsyncKeyState(key)<0; }
    internal static IntPtr At(Pt p) { return GetAncestor(WindowFromPoint(p),2); }
    internal static int Pid(IntPtr h) { int pid; GetWindowThreadProcessId(h,out pid); return pid; }
    internal static bool Available(IntPtr h) {
        int cloaked;
        return IsWindowVisible(h) && !IsIconic(h) && IsWindowEnabled(h)
            && (DwmGetWindowAttribute(h,14,out cloaked,4)!=0 || cloaked==0);
    }
    internal enum Client { Other, Codex, Antigravity }
    internal static Client ClientFor(int id) {
        // Query executable names only for actual Chromium windows. Avoid a full process
        // snapshot on every refresh, including when the desktop app isn't running.
        IntPtr process=OpenProcess(0x1000,false,id); // PROCESS_QUERY_LIMITED_INFORMATION
        if(process==IntPtr.Zero) return Client.Other;
        try {
            var path=new StringBuilder(1024);
            int len=path.Capacity;
            if(!QueryFullProcessImageName(process,0,path,ref len)) return Client.Other;
            string file=Path.GetFileName(path.ToString());
            if(String.Equals(file,"Antigravity.exe",StringComparison.OrdinalIgnoreCase)) return Client.Antigravity;
            if(String.Equals(file,"ChatGPT.exe",StringComparison.OrdinalIgnoreCase) ||
               String.Equals(file,"Codex.exe",StringComparison.OrdinalIgnoreCase)) return Client.Codex;
            return Client.Other;
        } finally { CloseHandle(process); }
    }
    internal static List<IntPtr> Clients(Dictionary<IntPtr,Client> kinds=null) {
        var result = new List<IntPtr>();
        var clients = new Dictionary<int,Client>();
        var cls = new StringBuilder(80);
        EnumWindows(delegate(IntPtr h, IntPtr unused) {
            if(!IsWindowVisible(h) || GetClassName(h,cls,80)==0) return true;
            if(!cls.ToString().StartsWith("Chrome_WidgetWin_",StringComparison.Ordinal)) return true;
            int id=Pid(h);
            Client client;
            if(!clients.TryGetValue(id,out client)) clients[id]=client=ClientFor(id);
            if(client==Client.Other) return true;
            Box b;
            // Include minimized windows. Explorer can restore one partway through a drag,
            // even without a foreground change. Align keeps it hidden until restored.
            if(!IsIconic(h) && (!GetClientRect(h,out b) || b.R<250 || b.B<130 || !Available(h))) return true;
            result.Add(h);
            if(kinds!=null) kinds[h]=client;
            return true;
        },IntPtr.Zero);
        return result;
    }
    internal static Input[] TextEvents(string text) {
        var keys = new Input[text.Length*2];
        for(int i=0;i<text.Length;i++) {
            keys[2*i]=new Input { type=1, scan=text[i], keyFlags=4 };
            keys[2*i+1]=new Input { type=1, scan=text[i], keyFlags=6 };
        }
        return keys;
    }
    internal static bool Send(Input[] inputs) {
        return SendInput((uint)inputs.Length,inputs,Marshal.SizeOf(typeof(Input)))==inputs.Length;
    }
}

internal sealed class Paths
{
    internal readonly string Plain;
    internal readonly string Rich;
    internal readonly int Count;
    private Paths(string fallback,string html,int count) {
        Plain=fallback; Rich=html; Count=count;
    }
    internal static bool Accepts(IDataObject data, DragDropEffects allowed) {
        return (allowed & DragDropEffects.Copy)!=0 && data!=null && data.GetDataPresent(DataFormats.FileDrop,false);
    }
    private static string Encode(string value) {
        return System.Net.WebUtility.HtmlEncode(value);
    }
    private static string Header(int start,int end,int first,int last) {
        return String.Format(System.Globalization.CultureInfo.InvariantCulture,
            "Version:1.0\r\nStartHTML:{0:D10}\r\nEndHTML:{1:D10}\r\nStartFragment:{2:D10}\r\nEndFragment:{3:D10}\r\n",
            start,end,first,last);
    }
    // CF_HTML delimiters are byte offsets, even on a Chinese-language system.
    private static string FormatHtml(string fragment) {
        const string open="<html><body><!--StartFragment-->";
        const string close="<!--EndFragment--></body></html>";
        int start=Header(0,0,0,0).Length;
        int first=start+open.Length;
        int last=first+Encoding.UTF8.GetByteCount(fragment);
        return Header(start,last+close.Length,first,last)+open+fragment+close;
    }
    internal static Paths Get(IDataObject data) {
        // Only request CF_HDROP. Never request file contents, streams or converted formats.
        string[] names=data.GetData(DataFormats.FileDrop,false) as string[];
        if(names==null || names.Length==0) return null;
        var plain=new StringBuilder();
        var html=new StringBuilder("<p data-pm-slice=\"1 1 []\">");
        foreach(string path in names) {
            if(String.IsNullOrWhiteSpace(path) || !Path.IsPathRooted(path)) return null;
            foreach(char c in path) if(Char.IsControl(c) || c=='"') return null;
            string label=Path.GetFileName(path.TrimEnd('\\','/'));
            if(String.IsNullOrEmpty(label)) label=path;
            string target=path.Replace('\\','/');
            string fallback="🔹["+label.Replace("[","\\[").Replace("]","\\]")+"](<"+target+">)";
            plain.Append(fallback).Append(" ");
            // The desktop editor imports an inline local @ reference from rich text.
            // Keep the full local link as the span's text if only plain text is supported.
            html.Append("<span at-mention-label=\"").Append(Encode(label))
                .Append("\" at-mention-path=\"").Append(Encode(target))
                .Append("\" at-mention-fs-path=\"").Append(Encode(path))
                .Append("\" style=\"color:#1769cf\">").Append(Encode(fallback)).Append("</span> ");
        }
        return new Paths(plain.ToString(),FormatHtml(html.Append("</p>").ToString()),names.Length);
    }
    internal DataObject AsTextDrop() {
        // Build a new object. Do not pass through the shell object, its formats or its files.
        var result=new DataObject();
        result.SetData(DataFormats.UnicodeText,Plain,false);
        result.SetData(DataFormats.Html,Rich,false);
        return result;
    }
}

// Mirror the user's release as a text-only drag at the same spot. Windows supplies no file data
// to the editor and the system clipboard is not used. Never target another window.
internal static class RichDrop
{
    // OLE may wait for another input message before it asks whether to drop.
    // Wake only the OLE capture window on our own thread, at the unchanged position.
    // The physical pointer and other processes' message queues are left alone.
    internal static System.Threading.Timer WakeSource() {
        uint id=Win.GetCurrentThreadId();
        int own;
        using(var proc=Process.GetCurrentProcess()) own=proc.Id;
        // WPF and Forms timers do not run until OLE has received its first mouse message.
        return new System.Threading.Timer(delegate {
            Win.Pt pt;
            var info=new Win.GuiInfo { size=Marshal.SizeOf(typeof(Win.GuiInfo)) };
            if(!Win.GetGUIThreadInfo(id,ref info) || info.capture==IntPtr.Zero ||
                Win.Pid(info.capture)!=own || !Win.GetCursorPos(out pt) ||
                !Win.ScreenToClient(info.capture,ref pt)) return;
            int pos=(pt.X & 65535) | ((pt.Y & 65535)<<16);
            Win.PostMessage(info.capture,0x0200,IntPtr.Zero,new IntPtr(pos));
        },null,20,30);
    }
    internal static bool TrySend(UIElement source,IntPtr target,int pid,Win.Pt release,Rect editor,Paths files) {
        double margin=32*Math.Max(1,Win.GetDpiForWindow(target)/96.0);
        Func<bool> inside=delegate {
            Win.Pt pt;
            return Win.GetCursorPos(out pt) && Math.Abs(pt.X-release.X)<=margin &&
                Math.Abs(pt.Y-release.Y)<=margin && editor.Contains(pt.AsPoint) &&
                Win.At(pt)==target && Win.Pid(target)==pid && !Win.Down(1) && !Win.Down(2);
        };
        if(!inside()) return false;
        bool ready=false,requested=false;
        var time=Stopwatch.StartNew();
        GiveFeedbackEventHandler feedback=delegate(object sender,GiveFeedbackEventArgs e) {
            ready=(e.Effects & DragDropEffects.Copy)!=0;
            e.UseDefaultCursors=false;
            e.Handled=true;
        };
        QueryContinueDragEventHandler query=delegate(object sender,QueryContinueDragEventArgs e) {
            e.Handled=true;
            if(e.EscapePressed || !inside() || time.ElapsedMilliseconds>650) e.Action=DragAction.Cancel;
            else if(ready) { requested=true; e.Action=DragAction.Drop; }
            else e.Action=DragAction.Continue;
        };
        source.PreviewGiveFeedback+=feedback;
        source.PreviewQueryContinueDrag+=query;
        try {
            DragDropEffects result;
            using(WakeSource()) result=DragDrop.DoDragDrop(source,files.AsTextDrop(),DragDropEffects.Copy);
            // Never send a second copy after asking the target to commit a drop.
            return requested || result==DragDropEffects.Copy;
        } catch(COMException) { return requested; }
        catch(InvalidOperationException) { return requested; }
        finally {
            source.PreviewGiveFeedback-=feedback;
            source.PreviewQueryContinueDrag-=query;
        }
    }
}

// One hit-testable, non-activating drop surface directly above its target in Z order.
// It is hidden outside a drag. No shell extensions, injected code, or global input hooks.
internal sealed class Surface : Window
{
    internal readonly IntPtr Target;
    internal readonly bool Antigravity;
    internal readonly IntPtr Handle;
    internal readonly int ProcessId;
    internal bool Hovering;
    internal Action<Surface,Win.Pt,Paths> Received;
    private readonly Border badge;
    private readonly Border rim;
    private readonly TextBlock label;
    private bool fileDrag;
    private volatile Rect[] fields=new Rect[0];
    private int visit;
    // Resolve geometry while the user is still dragging. No text or values are queried.
    private void LocateFields() {
        int current=Interlocked.Increment(ref visit);
        IntPtr window=Target;
        ThreadPool.QueueUserWorkItem(delegate {
            Rect[] boxes=Editor.Fields(window);
            if(current==Volatile.Read(ref visit)) fields=boxes;
        });
    }
    internal Rect[] Fields { get { return fields; } }
    internal Surface(IntPtr target,Win.Client client=Win.Client.Codex) {
        Target=target;
        ProcessId=Win.Pid(target);
        Antigravity=client==Win.Client.Antigravity;
        WindowStyle=WindowStyle.None;
        ResizeMode=ResizeMode.NoResize;
        AllowsTransparency=true;
        ShowInTaskbar=false;
        ShowActivated=false;
        Focusable=false;
        AllowDrop=true;
        Background=new SolidColorBrush(Color.FromArgb(3,12,137,116));
        WindowStartupLocation=WindowStartupLocation.Manual;
        Width=1; Height=1; Left=-16000; Top=-16000;
        label=new TextBlock { Text="只传路径   ·   在输入框文字区松开", FontSize=14,
            Foreground=Brushes.White, FontFamily=new FontFamily("Microsoft YaHei UI"), FontWeight=FontWeights.SemiBold };
        badge=new Border { Child=label, CornerRadius=new CornerRadius(17), Padding=new Thickness(16,8,16,8),
            Background=new SolidColorBrush(Color.FromRgb(27,93,195)), Margin=new Thickness(0,42,0,0),
            VerticalAlignment=VerticalAlignment.Top, HorizontalAlignment=HorizontalAlignment.Center,
            Visibility=Visibility.Hidden, IsHitTestVisible=false };
        rim=new Border { AllowDrop=true, BorderThickness=new Thickness(3), BorderBrush=Brushes.Transparent,
            Background=Brushes.Transparent, Child=badge, CornerRadius=new CornerRadius(6) };
        Content=rim;
        PreviewDragEnter+=Over; PreviewDragOver+=Over;
        PreviewDragLeave+=delegate(object sender, DragEventArgs e) { ClearHover(); e.Handled=true; };
        PreviewDrop+=Receive;
        Handle=new WindowInteropHelper(this).EnsureHandle();
        Win.SetWindowLong(Handle,-20,Win.GetWindowLong(Handle,-20) | 0x08000080); // NOACTIVATE | TOOLWINDOW
        // Pay first-show layout and OLE registration costs while offscreen.
        Show();
        Hide();
    }
    private void Over(object sender,DragEventArgs e) {
        if(!Hovering) {
            try { fileDrag=Paths.Accepts(e.Data,e.AllowedEffects); } catch { fileDrag=false; }
            // Antigravity uses a named combo box. Verify it live at release time.
            if(fileDrag && !Antigravity) LocateFields();
            Hovering=true;
            badge.Visibility=Visibility.Visible;
            label.Text=fileDrag ? "只传路径   ·   在输入框文字区松开" : "仅支持本地文件和文件夹";
            rim.BorderBrush=badge.Background;
        }
        e.Effects=fileDrag ? DragDropEffects.Copy : DragDropEffects.None;
        e.Handled=true;
    }
    private void ClearHover() {
        Interlocked.Increment(ref visit);
        fields=new Rect[0];
        Hovering=false; fileDrag=false;
        badge.Visibility=Visibility.Hidden;
        rim.BorderBrush=Brushes.Transparent;
    }
    private void Receive(object sender,DragEventArgs e) {
        e.Handled=true; e.Effects=DragDropEffects.None;
        try {
            var p=PointToScreen(e.GetPosition(this));
            Paths s=Paths.Accepts(e.Data,e.AllowedEffects) ? Paths.Get(e.Data) : null;
            if(s!=null) e.Effects=DragDropEffects.Copy;
            Win.Pt at;
            if(!Win.GetCursorPos(out at) || Win.At(at)!=Handle)
                at=new Win.Pt((int)Math.Round(p.X),(int)Math.Round(p.Y));
            Received(this,at,s);
        } catch {
            e.Effects=DragDropEffects.None;
            Received(this,new Win.Pt(),null);
        } finally { ClearHover(); }
    }
    internal void Align() {
        Win.Box rect;
        var origin=new Win.Pt(0,0);
        if(!Win.Available(Target) || Win.Pid(Target)!=ProcessId ||
           !Win.GetClientRect(Target,out rect) || !Win.ClientToScreen(Target,ref origin)) { Disarm(); return; }
        if(!IsVisible) {
            Win.SetWindowPos(Handle,IntPtr.Zero,origin.X,origin.Y,rect.R,rect.B,0x0214u);
            Show();
        }
        // Show can change the z order. Re-evaluate it afterwards and keep other apps above us.
        bool pinned=(Win.GetWindowLong(Target,-20)&8)!=0;
        if(pinned!=Topmost) Topmost=pinned;
        IntPtr above=Win.GetWindow(Target,3); // GW_HWNDPREV
        bool ordered=above==Handle;
        if(!ordered && above!=IntPtr.Zero && (Win.GetWindowLong(above,-20)&8)!=0 &&
            (Win.GetWindowLong(Target,-20)&8)==0) above=IntPtr.Zero;
        Win.Box existing;
        if(ordered && Win.GetWindowRect(Handle,out existing) && existing.L==origin.X && existing.T==origin.Y &&
            existing.R==origin.X+rect.R && existing.B==origin.Y+rect.B) return;
        Win.SetWindowPos(Handle,ordered ? IntPtr.Zero : above,origin.X,origin.Y,rect.R,rect.B,
            0x0010u | 0x0200u | (ordered ? 4u : 0u));
    }
    internal void Disarm() { ClearHover(); if(IsVisible) Hide(); }
}

// Runs on an MTA worker. Only checks control metadata, never draft values or the clipboard.
internal static class Editor
{
    internal static Rect[] Fields(IntPtr h) {
        var boxes=new List<Rect>();
        try {
            var app=AutomationElement.FromHandle(h);
            double scale=Math.Max(1,Win.GetDpiForWindow(h)/96.0);
            var filter=new PropertyCondition(AutomationElement.ControlTypeProperty,ControlType.Edit);
            foreach(AutomationElement item in app.FindAll(TreeScope.Descendants,filter)) {
                var rect=item.Current.BoundingRectangle;
                if(!rect.IsEmpty && TextBox(item,rect.TopLeft,scale)) boxes.Add(rect);
            }
        } catch(Exception) { }
        return boxes.ToArray();
    }
    private static bool TextBox(AutomationElement node,Point point,double scale,bool antigravity=false) {
        var info=node.Current;
        if(antigravity) {
            // Do not accept arbitrary combos (project/model selectors) or IDE text fields.
            if(info.ControlType!=ControlType.ComboBox && info.ControlType!=ControlType.Edit) return false;
            string label=info.Name;
            if(label!="消息输入框" && label!="訊息輸入框" &&
               !String.Equals(label,"Message input",StringComparison.OrdinalIgnoreCase) &&
               !String.Equals(label,"Message input box",StringComparison.OrdinalIgnoreCase)) return false;
        } else if(info.ControlType!=ControlType.Edit &&
           (info.ClassName==null || info.ClassName.IndexOf("ProseMirror",StringComparison.OrdinalIgnoreCase)<0)) return false;
        if(!info.IsEnabled || info.IsOffscreen || info.IsPassword || !info.IsKeyboardFocusable) return false;
        var box=info.BoundingRectangle;
        if(box.IsEmpty || box.Width<90*scale || box.Height<8*scale) return false;
        string cls=(info.ClassName ?? "").ToLowerInvariant();
        string id=(info.AutomationId ?? "").ToLowerInvariant();
        if(cls.Contains("xterm") || cls.Contains("monaco") || cls.Contains("cm-content") ||
           cls.Contains("search") || id.Contains("search") || id.Contains("terminal")) return false;
        object ro=node.GetCurrentPropertyValue(ValuePattern.IsReadOnlyProperty,true);
        if(ro is bool && (bool)ro) return false;
        box.Inflate(10*scale,10*scale);
        return box.Contains(point);
    }
    private static AutomationElement AtPoint(Win.Pt p,Win.Pt dropped,double scale,bool antigravity) {
        AutomationElement node=AutomationElement.FromPoint(p.AsPoint);
        for(int i=0;i<7 && node!=null;i++) {
            if(TextBox(node,dropped.AsPoint,scale,antigravity)) return node;
            if(node.Current.ControlType==ControlType.Window || node.Current.ControlType==ControlType.Document) break;
            node=TreeWalker.RawViewWalker.GetParent(node);
        }
        return null;
    }
    private static bool Matching(IntPtr h,int pid,Win.Pt pt) {
        return Win.Available(h) && Win.Pid(h)==pid && Win.At(pt)==h;
    }
    private static bool HasFocus(IntPtr h,AutomationElement edit) {
        if(Win.GetForegroundWindow()!=h) return false;
        if(edit.Current.HasKeyboardFocus) return true;
        var current=AutomationElement.FocusedElement;
        return current!=null && Automation.Compare(edit,current);
    }
    private static bool Busy() {
        return Win.Down(1) || Win.Down(2) || Win.Down(0x11) || Win.Down(0x12) ||
               Win.Down(0x10) || Win.Down(0x5B) || Win.Down(0x5C);
    }
    internal static string Insert(IntPtr h,int pid,Win.Pt at,Paths files,UIElement source,Func<bool> current=null,bool antigravity=false) {
        var time=Stopwatch.StartNew();
        Func<bool> valid=delegate { return (current==null || current()) && time.ElapsedMilliseconds<=3000; };
        const string lost="焦点或窗口已变化，未输入路径。";
        const string missed="只接收了路径。请把文件拖到可输入文字的区域再松手。";
        try {
            for(int i=0;i<30 && Busy();i++) Thread.Sleep(16);
            if(!valid() || Busy() || !Matching(h,pid,at)) return lost;
            double scale=Math.Max(1,Win.GetDpiForWindow(h)/96.0);
            int d=(int)Math.Round(9*scale);
            AutomationElement edit=null;
            // Chromium may enable accessibility on demand. Probe only the actual drop point
            // and the adjoining padding, never search the entire chat for another editor.
            foreach(int dy in new int[]{0,0,-d,d}) {
                Win.Pt p=new Win.Pt(at.X,at.Y+dy);
                if(!valid() || !Matching(h,pid,p)) return lost;
                edit=AtPoint(p,at,scale,antigravity);
                if(edit!=null) break;
                if(dy==0) Thread.Sleep(80);
            }
            if(edit==null) return missed;
            if(!valid() || time.ElapsedMilliseconds>2500 || !Matching(h,pid,at) || Busy()) return lost;
            Rect bounds=edit.Current.BoundingRectangle;
            // Avoid Antigravity's attachment handler. Use text input only,
            // and require the same focused composer immediately before sending.
            bool accepted=!antigravity && source.Dispatcher.Invoke(new Func<bool>(delegate {
                return valid() && RichDrop.TrySend(source,h,pid,at,bounds,files);
            }));
            if(accepted) return null;
            if(!valid() || !Matching(h,pid,at) || Busy()) return lost;
            if(Win.GetForegroundWindow()!=h) Win.SetForegroundWindow(h);
            if(!HasFocus(h,edit) && valid()) {
                try { edit.SetFocus(); } catch(InvalidOperationException) { } catch(COMException) { }
                Thread.Sleep(60);
            }
            if(!HasFocus(h,edit)) {
                // Explorer can keep foreground ownership. Only click at the user's unchanged
                // release point if it is inside the confirmed editable control.
                Win.Pt now;
                if(!Win.GetCursorPos(out now) || Math.Abs(now.X-at.X)>5*scale || Math.Abs(now.Y-at.Y)>5*scale ||
                   !edit.Current.BoundingRectangle.Contains(now.AsPoint) || !Matching(h,pid,now) ||
                   Busy() || !valid() || time.ElapsedMilliseconds>2500) return lost;
                if(!Win.Send(new[] { new Win.Input{mouseFlags=2}, new Win.Input{mouseFlags=4} })) return lost;
                for(int i=0;i<12 && !HasFocus(h,edit);i++) Thread.Sleep(20);
            }
            Win.Input[] keys=Win.TextEvents(files.Plain);
            if(antigravity && (!TextBox(edit,at.AsPoint,scale,true) || !Matching(h,pid,at))) return lost;
            if(!HasFocus(h,edit) || Busy() || !valid() || Win.GetForegroundWindow()!=h || Win.Pid(h)!=pid) return lost;
            return Win.Send(keys) ? null : "Windows 未能完整输入路径，请检查输入框。";
        } catch(Exception) { return "无法确认输入框。已拦下拖放，未把文件交给客户端。"; }
    }
}

// Apply the default once per user. After that the Windows Run entry is authoritative.
internal static class LoginStart
{
    private const string RunKey=@"Software\Microsoft\Windows\CurrentVersion\Run";
    private const string Settings=@"Software\PathDrop";
    private const string Initialized="LoginStartInitialized";
    private const string Name="PathDrop";
    private static readonly string Exe=Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"Programs","PathDrop","PathDrop.exe");
    private static string Command { get { return "\""+Exe+"\" --login"; } }
    internal static bool Enabled {
        get {
            using(var key=Microsoft.Win32.Registry.CurrentUser.OpenSubKey(RunKey))
                return key!=null && String.Equals(key.GetValue(Name) as string,Command,StringComparison.OrdinalIgnoreCase);
        }
    }
    internal static bool Initialize(bool upgrading) {
        try {
            using(var preferences=Microsoft.Win32.Registry.CurrentUser.CreateSubKey(Settings)) {
                if(preferences.GetValue(Initialized)!=null) return true;
                // Older releases had no preference flag. Preserve the current state on
                // handoff and when we find evidence of a previous installation.
                bool prior=upgrading || preferences.GetValue("LastCheckUtc")!=null ||
                    preferences.GetValue("AutoUpdate")!=null || preferences.GetValue("ActiveRelease")!=null ||
                    (File.Exists(Exe) && !String.Equals(Assembly.GetExecutingAssembly().Location,Exe,StringComparison.OrdinalIgnoreCase));
                if(!prior && !Enabled) Apply(true);
                preferences.SetValue(Initialized,1);
                return true;
            }
        } catch(Exception) {
            // An unavailable startup folder or a conflicting entry must not stop drag/drop.
            return false;
        }
    }
    internal static void Set(bool start) {
        using(var preferences=Microsoft.Win32.Registry.CurrentUser.CreateSubKey(Settings))
            preferences.SetValue(Initialized,1);
        Apply(start);
    }
    private static void Apply(bool start) {
        using(var key=Microsoft.Win32.Registry.CurrentUser.CreateSubKey(RunKey)) {
            if(key.GetValue(Name)!=null && !Enabled)
                throw new InvalidOperationException("已有其他同名启动项，未覆盖。");
            if(!start) { key.DeleteValue(Name,false); return; }
            // A versioned plugin cache may be removed by a future update.
            string source=Assembly.GetExecutingAssembly().Location;
            if(!String.Equals(source,Exe,StringComparison.OrdinalIgnoreCase)) {
                Directory.CreateDirectory(Path.GetDirectoryName(Exe));
                if(File.Exists(Exe) && FileVersionInfo.GetVersionInfo(Exe).ProductName!=Name)
                    throw new InvalidOperationException("安装位置已被其他程序占用。");
                string staged=Exe+"."+Guid.NewGuid().ToString("N")+".tmp";
                try {
                    File.Copy(source,staged,false);
                    if(File.Exists(Exe)) File.Replace(staged,Exe,null);
                    else File.Move(staged,Exe);
                } finally { if(File.Exists(staged)) File.Delete(staged); }
            }
            key.SetValue(Name,Command,Microsoft.Win32.RegistryValueKind.String);
        }
    }
}

internal sealed class PathDrop : Application
{
    private readonly Dictionary<IntPtr,Surface> windows=new Dictionary<IntPtr,Surface>();
    private readonly DispatcherTimer timer=new DispatcherTimer(DispatcherPriority.Input);
    private readonly Stopwatch clock=Stopwatch.StartNew();
    private bool enabled=true;
    private bool pressed,armed,inserting,internalDrag;
    private int operation;
    private long insertDeadline;
    private const int DormantMs=350;
    private Win.Pt start;
    private IntPtr source,foreground,lastFront;
    private long released,aligned,nextCheck;
    private bool quiet;
    private bool loginSetupFailed;
    private string handoff;
    private bool closing;
    private readonly DispatcherTimer updater=new DispatcherTimer { Interval=TimeSpan.FromSeconds(30) };
    private bool checking, manualUpdate;
    private int updateId;
    private Release pending;
    private TextBlock updateLabel;
    private Button checkButton;
    private string updateState;
    private DateTime nextTry;
    private Window controls;
    private TextBlock status;
    private Window bubble;
    private EventWaitHandle controlEvent;
    private RegisteredWaitHandle wait;
    private const string Signal=@"Local\PathDrop.Show.35f94ee6-cd9f-4217-88b7-c1ca7f81930c";

    [STAThread]
    public static void Main(string[] args) {
        bool fromPlugin=Array.IndexOf(args,"--session")>=0 || Array.IndexOf(args,"--login")>=0, first;
        string token=Array.Find(args,delegate(string a) { return a.StartsWith("--handoff=",StringComparison.Ordinal); });
        // Presence of a handle keeps the singleton alive across an in-place handoff.
        using(var mutex=new Mutex(false,@"Local\PathDrop.443CB8E0-9857-4572-9067-087560353E2B",out first)) {
            if(token!=null && first) return;
            if(token==null && !first) {
                if(!fromPlugin) {
                    EventWaitHandle handle;
                    if(EventWaitHandle.TryOpenExisting(Signal,out handle))
                        using(handle) handle.Set();
                }
                return;
            }
            if(token==null) {
                Release cached=Release.Active();
                if(cached!=null && cached.Transfer(fromPlugin,false,false,delegate(Action resume) { resume(); return true; })) return;
            }
            new PathDrop { quiet=fromPlugin, handoff=token==null?null:token.Substring(10),
                enabled=token==null || Array.IndexOf(args,"--paused")<0 }.Run();
            GC.KeepAlive(mutex);
        }
    }
    protected override void OnStartup(StartupEventArgs e) {
        base.OnStartup(e);
        ShutdownMode=ShutdownMode.OnExplicitShutdown;
        timer.Tick+=Watch;
        RefreshClients();
        controlEvent=new EventWaitHandle(false,EventResetMode.AutoReset,Signal);
        wait=ThreadPool.RegisterWaitForSingleObject(controlEvent,delegate {
            Dispatcher.BeginInvoke(new Action(ShowControls));
        },null,Timeout.Infinite,false);
        timer.Start();
        updater.Tick+=delegate { CheckUpdate(false); };
        updater.Start();
        if(handoff!=null && !Release.Acknowledge(handoff)) { Shutdown(); return; }
        loginSetupFailed=!LoginStart.Initialize(handoff!=null);
        if(!quiet) ShowControls();
    }
    private void UpdateDisplay() {
        if(checkButton!=null) checkButton.IsEnabled=!checking && pending==null;
        if(updateLabel==null) return;
        DateTime last=Release.LastCheck;
        updateLabel.Text=updateState ?? (last==DateTime.MinValue ? "尚未检查" :
            "上次检查 "+last.ToLocalTime().ToString("MM-dd HH:mm"));
    }
    private void CheckUpdate(bool manual) {
        if(closing || checking) return;
        if(pending!=null) { TrySwitch(); return; }
        if(!manual) {
            DateTime now=DateTime.UtcNow, last=Release.LastCheck;
            if(!Release.Automatic || nextTry>now || (last<=now && now-last<TimeSpan.FromDays(1))) return;
        }
        checking=true;
        manualUpdate=manual;
        int request=++updateId;
        updateState="正在检查 GitHub 正式版…";
        UpdateDisplay();
        ThreadPool.QueueUserWorkItem(delegate {
            Release found=null;
            string result;
            bool upToDate=false;
            try {
                var latest=Release.Latest();
                if(latest.Version>Release.Current) {
                    latest.Stage();
                    found=latest;
                    result="已验证 "+latest.Version+"，空闲时切换";
                } else {
                    upToDate=true;
                    result="当前已是最新版本";
                }
            } catch(System.Security.Cryptography.CryptographicException) {
                result="签名不匹配，保留当前版本";
            } catch(InvalidDataException) {
                result="更新校验失败，保留当前版本";
            } catch(Exception) {
                result="未能获取更新，稍后重试";
            }
            Dispatcher.BeginInvoke(new Action(delegate {
                if(closing || request!=updateId) return;
                checking=false;
                pending=found;
                updateState=result;
                nextTry=DateTime.UtcNow.AddHours(4);
                if(upToDate) {
                    try { Release.MarkChecked(); } catch { nextTry=DateTime.UtcNow.AddDays(1); }
                }
                UpdateDisplay();
                TrySwitch();
            }));
        });
    }
    private bool CanSwitch() {
        return !closing && !pressed && !armed && !inserting && !Win.Down(1) && !Win.Down(2)
            && (controls==null || manualUpdate);
    }
    private void TrySwitch() {
        if(pending==null || checking || !CanSwitch()) return;
        int request=updateId;
        bool paused=!enabled, hidden=controls==null;
        Release target=pending;
        checking=true;
        UpdateDisplay();
        ThreadPool.QueueUserWorkItem(delegate {
            bool deferred=false;
            bool done=target.Transfer(hidden,paused,true,delegate(Action resume) {
                return Dispatcher.Invoke(new Func<bool>(delegate {
                    if(closing || request!=updateId) return false;
                    if(!CanSwitch() || paused==enabled || hidden!=(controls==null)) {
                        deferred=true;
                        return false;
                    }
                    resume();
                    try { Release.MarkChecked(); } catch { }
                    closing=true;
                    Shutdown();
                    return true;
                }));
            });
            if(!done && !Dispatcher.HasShutdownStarted) Dispatcher.BeginInvoke(new Action(delegate {
                if(closing || request!=updateId) return;
                checking=false;
                if(!deferred) { pending=null; updateState="新版未启动，继续运行当前版本"; }
                UpdateDisplay();
            }));
        });
    }
    private void UpdateStatus() {
        if(status!=null) status.Text=!enabled ? "已暂停接收" :
            windows.Count==0 ? "等待桌面窗口" : "已就绪  ·  "+windows.Count+" 个窗口";
    }
    private void ShowControls() {
        if(controls!=null) { controls.Activate(); return; }
        var panel=new StackPanel { Margin=new Thickness(23,19,23,22) };
        status=new TextBlock { FontSize=19,
            FontWeight=FontWeights.SemiBold,Foreground=new SolidColorBrush(Color.FromRgb(17,61,124)) };
        panel.Children.Add(status);
        UpdateStatus();
        panel.Children.Add(new TextBlock {
            Text=enabled?"拖到输入框，看到蓝色「只传路径」再松手。":"暂停期间文件会交给原来的附件入口。",
            Margin=new Thickness(0,8,0,18),FontSize=14 });
        var login=new CheckBox { Content="随 Windows 登录启动",FontSize=14 };
        var loginHint=new TextBlock { FontSize=12,Margin=new Thickness(19,4,0,20),Foreground=Brushes.DimGray };
        const string loginInfo="仅当前用户，后台运行，无托盘图标。";
        loginHint.Text=loginSetupFailed?"未能设置登录自启，请勾选重试。":loginInfo;
        try { login.IsChecked=LoginStart.Enabled; }
        catch(Exception) { login.IsEnabled=false; login.Content="无法读取登录启动设置"; }
        login.Click+=delegate {
            bool on=login.IsChecked==true;
            try {
                LoginStart.Set(on);
                loginSetupFailed=false;
                loginHint.Text=loginInfo;
            }
            catch(Exception ex) {
                login.IsChecked=!on;
                MessageBox.Show(controls,ex.Message,"无法更改登录启动设置",MessageBoxButton.OK,MessageBoxImage.Warning);
            }
        };
        panel.Children.Add(login);
        panel.Children.Add(loginHint);
        var auto=new CheckBox { Content="自动检查并安装 GitHub 正式版",IsChecked=Release.Automatic,FontSize=14 };
        auto.Click+=delegate {
            try {
                Release.Automatic=auto.IsChecked==true;
                if(!Release.Automatic && !manualUpdate) {
                    updateId++; pending=null; checking=false; updateState="已关闭自动更新";
                } else if(Release.Automatic && !checking) {
                    updateState=null;
                }
                UpdateDisplay();
            } catch { auto.IsChecked=Release.Automatic; Notice("无法保存自动更新设置。"); }
        };
        panel.Children.Add(auto);
        var updates=new DockPanel {Margin=new Thickness(0,9,0,17)};
        checkButton=new Button {Content="立即检查", Width=82,Height=28};
        checkButton.Click+=delegate { CheckUpdate(true); };
        DockPanel.SetDock(checkButton,Dock.Right);
        updateLabel=new TextBlock {Foreground=Brushes.DimGray,FontSize=12,Margin=new Thickness(0,0,10,0),
            VerticalAlignment=VerticalAlignment.Center};
        updates.Children.Add(checkButton); updates.Children.Add(updateLabel);
        panel.Children.Add(updates);
        UpdateDisplay();
        var row=new StackPanel {Orientation=Orientation.Horizontal};
        var toggle=new Button { Content=enabled?"暂停接收":"恢复接收", Width=126, Height=34 };
        var stop=new Button { Content="退出程序", Width=110, Height=34, Margin=new Thickness(12,0,0,0) };
        row.Children.Add(toggle); row.Children.Add(stop); panel.Children.Add(row);
        controls=new Window { Title="PathDrop "+Release.Current+"  ·  本地文件引用", FontFamily=new FontFamily("Microsoft YaHei UI"),
            SizeToContent=SizeToContent.WidthAndHeight, MinWidth=350, ShowInTaskbar=true, ResizeMode=ResizeMode.NoResize,
            WindowStartupLocation=WindowStartupLocation.CenterScreen, Content=panel };
        controls.Closed+=delegate { controls=null; status=null; updateLabel=null; checkButton=null; };
        toggle.Click+=delegate { enabled=!enabled; CancelInsert(); Disarm(); controls.Close(); };
        stop.Click+=delegate { Shutdown(); };
        controls.Show(); controls.Activate();
    }
    private void Notice(string message) {
        if(bubble!=null) bubble.Close();
        Win.Pt p; Win.GetCursorPos(out p);
        var info=new Window {
            WindowStyle=WindowStyle.None, AllowsTransparency=true, Background=Brushes.Transparent,
            WindowStartupLocation=WindowStartupLocation.Manual, ResizeMode=ResizeMode.NoResize, ShowActivated=false,
            ShowInTaskbar=false, Focusable=false, Topmost=true, SizeToContent=SizeToContent.WidthAndHeight,
            Content=new Border { CornerRadius=new CornerRadius(12), Padding=new Thickness(16,12,16,12),
                Background=new SolidColorBrush(Color.FromRgb(29,55,90)), Child=new TextBlock {
                    Text=message, FontSize=14, Foreground=Brushes.White, FontFamily=new FontFamily("Microsoft YaHei UI") } }
        };
        var owner=new WindowInteropHelper(info).EnsureHandle();
        Win.SetWindowLong(owner,-20,Win.GetWindowLong(owner,-20)|0x080000A0);
        info.Show();
        var area=Forms.Screen.FromPoint(new System.Drawing.Point(p.X,p.Y)).WorkingArea;
        Win.Box r; Win.GetWindowRect(owner,out r);
        Win.SetWindowPos(owner,IntPtr.Zero,area.Left+(area.Width-r.R+r.L)/2,area.Bottom-(r.B-r.T)-58,0,0,21);
        bubble=info;
        var close=new DispatcherTimer { Interval=TimeSpan.FromSeconds(3.2) };
        close.Tick+=delegate { close.Stop(); if(bubble==info) { info.Close(); bubble=null; } };
        close.Start();
    }
    protected override void OnExit(ExitEventArgs e) {
        closing=true;
        updater.Stop();
        CancelInsert();
        timer.Stop();
        if(wait!=null) wait.Unregister(null);
        if(controlEvent!=null) controlEvent.Dispose();
        base.OnExit(e);
    }
    private Surface Prepare(IntPtr target,Win.Client client) {
        Surface surface;
        if(!windows.TryGetValue(target,out surface)) {
            surface=new Surface(target,client);
            surface.Received=OnFiles;
            windows.Add(target,surface);
        }
        return surface;
    }
    private readonly Dictionary<IntPtr,Win.Client> kinds=new Dictionary<IntPtr,Win.Client>();
    private void RefreshClients() {
        kinds.Clear();
        SyncClients(Win.Clients(kinds));
    }
    private void SyncClients(List<IntPtr> actual) {
        foreach(IntPtr h in new List<IntPtr>(windows.Keys)) {
            Surface old=windows[h];
            if(!actual.Contains(h) || old.ProcessId!=Win.Pid(h) || !Win.IsWindow(old.Handle)) {
                windows.Remove(h);
                old.Close();
            }
        }
        foreach(IntPtr target in actual) if(Win.IsWindow(target)) {
            Win.Client client;
            kinds.TryGetValue(target,out client);
            Prepare(target,client);
        }
        // Never retain a mouse-down across loss of the last client. There may be
        // no more pointer events for that client, even if its replacement is open.
        if(windows.Count==0) Disarm();
        else timer.Interval=TimeSpan.FromMilliseconds(15);
        UpdateStatus();
        nextCheck=clock.ElapsedMilliseconds+(windows.Count==0?DormantMs:1000);
    }
    private void Arm() {
        if(windows.Count==0 || !pressed) return;
        lastFront=Win.GetForegroundWindow();
        // Do not intercept selections, text dragging or rearranging tabs within the client.
        internalDrag=windows.ContainsKey(source) && windows.ContainsKey(foreground);
        if(internalDrag) return;
        foreach(var surface in windows.Values) surface.Align();
        aligned=clock.ElapsedMilliseconds;
    }
    private void Disarm() {
        pressed=armed=internalDrag=false;
        released=0;
        timer.Interval=TimeSpan.FromMilliseconds(windows.Count==0?DormantMs:15);
        foreach(var s in windows.Values) s.Disarm();
    }
    private void CancelInsert() {
        Interlocked.Increment(ref operation);
        inserting=false;
    }
    private void Watch(object sender,EventArgs args) {
        try {
            long ms=clock.ElapsedMilliseconds;
            if(inserting) {
                // A stalled accessibility provider must not disable future file drops.
                // Invalidate the old request before its worker can regain focus or type.
                if(ms<insertDeadline && !Win.Down(1)) return;
                CancelInsert();
                Disarm();
                nextCheck=0;
            }
            // Window discovery is independent of the drag state. The client can be
            // hidden, replaced or restored while the mouse button is still held.
            if(ms>=nextCheck) RefreshClients();
            if(!enabled || windows.Count==0) return;
            if(!Win.Down(1)) {
                if(!pressed) return;
                if(armed) {
                    // OLE can deliver Drop shortly after the physical button is released.
                    if(released==0) released=ms;
                    if(ms-released<105) return;
                }
                Disarm(); return;
            }
            Win.Pt p;
            if(!Win.GetCursorPos(out p)) return;
            if(!pressed || released!=0) {
                if(released!=0) Disarm();
                pressed=true; start=p; source=Win.At(p); foreground=Win.GetForegroundWindow();
                // Arm for Explorer/desktop immediately, before Windows delivers DragEnter.
                // The window cache is populated before the first user interaction.
                if(!windows.ContainsKey(source)) {
                    var cls=new StringBuilder(80);
                    Win.GetClassName(source,cls,80);
                    string name=cls.ToString();
                    if(name=="CabinetWClass" || name=="ExploreWClass" || name=="WorkerW" ||
                       name=="Progman" || name=="Shell_TrayWnd" || name=="Shell_SecondaryTrayWnd") {
                        armed=true;
                        Arm();
                    }
                }
                return;
            }
            if(!armed) {
                if(Math.Abs(p.X-start.X)<Forms.SystemInformation.DragSize.Width/2 &&
                   Math.Abs(p.Y-start.Y)<Forms.SystemInformation.DragSize.Height/2) return;
                armed=true;
                Arm();
            } else if(!internalDrag && lastFront!=Win.GetForegroundWindow()) {
                // The user can restore the app by hovering its taskbar icon mid-drag.
                RefreshClients();
                Arm();
            } else if(!internalDrag && ms-aligned>=28) {
                foreach(var s in windows.Values) s.Align();
                aligned=ms;
            }
        } catch(Exception) { Disarm(); }
    }
    private void OnFiles(Surface s, Win.Pt at, Paths files) {
        if(inserting) return;
        int id=Interlocked.Increment(ref operation);
        long until=clock.ElapsedMilliseconds+3500;
        insertDeadline=until;
        Func<bool> current=delegate { return Volatile.Read(ref operation)==id && clock.ElapsedMilliseconds<until; };
        inserting=true;
        IntPtr target=s.Target;
        int pid=s.ProcessId;
        Rect[] fields=s.Fields;
        Dispatcher.BeginInvoke(new Action(delegate {
            if(!current()) return;
            Disarm();
            if(files==null || !enabled) {
                inserting=false;
                Notice("未取得本地路径。请从资源管理器拖入文件或文件夹。");
                return;
            }
            foreach(Rect field in fields) {
                if(field.Contains(at.AsPoint) && RichDrop.TrySend(s,target,pid,at,field,files)) {
                    inserting=false;
                    return;
                }
            }
            ThreadPool.QueueUserWorkItem(delegate {
                string failure=Editor.Insert(target,pid,at,files,s,current,s.Antigravity);
                Dispatcher.BeginInvoke(new Action(delegate {
                    if(!current()) return;
                    inserting=false;
                    if(failure!=null) Notice(failure);
                }));
            });
        }));
    }
}
