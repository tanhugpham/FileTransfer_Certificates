@echo off
chcp 65001 >nul
echo ================================
echo  ĐÓNG GÓI CLIENT - PORTABLE
echo ====================
echo.
echo Tạo gói Client portable để chạy trên máy khác
echo KHÔNG cần cài Visual Studio / .NET SDK
echo (Chỉ cần .NET Framework 4.7.2 - có sẵn trên Windows 10+)
echo.

cd /d "%~dp0"

REM Kiem tra ban da build chua
if not exist FileTransfer.Client\bin\Debug\FileTransfer.Client.exe (
    echo ❌ Chưa build Client!
    echo   1. Mở Visual Studio
    echo   2. Build → Rebuild Solution
    echo   3. Chạy lại file này
    pause
    exit /b
)

REM Kiem tra cert
if not exist Certificates\client.pfx (
    echo ❌ Chưa có client.pfx!
    echo   Chạy tao_certificates.bat trước
    pause
    exit /b
)

echo [1/3] Tạo thư mục đóng gói...
if exist FileTransfer_Client_Package rmdir /s /q FileTransfer_Client_Package
mkdir FileTransfer_Client_Package
mkdir FileTransfer_Client_Package\Certificates

echo [2/3] Copy file Client...
xcopy /E /Y /Q FileTransfer.Client\bin\Debug\* FileTransfer_Client_Package\ >nul
copy /Y Certificates\ca.cer FileTransfer_Client_Package\Certificates\ >nul
copy /Y Certificates\client.pfx FileTransfer_Client_Package\Certificates\ >nul

echo [3/3] Tạo file hướng dẫn...
(
echo # FileTransfer Client - Portable Package
echo.
echo ## Cách chạy:
echo.
echo 1. Mở file `FileTransfer.Client.exe.config` bằng Notepad
echo 2. Sửa dòng `^<add key="ServerHost" value="..." /^>`
echo    thành IP của máy Server,ví dụ: `10.76.52.126`
echo 3. Lưu file
echo 4. Double-click `FileTransfer.Client.exe`
echo.
echo ## Yêu cầu:
echo - Windows 10/11 ^(.NET Framework 4.7.2 đã có sẵn^)
echo - Cùng mạng WiFi/LAN với máy Server
echo - Firewall máy Server đã mở port 5000
echo.
echo ## Nếu lỗi:
echo - "Cannot find the path" → thiếu thư mục Certificates
echo - "Certificate not signed by trusted CA" → ca.cer khác với Server
echo - "Certificate CN does not match" → IP Server không có trong cert
echo   → Chạy `cap_nhat_server_cert.bat` trên máy Server
echo.
) > FileTransfer_Client_Package\HUONG_DAN.txt

echo.
echo ====================================
echo  ✅ ĐÓNG GÓI HOÀN TẤT!
echo ====================================
echo.
echo Thư mục: FileTransfer_Client_Package\
echo.
echo 📦 Cách dùng:
echo   1. Copy nguyên thư mục FileTransfer_Client_Package qua máy khác
echo      ^(USB, Google Drive, network share...^)
echo   2. Sửa FileTransfer.Client.exe.config:
echo      ServerHost = IP của máy Server ^(VD: 10.76.52.126^)
echo   3. Double-click FileTransfer.Client.exe
echo.
echo ⚠️  Máy đích KHÔNG cần cài:
echo   - Visual Studio
echo   - .NET SDK
echo   - OpenSSL
echo Chỉ cần Windows 10/11 ^(.NET Framework 4.7.2 đã có sẵn^)
echo.
pause