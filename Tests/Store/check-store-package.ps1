param(
    [string]$Package,
    [string]$NextPackage,
    [string]$Program,
    [string]$OtherProgram,
    [Parameter(Mandatory)] [string]$Captures
)

$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Drawing, UIAutomationClient, UIAutomationTypes
Add-Type @'
using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Text;
public static class StoreCheck
{
    public struct Bounds { public int Left, Top, Right, Bottom; }
    private delegate bool Visit(IntPtr window, IntPtr state);
    [DllImport("user32.dll")] private static extern bool EnumWindows(Visit visit, IntPtr state);
    [DllImport("user32.dll")] private static extern uint GetWindowThreadProcessId(IntPtr window, out uint process);
    [DllImport("user32.dll")] private static extern bool IsWindowVisible(IntPtr window);
    [DllImport("user32.dll")] private static extern int GetWindowTextLength(IntPtr window);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] private static extern int GetClassName(IntPtr window, StringBuilder name, int size);
    [DllImport("user32.dll")] public static extern bool GetWindowRect(IntPtr window, out Bounds bounds);
    [DllImport("user32.dll")] public static extern bool PrintWindow(IntPtr window, IntPtr context, uint flags);
    [DllImport("user32.dll")] public static extern bool PostMessage(IntPtr window, uint message, IntPtr first, IntPtr second);
    [DllImport("user32.dll")] public static extern bool IsIconic(IntPtr window);
    [DllImport("user32.dll")] public static extern bool ShowWindow(IntPtr window, int command);
    public static IntPtr[] Windows(int process, bool dialogs)
    {
        var found = new List<IntPtr>();
        EnumWindows((window, state) =>
        {
            uint owner;
            GetWindowThreadProcessId(window, out owner);
            if (owner == process && IsWindowVisible(window))
            {
                var name = new StringBuilder(64);
                GetClassName(window, name, 64);
                if (name.ToString() == "#32770" ? dialogs : !dialogs && GetWindowTextLength(window) > 0) found.Add(window);
            }
            return true;
        }, IntPtr.Zero);
        return found.ToArray();
    }
}
'@

$automation = [Windows.Automation.AutomationElement]
$identity = 'MooltyMedia.MooltyZap.Test'
$repository = Split-Path (Split-Path $PSScriptRoot -Parent) -Parent
$Captures = (New-Item -ItemType Directory -Force $Captures).FullName
$script:throughExplorer = $true
$texts = foreach ($file in 'Strings.resx', 'Strings.en.resx') {
    [xml](Get-Content "$repository\Sources\MooltyZap.Core\Localization\$file" -Raw -Encoding UTF8)
}

trap {
    try {
        Add-Type -AssemblyName System.Windows.Forms
        $screen = [Windows.Forms.SystemInformation]::VirtualScreen
        $bitmap = New-Object Drawing.Bitmap $screen.Width, $screen.Height
        [Drawing.Graphics]::FromImage($bitmap).CopyFromScreen($screen.Location, [Drawing.Point]::Empty, $screen.Size)
        $bitmap.Save((Join-Path $Captures 'failure.png'))
    }
    catch {
        "Capture d'écran impossible : $_"
    }

    Get-MooltyZap | Select-Object Id, SessionId, MainWindowTitle, Path | Format-List
    break
}

function Wait-For([string]$What, [scriptblock]$Condition, [int]$Seconds = 60) {
    $watch = [Diagnostics.Stopwatch]::StartNew()
    while ($watch.Elapsed.TotalSeconds -lt $Seconds) {
        $result = & $Condition
        if ($result) { return $result }
        Start-Sleep -Milliseconds 300
    }
    throw "Délai dépassé : $What"
}

function Assert([string]$What, $Condition) {
    if (-not $Condition) { throw "ÉCHEC : $What" }
    "OK : $What"
}

function Get-Label([string]$Key) { @($texts | ForEach-Object { $_.SelectSingleNode("//data[@name='$Key']/value").InnerText }) }

function Get-MooltyZap { @(Get-Process MooltyZap -ErrorAction SilentlyContinue | Where-Object { $_.Path -like "$script:folder\*" }) }

function Start-MooltyZap {
    if (-not $Package) { Start-Process $Program; return }
    if ($script:throughExplorer) { Start-Process explorer.exe "shell:AppsFolder\$($script:family)!MooltyZap"; return }
    Invoke-CommandInDesktopPackage -PackageFamilyName $script:family -AppId MooltyZap -Command "$script:folder\MooltyZap.exe"
}

function Get-MainWindow($Process) { [StoreCheck]::Windows($Process.Id, $false)[0] }

function Get-Root($Process) { $automation::FromHandle((Get-MainWindow $Process)) }

