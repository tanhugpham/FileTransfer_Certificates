# Dynamic CA Integration - FileTransfer mTLS

## Architecture Overview

```
                    +-------------------------+
                    |   FileTransfer.CA       |
                    |   (Port 9443)           |
                    |   Standalone Console    |
                    |                         |
                    |   Root CA (RSA 4096)    |
                    |   Certificate Signing   |
                    |   Certificate Repository |
                    +-----------+-------------+
                                |
                  (TCP - JSON Protocol)
                                |
          +---------------------+---------------------+
          |                                           |
          v                                           v
+------------------+                       +------------------+
| FileTransfer     |                       | FileTransfer     |
| Server           |                       | Client           |
|                  |                       |                  |
| CertificateAgent |                       | CertificateAgent |
| (RSA 2048)      |                       | (RSA 2048)      |
+------------------+                       +------------------+
          |                                           |
          +------ mTLS (SslStream, TLS 1.2) ----------+
```

## New Project Structure

```
FileTransferSolution.sln
├── FileTransfer.CA (NEW - Console App)
│   ├── Program.cs                  # Entry point with console UI
│   ├── Networking/CAServer.cs      # TCP listener for cert requests
│   ├── Services/
│   │   ├── CertificateAuthorityService.cs  # Root CA + signing
│   │   └── CertificateRepository.cs        # Issued cert storage
│   └── Models/
│       ├── CertificateSigningRequestDto.cs  # CSR DTO
│       └── CertificateResponseDto.cs        # Response DTO
├── FileTransfer.Server
│   └── Networking/TcpServer.cs     # UPDATED: uses CertificateAgent
├── FileTransfer.Client
│   └── Networking/TcpClientService.cs  # UPDATED: uses CertificateAgent
└── FileTransfer.Shared
    └── Security/
        ├── CertificateAgent.cs     # NEW: dynamic cert request & storage
        ├── CertificateHelper.cs    # KEPT: fallback static loading
        └── CertificateValidation.cs # UPDATED: production-grade validation
```

## Certificate Flow

### First Run
```
CA Server:
  1. Generate RSA 4096 Root CA (self-signed, 10-year validity)
  2. Listen on port 9443

FileTransfer Server:
  1. Start → CertificateAgent.InitializeAsync()
  2. Generate RSA 2048 key pair
  3. No local cert found → Connect to CA:9443
  4. Send CSR (public key, CN=server-ip, type=server)
  5. CA signs certificate (RSA 2048, SHA256, 1-year validity)
  6. Store as PFX (encrypted with random 32-char password, DPAPI-protected)
  7. Start TLS listener with dynamic certificate

FileTransfer Client:
  1. Connect → CertificateAgent.InitializeAsync()
  2. Generate RSA 2048 key pair
  3. No local cert found → Connect to CA:9443
  4. Send CSR (public key, CN=hostname, type=client)
  5. CA signs certificate (RSA 2048, SHA256, 1-year validity)
  6. Store as PFX (encrypted with random 32-char password, DPAPI-protected)
  7. Establish mTLS with server
```

### Subsequent Runs
```
  Server/Client:
  1. Load PFX from local storage
  2. Decrypt password via DPAPI
  3. If valid (not expired) → use for TLS
  4. If expired/not found → request new from CA
```

## Security Improvements

### What Changed
| Old (Static) | New (Dynamic CA) |
|---|---|
| OpenSSL batch script | .NET Crypto APIs |
| Static PFX files | Runtime-generated certs |
| Hardcoded passwords (`Server123`, `Client123`) | Random 32-char passwords |
| Password in App.config | DPAPI-encrypted password file |
| `AllowUnknownCertificateAuthority` | Proper chain validation |
| No EKU validation | serverAuth/clientAuth EKU check |
| CN-only validation | RFC 6125 SAN validation |
| Manual cert renewal | Auto-renewal via CertificateAgent |

### Removed Vulnerabilities
1. **Hardcoded PFX passwords** → Random generated, DPAPI-encrypted
2. **OpenSSL dependency** → Pure .NET crypto
3. **`AllowUnknownCertificateAuthority`** → Explicit root CA verification
4. **Missing EKU checks** → serverAuth/clientAuth enforced
5. **No certificate expiry monitoring** → `NeedsRenewal()` method
6. **Static keys** → New RSA key pair per generation

## Configuration

### Server App.config additions
```xml
<add key="CAHost" value="127.0.0.1" />
<add key="CAPort" value="9443" />
```

### Client App.config additions
```xml
<add key="CAHost" value="127.0.0.1" />
<add key="CAPort" value="9443" />
```

### CA Server App.config
```xml
<add key="CAPort" value="9443" />
<add key="CAStoragePath" value="" /> <!-- defaults to bin/CA_Storage -->
```

## Running the System

### Step 1: Start CA Server
```bash
cd FileTransfer.CA/bin/Debug
FileTransfer.CA.exe
# or specify port:
FileTransfer.CA.exe 9443
```

### Step 2: Start FileTransfer Server
```
Open FileTransfer.Server.sln → Run
Server will automatically request cert from CA on first run.
```

