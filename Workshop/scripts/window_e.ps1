# like hidden_e.ps1 but with a real window, on a desktop of its own that nobody sees: the UI is drawn, so it can be photographed
param([string]$Ksp,[int]$Timeout=300)
& 'D:\KSP_Dev\quiet.ps1' $Ksp   # test games make no sound
Add-Type @'
using System; using System.Runtime.InteropServices;
public static class Desk {
  [StructLayout(LayoutKind.Sequential, CharSet=CharSet.Unicode)] struct SI { public int cb; public string r, desk, title; public int x,y,xs,ys,xc,yc,fill,flags; public short show, cb2; public IntPtr r2,i,o,e; }
  [StructLayout(LayoutKind.Sequential)] struct PI { public IntPtr p,t; public int pid,tid; }
  [DllImport("user32.dll", CharSet=CharSet.Unicode, SetLastError=true)] static extern IntPtr CreateDesktopW(string n, IntPtr a, IntPtr b, int f, uint acc, IntPtr s);
  [DllImport("kernel32.dll", CharSet=CharSet.Unicode, SetLastError=true)] static extern bool CreateProcessW(string app, string cmd, IntPtr a, IntPtr b, bool inh, uint fl, IntPtr env, string dir, ref SI si, out PI pi);
  static IntPtr d;
  public static int Run(string exe, string args, string dir) { d = CreateDesktopW("ele_test", IntPtr.Zero, IntPtr.Zero, 0, 0x10000000, IntPtr.Zero); if (d == IntPtr.Zero) throw new Exception("desktop " + Marshal.GetLastWin32Error()); var s = new SI(); s.cb = Marshal.SizeOf(typeof(SI)); s.desk = "ele_test"; PI p; if (!CreateProcessW(exe, "\"" + exe + "\" " + args, IntPtr.Zero, IntPtr.Zero, false, 0x4000, IntPtr.Zero, dir, ref s, out p)) throw new Exception("start " + Marshal.GetLastWin32Error()); return p.pid; }
}
'@
$id=[Desk]::Run("$Ksp\KSP_x64.exe",'-screen-fullscreen 0 -screen-width 1920 -screen-height 1080 -popupwindow',$Ksp); $p=Get-Process -Id $id; $s=Get-Date; $st='timeout'
while(((Get-Date)-$s).TotalSeconds -lt $Timeout){ Start-Sleep 2; $p.Refresh(); if($p.HasExited){$st='exited';break}; if((Test-Path "$Ksp\eletest_out.txt") -and (Select-String -Path "$Ksp\eletest_out.txt" -Pattern ALLDONE -Quiet)){$st='done';break} }
"STATE $st after $([int]((Get-Date)-$s).TotalSeconds)s"; if(-not $p.HasExited){ Stop-Process -Id $id -Force }