function Get-Elements($Root, [string]$Type) {
    $condition = New-Object Windows.Automation.PropertyCondition $automation::ControlTypeProperty, ([Windows.Automation.ControlType]::$Type)
    @($Root.FindAll('Descendants', $condition) | Where-Object { -not $_.Current.IsOffscreen })
}

function Find-Button($Process, [string]$Key) {
    $names = Get-Label $Key
    Get-Elements (Get-Root $Process) 'Button' | Where-Object { $_.Current.Name -in $names -and $_.Current.IsEnabled } | Select-Object -First 1
}

function Invoke-Button($Process, [string]$Key) {
    $button = Wait-For "le bouton $Key" { Find-Button $Process $Key } 20
    $button.GetCurrentPattern([Windows.Automation.InvokePattern]::Pattern).Invoke()
}

function Wait-Window([string]$Key) {
    $process = Wait-For 'la fenêtre de MooltyZap' {
        Get-MooltyZap | Where-Object { [StoreCheck]::Windows($_.Id, $false).Count -gt 0 } | Select-Object -First 1
    }
    Wait-For "l'écran attendu ($Key)" { Find-Button $process $Key } | Out-Null
    Start-Sleep 2
    $process
}

function Save-Capture($Process, [string]$Name) {
    $window = Get-MainWindow $Process
    $bounds = New-Object StoreCheck+Bounds
    [StoreCheck]::GetWindowRect($window, [ref]$bounds) | Out-Null
    $bitmap = New-Object Drawing.Bitmap ($bounds.Right - $bounds.Left), ($bounds.Bottom - $bounds.Top)
    $graphics = [Drawing.Graphics]::FromImage($bitmap)
    $context = $graphics.GetHdc()
    [StoreCheck]::PrintWindow($window, $context, 2) | Out-Null
    $graphics.ReleaseHdc($context)
    $graphics.Dispose()
    $bitmap.Save((Join-Path $Captures "$Name.png"))
    $bitmap.Dispose()
}

function Assert-Scores($Process, [string]$When) {
    Invoke-Button $Process 'Nav_Scores'
    Start-Sleep 2
    $pattern = '^(Parties :|Games:)\s*1\b.*\b10\b'
    $found = @(Get-Elements (Get-Root $Process) 'Text' | Where-Object { $_.Current.Name -match $pattern }).Count -gt 0
    Assert "la partie jouée est là, $When" $found
    Invoke-Button $Process 'Nav_Back'
    Wait-For "l'accueil" { Find-Button $Process 'Home_Play' } | Out-Null
}

function Close-MooltyZap($Process) {
    [StoreCheck]::PostMessage((Get-MainWindow $Process), 0x10, [IntPtr]::Zero, [IntPtr]::Zero) | Out-Null
    if (-not $Process.WaitForExit(20000)) { throw 'MooltyZap ne se ferme pas.' }
}

if ($Package) {
    Add-AppxPackage $Package
    $installed = Get-AppxPackage $identity
    $script:family = $installed.PackageFamilyName
    $script:folder = $installed.InstallLocation
    $data = "$env:LOCALAPPDATA\Packages\$family\LocalState"
    $copies = Join-Path ([Environment]::GetFolderPath('MyDocuments')) 'MooltyZap'
    Assert "installé en version $($installed.Version)" $installed
}
else {
    $script:folder = Split-Path $Program -Parent
    $data = if ($env:MooltyZap__DataDirectory) { $env:MooltyZap__DataDirectory } else { $folder }
    $copies = $env:MooltyZap__BackupDirectory
}

Start-MooltyZap
if ($Package) {
    try {
        Wait-For 'le lancement par le menu Démarrer' { (Get-MooltyZap).Count -gt 0 } 30 | Out-Null
    }
    catch {
        'ATTENTION : lancement par le menu Démarrer impossible ici, lancement direct dans le paquet.'
        $script:throughExplorer = $false
        Start-MooltyZap
    }
}

$process = Wait-For 'la fenêtre de MooltyZap' { Get-MooltyZap | Where-Object { [StoreCheck]::Windows($_.Id, $false).Count -gt 0 } | Select-Object -First 1 }
$name = Wait-For 'le nom du premier profil' { Get-Elements (Get-Root $process) 'Edit' | Where-Object { $_.Current.Name -in (Get-Label 'Profile_Name') } | Select-Object -First 1 }
Assert 'la base est dans le dossier prévu' (Test-Path "$data\mooltyzap.db")
if ($Package) { Assert 'rien dans AppData\Local\MooltyMedia' (-not (Test-Path "$env:LOCALAPPDATA\MooltyMedia\MooltyZap")) }
Save-Capture $process '1-welcome'
$name.GetCurrentPattern([Windows.Automation.ValuePattern]::Pattern).SetValue('Alex')
Invoke-Button $process 'Welcome_Start'
Wait-For "l'accueil" { Find-Button $process 'Home_Play' } | Out-Null
Start-Sleep 2
Save-Capture $process '2-home'

