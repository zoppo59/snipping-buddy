@echo off
rem Baut snipping-buddy.exe mit dem C#-Compiler, der bei Windows dabei ist.
"%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /nologo /utf8output /codepage:65001 /target:winexe "/win32icon:%~dp0icon.ico" /r:System.Windows.Forms.dll /r:System.Drawing.dll /r:Microsoft.CSharp.dll "/out:%~dp0snipping-buddy.exe" "%~dp0snipping-buddy.cs"
if errorlevel 1 (echo Fehler beim Bauen. & exit /b 1)
echo Fertig: snipping-buddy.exe
