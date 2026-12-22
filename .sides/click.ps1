# Two real processes of the desktop sample, as a person meets them: the app is open, and a click in another
# program starts it again with a link. What the open window does is read from Windows.
param([string]$Exe, [string]$Side)
$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Windows.Forms, System.Drawing
Add-Type @'
using System; using System.Runtime.InteropServices;
public static class W {
  [DllImport("user32.dll", CharSet = CharSet.Unicode)] public static extern IntPtr FindWindowExW(IntPtr p, IntPtr a, string c, string n);
  [DllImport("user32.dll")] public static extern bool IsIconic(IntPtr h);
  [DllImport("user32.dll")] public static extern bool IsZoomed(IntPtr h);
  [DllImport("user32.dll")] public static extern IntPtr GetForegroundWindow();
  [DllImport("user32.dll")] public static extern bool ShowWindow(IntPtr h, int c);
  [DllImport("user32.dll")] public static extern bool SetCursorPos(int x, int y);
  [DllImport("user32.dll")] public static extern void mouse_event(uint f, uint x, uint y, uint d, UIntPtr e);
  [DllImport("user32.dll")] public static extern uint GetWindowThreadProcessId(IntPtr h, out uint p);
  [DllImport("ntdll.dll")] public static extern int NtSuspendProcess(IntPtr h);
  [DllImport("ntdll.dll")] public static extern int NtResumeProcess(IntPtr h);
  public static IntPtr Of(int process, string c) {
    for (var h = FindWindowExW(IntPtr.Zero, IntPtr.Zero, c, null); h != IntPtr.Zero; h = FindWindowExW(IntPtr.Zero, h, c, null)) {
      GetWindowThreadProcessId(h, out var p); if (p == process) return h;
    }
    return IntPtr.Zero;
  }
}
'@
function Open([string]$link) {
  $info = [System.Diagnostics.ProcessStartInfo]::new($Exe)
  $info.UseShellExecute = $false; $info.CreateNoWindow = $true; $info.RedirectStandardOutput = $true
  $info.WorkingDirectory = Split-Path $Exe
  if ($link) { $info.ArgumentList.Add($link) }
  [System.Diagnostics.Process]::Start($info)
}
function Pump([int]$ms, [scriptblock]$until) {
  $clock = [System.Diagnostics.Stopwatch]::StartNew()
  while ($clock.ElapsedMilliseconds -lt $ms) {
    [System.Windows.Forms.Application]::DoEvents(); Start-Sleep -Milliseconds 20
    if ($until -and (& $until)) { return $true }
  }
  return $false
}
$class = 'EQPhoton.' + [IO.Path]::GetFileNameWithoutExtension($Exe)
$app = Open $null
if (-not (Pump 60000 { [W]::Of($app.Id, $class) -ne [IntPtr]::Zero })) { throw 'the app opened no window' }
Pump 3000 $null | Out-Null
$window = [W]::Of($app.Id, $class)

$script:second = $null
$form = [System.Windows.Forms.Form]::new(); $form.Text = 'A page with a link'
$form.StartPosition = 'Manual'; $form.Location = [System.Drawing.Point]::new(40, 40); $form.Size = [System.Drawing.Size]::new(500, 300)
$button = [System.Windows.Forms.Button]::new(); $button.Dock = 'Fill'; $button.Text = 'Open in the app'
$button.Add_Click({ $script:second = Open 'equantic-studio://activate?code=secret' })
$form.Controls.Add($button); $form.Show()

function Click-The-Link([string]$case) {
  $script:second = $null
  $form.TopMost = $true; $form.Activate(); Pump 400 $null | Out-Null; $form.TopMost = $false
  $at = $form.PointToScreen([System.Drawing.Point]::new(200, 100))
  [W]::SetCursorPos($at.X, $at.Y) | Out-Null; Pump 100 $null | Out-Null
  [W]::mouse_event(2, 0, 0, 0, [UIntPtr]::Zero); [W]::mouse_event(4, 0, 0, 0, [UIntPtr]::Zero)
  if (-not (Pump 5000 { $script:second -ne $null })) { throw "$case`: the click started nothing" }
}
function Read-It([string]$case) {
  $before = "iconic=$([W]::IsIconic($window)) front=$([W]::GetForegroundWindow() -eq $window)"
  $clock = [System.Diagnostics.Stopwatch]::StartNew()
  Click-The-Link $case
  $ended = Pump 25000 { $script:second.HasExited }
  Pump 700 $null | Out-Null
  "SIDE $Side | $case | before: $before | after: iconic=$([W]::IsIconic($window)) front=$([W]::GetForegroundWindow() -eq $window) maximized=$([W]::IsZoomed($window)) | the second process ended=$ended"
  if (-not $ended) { $script:second.Kill() }
}

[W]::ShowWindow($window, 6) | Out-Null; Pump 700 $null | Out-Null
Read-It 'minimized'
Read-It 'behind another window'
[W]::ShowWindow($window, 3) | Out-Null; Pump 700 $null | Out-Null
[W]::ShowWindow($window, 6) | Out-Null; Pump 700 $null | Out-Null
Read-It 'maximized, then minimized'

[W]::ShowWindow($window, 9) | Out-Null; Pump 700 $null | Out-Null
[W]::NtSuspendProcess($app.Handle) | Out-Null
$clock = [System.Diagnostics.Stopwatch]::StartNew()
Click-The-Link 'the app is stuck'
$opened = Pump 25000 { [W]::Of($script:second.Id, $class) -ne [IntPtr]::Zero }
$took = $clock.Elapsed.TotalSeconds.ToString('F1')
[W]::NtResumeProcess($app.Handle) | Out-Null
if (-not $script:second.HasExited) { $script:second.Kill() }
$said = ($script:second.StandardOutput.ReadToEnd() -split "`n" | Where-Object { $_ -match 'window already open|secret' }) -join ' / '
"SIDE $Side | the app is stuck | the second process opened a window of its own=$opened after $took s | it said: $said"
$app.Kill(); $form.Close()