Invoke-Button $process 'Home_Play'
foreach ($round in 1..10) {
    Invoke-Button $process 'Game_Skip'
    Invoke-Button $process $(if ($round -lt 10) { 'Card_Next' } else { 'Card_Summary' })
}

Wait-For 'le bilan' { Find-Button $process 'Summary_Replay' } | Out-Null
Start-Sleep 1
Save-Capture $process '3-summary'
Invoke-Button $process 'Nav_Back'
Wait-For "l'accueil" { Find-Button $process 'Home_Play' } | Out-Null
Assert-Scores $process 'après la partie'
if ($copies) { Wait-For 'la copie automatique' { @(Get-ChildItem "$copies\*.mooltyzap-backup" -ErrorAction SilentlyContinue).Count -eq 1 } 15 | Out-Null }

Start-MooltyZap
Start-Sleep 5
Assert 'une seule fenêtre après un deuxième lancement' (@(Get-MooltyZap).Count -eq 1)

if ($OtherProgram) {
    $window = Get-MainWindow $process
    [StoreCheck]::ShowWindow($window, 6) | Out-Null
    Start-Sleep 1
    Assert 'la fenêtre est réduite' ([StoreCheck]::IsIconic($window))
    $other = Start-Process $OtherProgram -PassThru
    Assert "une autre installation de MooltyZap ne s'ouvre pas en plus" ($other.WaitForExit(20000))
    Assert 'elle ramène la fenêtre réduite' (@(Get-MooltyZap).Count -eq 1 -and -not [StoreCheck]::IsIconic($window))
}

Invoke-Button $process 'Nav_Settings'
Start-Sleep 2
$updates = @(Get-Elements (Get-Root $process) 'CheckBox' | Where-Object { $_.Current.Name -in (Get-Label 'Settings_Updates') })
Assert 'le réglage des mises à jour est affiché seulement hors du Store' ($updates.Count -eq $(if ($Package) { 0 } else { 1 }))
$titles = @((Get-Root $process).FindAll('Descendants', [Windows.Automation.Condition]::TrueCondition) | Where-Object { $_.Current.Name -in (Get-Label 'Backup_DocumentsTitle') })
Assert 'la copie de secours est affichée seulement si elle existe' (($titles.Count -gt 0) -eq [bool]$copies)
Save-Capture $process '4-settings'
Invoke-Button $process 'Nav_Back'
Close-MooltyZap $process

if ($OtherProgram) {
    $other = Start-Process $OtherProgram -PassThru
    Wait-For "la fenêtre de l'autre installation" { [StoreCheck]::Windows($other.Id, $false).Count -gt 0 } | Out-Null
    Start-Sleep 3
    Start-MooltyZap
    Start-Sleep 5
    Assert "MooltyZap ne s'ouvre pas en plus d'une autre installation" (@(Get-MooltyZap).Count -eq 0 -and -not $other.HasExited)
    Close-MooltyZap $other
}

if ($NextPackage) {
    Add-AppxPackage $NextPackage
    $installed = Get-AppxPackage $identity
    $script:folder = $installed.InstallLocation
    Start-MooltyZap
    $process = Wait-Window 'Home_Play'
    Assert "mis à jour en version $($installed.Version)" $installed
    Assert-Scores $process 'après la mise à jour'
    Close-MooltyZap $process
}

if ($copies) {
    if ($Package) {
        Remove-AppxPackage (Get-AppxPackage $identity).PackageFullName
        Wait-For 'la désinstallation complète' { -not (Get-AppxPackage $identity) -and -not (Test-Path "$data\mooltyzap.db") } | Out-Null
        Assert 'désinstallé, la copie automatique est restée dans les Documents' (@(Get-ChildItem "$copies\*.mooltyzap-backup").Count -eq 1)
        Add-AppxPackage $(if ($NextPackage) { $NextPackage } else { $Package })
        $script:folder = (Get-AppxPackage $identity).InstallLocation
    }
    else {
        $env:MooltyZap__DataDirectory = "$data-reinstalled"
    }

    Start-MooltyZap
    $process = Wait-Window 'Restore_Accept'
    Save-Capture $process '5-restore'
    Invoke-Button $process 'Restore_Accept'
    Wait-For "l'accueil" { Find-Button $process 'Home_Play' } | Out-Null
    Start-Sleep 2
    Assert-Scores $process 'après une réinstallation'
    Save-Capture $process '6-restored'
    Close-MooltyZap $process
    if ($Package) { Remove-AppxPackage (Get-AppxPackage $identity).PackageFullName }
}
