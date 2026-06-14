@echo off
chcp 65001 >nul
echo ====================================
echo  KIEM TRA CERTIFICATES TRUOC KHI BUILD
echo ====================================
echo.

cd /d "%~dp0"

echo [1] Kiem tra thu muc Certificates...
if not exist Certificates (
    echo ❌ KHONG tim thay thu muc Certificates!
    echo.
    echo Nguyen nhan: Ban chua chay tao_certificates.bat
    echo.
    echo Cach fix:
    echo   1. Chay: tao_certificates.bat
    echo   2. Chay lai: kiem_tra_certificates.bat
    echo   3. Build project
    goto :end
)
echo ✅ Thu muc Certificates ton tai.

echo [2] Kiem tra file server.pfx...
if not exist Certificates\server.pfx (
    echo ❌ KHONG tim thay Certificates\server.pfx!
    echo.
    echo Nguyen nhan: Ban chua tao Server certificate.
    echo.
    echo Cach fix: Chay tao_certificates.bat
    goto :end
)
echo ✅ Certificates\server.pfx ton tai.

echo [3] Kiem tra file client.pfx...
if not exist Certificates\client.pfx (
    echo ❌ KHONG tim thay Certificates\client.pfx!
    echo.
    echo Nguyen nhan: Ban chua tao Client certificate.
    echo.
    echo Cach fix: Chay tao_certificates.bat
    goto :end
)
echo ✅ Certificates\client.pfx ton tai.

echo [4] Kiem tra file ca.cer...
if not exist Certificates\ca.cer (
    echo ❌ KHONG tim thay Certificates\ca.cer!
    echo.
    echo Cach fix: Chay tao_certificates.bat
    goto :end
)
echo ✅ Certificates\ca.cer ton tai.

echo [5] Kiem tra dung luong file .pfx...
for %%F in (Certificates\server.pfx) do set "server_size=%%~zF"
for %%F in (Certificates\client.pfx) do set "client_size=%%~zF"

if %server_size% LSS 500 (
    echo ⚠️ server.pfx qua nho (%server_size% bytes). Co the bi loi.
) else (
    echo ✅ server.pfx: %server_size% bytes
)
if %client_size% LSS 500 (
    echo ⚠️ client.pfx qua nho (%client_size% bytes). Co the bi loi.
) else (
    echo ✅ client.pfx: %client_size% bytes
)

echo.
echo ====================================
echo  ✅ TAT CA FILE CERTIFICATE OK
echo ====================================
echo.
echo Buoc tiep theo:
echo   1. Build project:
echo      dotnet build FileTransfer.Server
echo.
echo   2. Chay Server:
echo      FileTransfer.Server\bin\Debug\FileTransfer.Server.exe
echo.
echo   3. Chay Client (mo Visual Studio, build, chay)
echo.
goto :eof

:end
echo.
echo ====================================
echo  ❌ CO LOI - CAN CHAY LAI
echo ====================================
echo.
echo Cac buoc can thuc hien:
echo   1. Chay: tao_certificates.bat
echo   2. Chay lai: kiem_tra_certificates.bat
echo   3. Build: dotnet build FileTransfer.Server
echo.
pause