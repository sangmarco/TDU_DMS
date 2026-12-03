// k6 load test cho QLKTX API.
// Chạy:
//   k6 run -e BASE_URL=http://localhost:5024 -e K6_TOKEN=<jwt> loadtests/k6-api.js
// Lưu ý: API giới hạn 100 request/phút/IP (RateLimiting:GlobalPermitLimit).
// Khi load test cần nâng giới hạn, ví dụ:
//   RateLimiting__GlobalPermitLimit=100000 dotnet run --project src/QLKTX.Api/QLKTX.Api
import http from 'k6/http';
import { check, sleep } from 'k6';

const BASE_URL = __ENV.BASE_URL || 'http://localhost:5024';
const TOKEN = __ENV.K6_TOKEN || '';

export const options = {
  scenarios: {
    api_mix: {
      executor: 'constant-arrival-rate',
      rate: 20,
      timeUnit: '1s',
      duration: '30s',
      preAllocatedVUs: 20,
      maxVUs: 50,
    },
  },
  thresholds: {
    http_req_failed: ['rate<0.01'],
    http_req_duration: ['p(95)<500'],
  },
};

const authHeaders = TOKEN ? { Authorization: `Bearer ${TOKEN}` } : {};

export default function () {
  const health = http.get(`${BASE_URL}/health`);
  check(health, { 'health 200': (r) => r.status === 200 });

  if (TOKEN) {
    const dashboard = http.get(`${BASE_URL}/api/reports/dashboard`, { headers: authHeaders });
    check(dashboard, { 'dashboard 200': (r) => r.status === 200 });

    const rooms = http.get(`${BASE_URL}/api/rooms?page=1&pageSize=10`, { headers: authHeaders });
    check(rooms, { 'rooms 200': (r) => r.status === 200 });
  }

  sleep(0.5);
}
