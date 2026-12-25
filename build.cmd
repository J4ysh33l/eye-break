@echo off
rem Uses the C# compiler that ships with Windows, so nothing needs installing.
cd /d "%~dp0"
set NET=%WINDIR%\Microsoft.NET\Framework64\v4.0.30319
"%NET%\csc.exe" /nologo /out:Tests.exe Settings.cs BreakSchedule.cs Tests.cs || exit /b 1
.\Tests.exe || exit /b 1
del Tests.exe
"%NET%\csc.exe" /nologo /target:winexe /out:EyeBreak.exe /win32icon:EyeBreak.ico /resource:Widget.xaml /lib:"%NET%\WPF" /r:PresentationFramework.dll /r:PresentationCore.dll /r:WindowsBase.dll /r:System.Xaml.dll Settings.cs BreakSchedule.cs Autostart.cs Widget.cs Program.cs || exit /b 1
echo Built EyeBreak.exe
