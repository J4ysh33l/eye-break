# Installs or updates Eye Break in a permanent folder, adds it to the Start menu, and opens it.
$ErrorActionPreference = 'Stop'

$installFolder = Join-Path $HOME 'EyeBreak'
$installedApp = Join-Path $installFolder 'EyeBreak.exe'

# Windows locks a running exe, so the old copy has to close before it can be replaced.
$runningApp = Get-Process EyeBreak -ErrorAction SilentlyContinue | Where-Object { $_.Path -eq $installedApp }
if ($runningApp) {
    $runningApp | Stop-Process
    $runningApp | Wait-Process -Timeout 10
}

New-Item -ItemType Directory -Force $installFolder | Out-Null
# Windows or antivirus can hold the file for a moment after the app closes, so try for about 10 seconds.
for ($attempt = 1; ; $attempt++) {
    try {
        Copy-Item (Join-Path $PSScriptRoot 'EyeBreak.exe') $installedApp
        break
    } catch [IO.IOException] {
        if ($attempt -eq 20) { throw }
        Start-Sleep -Milliseconds 500
    }
}

$shortcutPath = Join-Path ([Environment]::GetFolderPath('Programs')) 'Eye Break.lnk'
$shortcut = (New-Object -ComObject WScript.Shell).CreateShortcut($shortcutPath)
$shortcut.TargetPath = $installedApp
$shortcut.WorkingDirectory = $installFolder
$shortcut.Save()

# The first version started from a shortcut. Move that choice to the entry the widget's switch controls.
$oldStartupShortcut = Join-Path ([Environment]::GetFolderPath('Startup')) 'Eye Break.lnk'
$startupPrograms = 'HKCU:\Software\Microsoft\Windows\CurrentVersion\Run'
if (Test-Path $oldStartupShortcut) {
    Set-ItemProperty $startupPrograms 'Eye Break' "`"$installedApp`""
    Remove-Item $oldStartupShortcut
}

Invoke-Item $shortcutPath
Start-Sleep -Seconds 3
"Start menu:         $shortcutPath"
"Starts at sign-in:  $((Get-ItemProperty $startupPrograms).'Eye Break')"
"Old shortcut left:  $(Test-Path $oldStartupShortcut)"
"Running:            $((Get-Process EyeBreak).Path)"
