# starts the test copy unseen and silent, and returns; the game stays up between rounds
& 'D:\KSP_Dev\quiet.ps1' 'D:\KSP_Dev\KSP_PlayCheck'
Add-Type @'
using System; using System.Runtime.InteropServices;
public static class Desk {
  [StructLayout(LayoutKind.Sequential, CharSet=CharSet.Unicode)] struct SI { public int cb; public string r, desk, title; public int x,y,xs,ys,xc,yc,fill,flags; public short show, cb2; public IntPtr r2,i,o,e; }
  [StructLayout(LayoutKind.Sequential)] struct PI { public IntPtr p,t; public int pid,tid; }
  [DllImport("user32.dll", CharSet=CharSet.Unicode, SetLastError=true)] static extern IntPtr CreateDesktopW(string n, IntPtr a, IntPtr b, int f, uint acc, IntPtr s);
  [DllImport("kernel32.dll", CharSet=CharSet.Unicode, SetLastError=true)] static extern bool CreateProcessW(string app, string cmd, IntPtr a, IntPtr b, bool inh, uint fl, IntPtr env, string dir, ref SI si, out PI pi);
  public static int Run(string exe, string args, string dir) { var d = CreateDesktopW("ele_warm", IntPtr.Zero, IntPtr.Zero, 0, 0x10000000, IntPtr.Zero); if (d == IntPtr.Zero) throw new Exception("desktop"); var s = new SI(); s.cb = Marshal.SizeOf(typeof(SI)); s.desk = "ele_warm"; PI p; if (!CreateProcessW(exe, "\"" + exe + "\" " + args, IntPtr.Zero, IntPtr.Zero, false, 0x4000, IntPtr.Zero, dir, ref s, out p)) throw new Exception("start"); return p.pid; }
}
'@
$k='D:\KSP_Dev\KSP_PlayCheck'; $id=[Desk]::Run("$k\KSP_x64.exe",'-screen-fullscreen 0 -screen-width 1280 -screen-height 720 -popupwindow',$k); Set-Content D:\KSP_Dev\warm\run\pid.txt $id; "started $id"
$p=Get-Process -Id $id; $p.WaitForExit(); "game ended with $($p.ExitCode)"