### Step 3: Start FileTransfer Client
```
Run FileTransfer.Client.exe
Client will automatically request cert from CA on first connect.
```

## Certificate Storage Locations

```
CA Server:
  CA_Storage/
    ├── ca_certificate.der          # Root CA public cert
    ├── ca_private_key.key          # DPAPI-encrypted CA private key
    └── issued/
        ├── index.json              # Certificate index
        ├── <serial>.cer            # Issued certificates
        └── ...

FileTransfer Server:
  bin/Debug/Certificates/
    ├── server_<ip>.pfx            # DPAPI-password-protected PFX
    ├── server_<ip>.pwd            # DPAPI-encrypted password
    └── ca.cer                     # CA certificate

FileTransfer Client:
  bin/Debug/Certificates/
    ├── client_<hostname>.pfx      # DPAPI-password-protected PFX
    ├── client_<hostname>.pwd      # DPAPI-encrypted password
    └── ca.cer                     # CA certificate
```

## Backward Compatibility

The system maintains backward compatibility:
1. **Fallback**: If CA is unreachable, TcpServer falls back to static certs
2. **Static certs still work**: Old `*.pfx` files remain functional via CertificateHelper
3. **No protocol changes**: Application-layer protocol unchanged
4. **No database changes**: Entity Framework models untouched

## Certificate Renewal

Built-in renewal support:
```csharp
// Check if renewal needed (30 days before expiry)
if (certificateAgent.NeedsRenewal(daysBeforeExpiry: 30))
{
    await certificateAgent.RenewCertificateAsync();
    // New key pair + new cert from CA
}
```

## Sequence Diagram

```
CA Server        FileTransfer Server        FileTransfer Client
    |                    |                        |
    |<--- Start CA ---->|                        |
    |  (port 9443)      |                        |
    |                    |<--- Start Server ---- |
    |                    |  (port 9000)          |
    |                    |                        |
    |<-- Request Cert ---|                        |
    |  (CSR with pubkey) |                        |
    |-- Return Cert ---->|                        |
    |  (DER + CA cert)   |                        |
    |                    |                        |
    |                    |<---- Connect ----------|
    |                    |  (TCP to port 9000)    |
    |                    |                        |
    |<-- Request Cert ---------------------------|
    |  (CSR with pubkey) |                        |
    |-- Return Cert ---------------------------->|
    |  (DER + CA cert)   |                        |
    |                    |                        |
    |                    |--- mTLS Handshake ---->|
    |                    |<-- Authenticated -----|
    |                    |                        |
    |                    |--- File Transfer ----->|
    |                    |<-- Response ----------|
```

## Class Diagram

```
CertificateAuthorityService
├── InitializeAsync() → generates/loads Root CA
├── SignCertificateAsync(CSR) → returns signed cert
├── GetCaCertificateDer() → CA cert in DER
└── GetIssuedCertificates() → tracking

CertificateAgent
├── InitializeAsync() → generates RSA key, loads local cert
├── EnsureCertificateAsync() → requests from CA if missing
├── RequestCertificateFromCAAsync() → connects to CA
├── NeedsRenewal() → checks expiry
├── RenewCertificateAsync() → fresh key + new cert
├── Certificate → current cert for TLS
└── CaCertificate → CA cert for validation

CAServer
├── StartAsync(port) → TCP listener
├── Stop() → stops listener
└── HandleClientAsync() → process CSR
```

## Security Analysis

### CSP Rating
- **Confidentiality**: HIGH - Private keys never transmitted
- **Integrity**: HIGH - SHA256 signing
- **Availability**: MEDIUM - Single CA SPOF (future: CA clustering)
- **Authenticity**: HIGH - Chain validation + EKU + SAN

### Threat Model
| Threat | Mitigation |
|---|---|
| CA compromise | Private key encrypted via DPAPI |
| MITM attack on CA | CA protocol is localhost default |
| Certificate theft | PFX encrypted, password DPAPI-protected |
| Rogue client cert | EKU validation (clientAuth required) |
| Expired cert | Auto-renewal + expiry validation |
| Weak keys | RSA 4096 (CA), RSA 2048+ (leaf) |

## Migration Steps from Old System

1. **Keep old certificates**: Old `.pfx` files remain for fallback
2. **Start CA server**: Run `FileTransfer.CA.exe`
3. **Update configs**: Add `CAHost` and `CAPort` to App.config
4. **Restart server**: Server will auto-request new cert
5. **Reconnect clients**: Clients will auto-request new certs
6. **Test**: Verify mTLS connections still work
7. **Remove old certs** (optional): Delete `Certificates/*.pfx` after verifying

## Troubleshooting

| Problem | Solution |
|---|---|
| CA connection refused | Start CA server first (port 9443) |
| TLS handshake failed | Check CA is running and reachable |
| Certificate expired | Restart server/client to trigger renewal |
| "No CA certificate" | Delete `Certificates/*.pwd` and reconnect |
| Private key corrupted | Delete `Certificates/` folder and restart |