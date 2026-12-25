@echo off
cd /d "%~dp0.."
"%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /nologo /target:exe /main:MetadataChecks /codepage:65001 /reference:System.Web.Extensions.dll /resource:stations.gz /resource:browse.gz /resource:locales.tsv /resource:src\assets\fallback-covers.gz,fallback-covers.gz /out:Check.exe src\*.cs checks\*.cs
if errorlevel 1 exit /b 1
Check.exe %*
