@echo off
cd /d "%~dp0"
"%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /nologo /reference:System.Web.Extensions.dll /target:winexe /platform:x64 /optimize+ /codepage:65001 /resource:stations.gz,stations.gz /resource:browse.gz,browse.gz /resource:LICENSE.ipod-js,LICENSE.ipod-js /resource:locales.tsv,locales.tsv /resource:src\assets\fallback-covers.gz,fallback-covers.gz /out:radioPod.exe src\*.cs
if errorlevel 1 exit /b 1
