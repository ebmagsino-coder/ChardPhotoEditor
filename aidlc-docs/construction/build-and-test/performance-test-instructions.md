# Performance Test Instructions

## Purpose

Validate that the system meets basic performance requirements under realistic load.

## Performance Requirements (from NFR)

- **Response Time**: < 500ms for API CRUD operations (p95)
- **Export Time**: < 3 seconds for an 8 MP image with a full preset applied
- **Concurrent Users**: Support 10 concurrent users without degradation
- **Startup**: API ready to serve within 5 seconds

## Setup

### 1. Prerequisites

- Database provisioned with migrations 001–004
- Backend API running in Release configuration
- At least one test photo uploaded (any JPEG, recommended 3000×4000 px)

### 2. Tools

Choose one of:
- **PowerShell + Measure-Command** (quick manual checks)
- **k6** (scripted load testing — install from https://k6.io)
- **Apache Bench** (`ab`) for simple throughput checks

## Quick Manual Performance Checks

### API Response Time

```powershell
# Warm up
Invoke-RestMethod -Uri "https://localhost:5001/api/presets" -Method GET -Headers @{Authorization="Bearer <token>"}

# Measure preset list (should be < 100ms)
Measure-Command { Invoke-RestMethod -Uri "https://localhost:5001/api/presets" -Method GET -Headers @{Authorization="Bearer <token>"} } | Select-Object TotalMilliseconds
```

### Export Performance

```powershell
# Apply a complex preset first (e.g., Cinematic Teal), then measure export
Measure-Command {
    Invoke-WebRequest -Uri "https://localhost:5001/api/export/<photoId>?format=jpeg&quality=90" -Method GET -Headers @{Authorization="Bearer <token>"} -OutFile "test-export.jpg"
} | Select-Object TotalSeconds
# Target: < 3s for 8 MP image
```

### Startup Time

```powershell
$sw = [Diagnostics.Stopwatch]::StartNew()
Start-Process dotnet -ArgumentList "run","--configuration","Release" -WorkingDirectory "src\Backend\ChardPhotoEditor.Api" -PassThru
# Wait until the API responds
do { Start-Sleep -Milliseconds 200 } until ((Test-NetConnection localhost -Port 5001).TcpTestSucceeded)
$sw.Stop()
Write-Output "Startup: $($sw.Elapsed.TotalSeconds)s"
# Target: < 5s
```

## Scripted Load Test (k6 — Optional)

```javascript
// save as load-test.js
import http from 'k6/http';
import { check, sleep } from 'k6';

export const options = {
  vus: 10,
  duration: '30s',
  thresholds: {
    http_req_duration: ['p(95)<500'],
  },
};

const BASE = 'https://localhost:5001';
const TOKEN = __ENV.AUTH_TOKEN;

export default function () {
  const res = http.get(`${BASE}/api/presets`, {
    headers: { Authorization: `Bearer ${TOKEN}` },
  });
  check(res, { 'status 200': (r) => r.status === 200 });
  sleep(0.5);
}
```

```powershell
# Run k6 load test
$env:AUTH_TOKEN = "<your-session-token>"
k6 run load-test.js
```

## Expected Results

| Metric | Target | Notes |
|---|---|---|
| Preset list (p95) | < 100ms | In-memory or single DB query |
| Photo CRUD (p95) | < 500ms | Excludes image upload transfer time |
| Export 8 MP + preset | < 3s | Per-pixel processing is O(width×height) |
| Concurrent 10 users | No errors | Connection pooling handles parallelism |
| Startup | < 5s | DI container + DB connectivity check |

## Performance Optimization

If targets are not met:
1. Check SQL query plans — add indexes if table scans appear
2. For slow exports — verify image is not larger than 8000×8000 (BR8.3 max)
3. For slow startup — check if ONNX model loading (PortraitBlur) is blocking; it should be lazy-loaded
4. For concurrent failures — verify SQL connection pool size in connection string (default is 100)
