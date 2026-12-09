@echo off
set "LOG=%~dp0control.log"
echo ==== %date% %time% ==== > "%LOG%"
echo ---- Control inteligente de aplicaciones (0=desactivado 1=activado 2=evaluacion) ---- >> "%LOG%"
reg query "HKLM\SYSTEM\CurrentControlSet\Control\CI\Policy" /v VerifiedAndReputablePolicyState >> "%LOG%" 2>&1
echo ---- Politicas de organizacion (WDAC) ---- >> "%LOG%"
dir /b "%SystemRoot%\System32\CodeIntegrity\CiPolicies\Active" >> "%LOG%" 2>&1
reg query "HKLM\SOFTWARE\Policies\Microsoft\Windows\DeviceGuard" >> "%LOG%" 2>&1
echo ==== FIN ==== >> "%LOG%"
