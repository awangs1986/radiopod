@echo off
cd /d "%~dp0"
"%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /nologo /reference:System.Web.Extensions.dll /target:winexe /optimize+ /codepage:65001 /resource:stations.gz /resource:browse.gz /resource:LICENSE.ipod-js /resource:locales.tsv /resource:src\assets\fallback-covers.gz,fallback-covers.gz /out:radioPod.exe src\*.cs
