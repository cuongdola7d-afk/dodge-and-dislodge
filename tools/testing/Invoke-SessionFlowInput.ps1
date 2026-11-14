param([Parameter(Mandatory=$true)][int]$PlayerProcessId,[int]$EditorProcessId=5204,[Parameter(Mandatory=$true)][string]$EvidenceFolder)
$ErrorActionPreference='Stop'
Add-Type @'
using System;using System.Runtime.InteropServices;
public static class SessionFlowNativeInput {
 delegate bool WindowProc(IntPtr h,IntPtr l);
 [DllImport("user32.dll")]static extern bool EnumWindows(WindowProc callback,IntPtr l);
 [DllImport("user32.dll")]static extern uint GetWindowThreadProcessId(IntPtr h,out uint process);
 [DllImport("user32.dll")]static extern int GetWindowTextLength(IntPtr h);
 public static IntPtr FindWindow(int process){IntPtr found=IntPtr.Zero;EnumWindows((h,l)=>{uint owner;GetWindowThreadProcessId(h,out owner);if(owner==(uint)process&&GetWindowTextLength(h)>0){found=h;return false;}return true;},IntPtr.Zero);return found;}
 [DllImport("user32.dll")]public static extern bool ShowWindowAsync(IntPtr h,int n);
 [DllImport("user32.dll")]public static extern bool SetForegroundWindow(IntPtr h);
 [DllImport("user32.dll")]public static extern IntPtr GetForegroundWindow();
 [DllImport("kernel32.dll")]static extern uint GetCurrentThreadId();
 [DllImport("user32.dll")]static extern bool AttachThreadInput(uint a,uint b,bool attach);
 [DllImport("user32.dll")]static extern bool BringWindowToTop(IntPtr h);
 public static void Activate(IntPtr window){
  uint process;uint foreground=GetWindowThreadProcessId(GetForegroundWindow(),out process),thread=GetCurrentThreadId();
  bool attached=foreground!=thread&&AttachThreadInput(thread,foreground,true);
  try{ShowWindowAsync(window,9);BringWindowToTop(window);SetForegroundWindow(window);}finally{if(attached)AttachThreadInput(thread,foreground,false);}
 }
 [DllImport("user32.dll")]static extern uint SendInput(uint n,INPUT[] input,int size);
 [StructLayout(LayoutKind.Sequential)]struct KEY {public ushort vk,scan;public uint flags,time;public UIntPtr extra;}
 [StructLayout(LayoutKind.Explicit,Size=32)]struct UNION {[FieldOffset(0)]public KEY key;}
 [StructLayout(LayoutKind.Sequential)]struct INPUT {public uint type;public UNION data;}
 public static void Key(bool down){var input=new INPUT{type=1,data=new UNION{key=new KEY{scan=0x11,flags=down?8u:10u}}};if(SendInput(1,new[]{input},Marshal.SizeOf(typeof(INPUT)))!=1)throw new Exception("SendInput rejected");}
}
'@
$originalForeground=[SessionFlowNativeInput]::GetForegroundWindow()
try {
 foreach($peer in @(@{Id=$PlayerProcessId;Role='guest'},@{Id=$EditorProcessId;Role='host'})) {
  $process=Get-Process -Id $peer.Id
  $window=$process.MainWindowHandle
  if($window -eq [IntPtr]::Zero){$window=[SessionFlowNativeInput]::FindWindow($peer.Id)}
  if($window -eq [IntPtr]::Zero){throw ('No interactive window for '+$peer.Role)}
  [SessionFlowNativeInput]::ShowWindowAsync($window,9)|Out-Null
  [SessionFlowNativeInput]::Activate($window)
  if([SessionFlowNativeInput]::GetForegroundWindow() -ne $window){$shell=New-Object -ComObject WScript.Shell;$null=$shell.AppActivate($peer.Id)}
  Start-Sleep -Milliseconds 400
  if([SessionFlowNativeInput]::GetForegroundWindow() -ne $window){throw ('Focus was not granted for '+$peer.Role+'; no key was sent')}
  Add-Content -LiteralPath (Join-Path $EvidenceFolder 'native-input.log') -Value ((Get-Date).ToUniversalTime().ToString('O')+' '+$peer.Role+' foreground confirmed; scripted OS W down')
  try{[SessionFlowNativeInput]::Key($true);Start-Sleep -Milliseconds 1250}finally{[SessionFlowNativeInput]::Key($false)}
  Start-Sleep -Milliseconds 400
  if(-not (Test-Path -LiteralPath (Join-Path $EvidenceFolder ($peer.Role+'-input-ok')))){throw ('No movement/input confirmation from '+$peer.Role)}
 }
}finally{[SessionFlowNativeInput]::SetForegroundWindow($originalForeground)|Out-Null}
