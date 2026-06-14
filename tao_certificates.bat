@echo off
setlocal enabledelayedexpansion
chcp 65001 >nul
echo ====================================
echo  TAO CERTIFICATES CHO DU AN
echo ====================================
echo.
echo Password mac dinh:
echo   - Server PFX: Server123!
echo   - Client PFX: Client123!
echo.
echo (Khop voi App.config)
echo.

cd /d "%~dp0"

if not exist Certificates mkdir Certificates
cd Certificates

echo [1/7] Tao CA private key...
openssl genrsa -out ca-key.pem 2048
if %ERRORLEVEL% neq 0 (
    echo ❌ Loi tao CA key! Kiem tra OpenSSL.
    pause & exit /b
)

echo [2/7] Tao CA certificate...
openssl req -x509 -new -nodes -key ca-key.pem -sha256 -days 3650 ^
    -out ca-cert.pem ^
    -subj "/C=VN/ST=HCM/L=HCM City/O=FileTransfer/CN=FileTransferCA"
if %ERRORLEVEL% neq 0 (
    echo ❌ Loi tao CA cert! & pause & exit /b
)

echo [3/7] Xuat CA .cer...
openssl x509 -in ca-cert.pem -outform DER -out ca.cer

echo [4/7] Tao Server certificate (pass: Server123!)...
openssl genrsa -out server-key.pem 2048
if %ERRORLEVEL% neq 0 (echo ❌ Loi! & pause & exit /b)

openssl req -new -key server-key.pem -out server.csr ^
    -subj "/C=VN/ST=HCM/L=HCM City/O=FileTransfer/CN=127.0.0.1"

REM Lay hostname
for /f "tokens=*" %%a in ('hostname') do set "HOSTNAME=%%a"

REM Lay tat ca IPv4
set "IP_LIST="
for /f "tokens=2 delims=:" %%a in ('ipconfig ^| findstr IPv4') do (
    set "ip=%%a"
    set "ip=!ip: =!"
    if not "!ip!"=="127.0.0.1" (
        if defined IP_LIST (set "IP_LIST=!IP_LIST!,IP:!ip!") else (set "IP_LIST=IP:!ip!")
    )
)

echo authorityKeyIdentifier=keyid,issuer> server.ext
echo basicConstraints=CA:FALSE>> server.ext
echo keyUsage=digitalSignature,keyEncipherment>> server.ext
echo extendedKeyUsage=serverAuth>> server.ext
echo subjectAltName=IP:127.0.0.1,DNS:localhost,%IP_LIST%,DNS:%HOSTNAME%>> server.ext

echo subjectAltName=IP:127.0.0.1,DNS:localhost,%IP_LIST%,DNS:%HOSTNAME%

openssl x509 -req -in server.csr -CA ca-cert.pem -CAkey ca-key.pem ^
    -CAcreateserial -out server-cert.pem -days 365 -sha256 -extfile server.ext
if %ERRORLEVEL% neq 0 (echo ❌ Loi ky Server cert! & pause & exit /b)

openssl pkcs12 -export -in server-cert.pem -inkey server-key.pem ^
    -out server.pfx -passout pass:Server123!
if %ERRORLEVEL% neq 0 (echo ❌ Loi tao server.pfx! & pause & exit /b)

echo [5/7] Tao Client certificate (pass: Client123!)...
openssl genrsa -out client-key.pem 2048
openssl req -new -key client-key.pem -out client.csr ^
    -subj "/C=VN/ST=HCM/L=HCM City/O=FileTransfer/CN=FileTransferClient"
echo authorityKeyIdentifier=keyid,issuer> client.ext
echo basicConstraints=CA:FALSE>> client.ext
echo keyUsage=digitalSignature,keyEncipherment>> client.ext
echo extendedKeyUsage=clientAuth>> client.ext

openssl x509 -req -in client.csr -CA ca-cert.pem -CAkey ca-key.pem ^
    -CAcreateserial -out client-cert.pem -days 365 -sha256 -extfile client.ext
if %ERRORLEVEL% neq 0 (echo ❌ Loi ky Client cert! & pause & exit /b)

openssl pkcs12 -export -in client-cert.pem -inkey client-key.pem ^
    -out client.pfx -passout pass:Client123!
if %ERRORLEVEL% neq 0 (echo ❌ Loi tao client.pfx! & pause & exit /b)

echo [6/7] Xoa file tam...
del server.csr client.csr 2>nul

echo [7/7] ✅ HOAN TAT!
echo.
echo ====================================
echo  THONG TIN CERTIFICATES
echo ====================================
echo  CA certificate:  ca.cer
echo  Server PFX:      server.pfx (pass: Server123!)
echo  Client PFX:      client.pfx (pass: Client123!)
echo.
echo  subjectAltName:
echo    IP:127.0.0.1, DNS:localhost, %IP_LIST%, DNS:%HOSTNAME%
echo.
echo ====================================
echo  🛑 BUOC TIEP THEO:
echo ====================================
echo  1. Build lai: dotnet build FileTransfer.Server
echo  2. Chay Server
echo  3. Copy ca.cer sang may Client
echo  4. Build lai Client trong Visual Studio
echo.
pause
endlocal