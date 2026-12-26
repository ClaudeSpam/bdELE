# Mutes every running KSP test game in the Windows mixer. Never touches the user's own game (KSP_Retooled).
Add-Type @'
using System; using System.Diagnostics; using System.Runtime.InteropServices;
[ComImport, Guid("BCDE0395-E52F-467C-8E3D-C4579291692E")] class DevEnum {}
[Guid("A95664D2-9614-4F35-A746-DE8DB63617E6"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)] interface IMMDeviceEnumerator { int a(int f, int m, out IMMDeviceCollection c); int GetDefault(int flow, int role, out IMMDevice d); }
[Guid("0BD7A1BE-7A1A-44DB-8397-CC5392387B5E"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)] interface IMMDeviceCollection { int GetCount(out int n); int Item(int i, out IMMDevice d); }
[Guid("D666063F-1587-4E43-81F1-B948E807363F"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)] interface IMMDevice { int Activate(ref Guid id, int ctx, IntPtr p, [MarshalAs(UnmanagedType.IUnknown)] out object o); }
[Guid("77AA99A0-1BD6-484F-8BC7-2C654C9A9B6F"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)] interface IMgr2 { int a(); int b(); int GetEnum(out IEnum e); }
[Guid("E2F5BB11-0570-40CA-ACDD-3AA01277DEE8"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)] interface IEnum { int GetCount(out int n); int GetSession(int i, [MarshalAs(UnmanagedType.IUnknown)] out object s); }
[Guid("bfb7ff88-7239-4fc9-8fa2-07c950be9c6d"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)] interface ICtl2 { int a(); int b(); int c(); int d(); int e(); int f(); int g(); int h(); int i(); int j(); int k(); int GetProcessId(out uint pid); }
[Guid("87CE5498-68D6-44E5-9215-6DA47EF883D8"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)] interface IVol { int a(float f, ref Guid g); int b(out float f); int SetMute(bool m, ref Guid g); int GetMute(out bool m); }
public static class Mute { public static string Go() { string log = ""; IMMDeviceCollection col; ((IMMDeviceEnumerator)new DevEnum()).a(0, 1, out col); int nd; col.GetCount(out nd);
  for (int k = 0; k < nd; k++) { IMMDevice d; col.Item(k, out d); var id = typeof(IMgr2).GUID; object o; if (d.Activate(ref id, 23, IntPtr.Zero, out o) != 0) continue; IEnum e; ((IMgr2)o).GetEnum(out e); int n; e.GetCount(out n);
    for (int i = 0; i < n; i++) { object s; e.GetSession(i, out s); uint pid; ((ICtl2)s).GetProcessId(out pid); if (pid == 0) continue; string path; try { var p = Process.GetProcessById((int)pid); if (p.ProcessName != "KSP_x64") continue; path = p.MainModule.FileName; } catch { continue; }
      if (path.IndexOf("\\KSP_Dev\\KSP_", StringComparison.OrdinalIgnoreCase) < 0 || path.IndexOf("\\KSP_Retooled\\", StringComparison.OrdinalIgnoreCase) >= 0) continue; var g = Guid.Empty; bool m; ((IVol)s).SetMute(true, ref g); ((IVol)s).GetMute(out m); log += path + " muted: " + m + "\n"; } } return log == "" ? "no test game is making sound" : log; } }
'@
[Mute]::Go()
