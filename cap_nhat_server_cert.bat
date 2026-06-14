@echo off
setlocal enabledelayedexpansion
chcp 65001 >nul
echo ==========================================
echo  CAP NHAT SERVER CERTIFICATE - IP MOI
echo ==========================================
echo.
echo Giu nguyen CA cu. Chi tao lai Server cert.
echo Client KHONG can cap nhat (ca.er khong doi)
echo.

cd /d "%~dp0"\Certificates

REM Kiem tra CA cu ton tai khong
if not exist ca-cert.pem (
    echo ❌ KHONG tim thay CA cu! Chay tao_certificates.bat truoc.
    pause
    exit /b
)

echo [1/3] Lay danh sach IP hien tai...
set "IP_LIST="
for /f "tokens=2 delims=:" %%a in ('ipconfig ^| findstr IPv4') do (
    set "ip=%%a"
    set "ip=!ip: =!"
    if not "!ip!"=="127.0.0.1" (
        if defined IP_LIST (set "IP_LIST=!IP_LIST!,IP:!ip!") else (set "IP_LIST=IP:!ip!")
    )
)

REM Lay hostname
for /f "tokens=*" %%a in ('hostname') do set "HOSTNAME=%%a"

echo IP hien tai: !IP_LIST!
echo Hostname: %HOSTNAME%

echo [2/3] Tao lai server.ext voi IP moi...
echo authorityKeyIdentifier=keyid,issuer> server.ext
echo basicConstraints=CA:FALSE>> server.ext
echo keyUsage=digitalSignature,keyEncipherment>> server.ext
echo extendedKeyUsage=serverAuth>> server.ext
echo subjectAltName=IP:127.0.0.1,DNS:localhost,%IP_LIST%,DNS:%HOSTNAME%>> server.ext

echo subjectAltName=IP:127.0.0.1,DNS:localhost,%IP_LIST%,DNS:%HOSTNAME%

echo [3/3] Tao lai Server certificate (ky boi CA cu)...
openssl genrsa -out server-key.pem 2048 2>nul
openssl req -new -key server-key.pem -out server.csr -subj "/C=VN/ST=HCM/L=HCM City/O=FileTransfer/CN=127.0.0.1" 2>nul
openssl x509 -req -in server.csr -CA ca-cert.pem -CAkey ca-key.pem -CAcreateserial -out server-cert.pem -days 365 -sha256 -extfile server.ext
openssl pkcs12 -export -in server-cert.pem -inkey server-key.pem -out server.pfx -passout pass:Server123! 2>nul

del server.csr 2>nul

echo.
echo ==========================================
echo  ✅ HOAN TAT!
echo ==========================================
echo.
echo subjectAltName da duoc cap nhat:
echo   IP:127.0.0.1, DNS:localhost, %IP_LIST%, DNS:%HOSTNAME%
echo.
echo 🛑 BAT BUOC: Build lai Server
echo   dotnet build FileTransfer.Server
echo.
echo ✅ Client KHONG can cap nhat (ca.er giong cu)
echo.
pause
endlocal