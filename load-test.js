import http from 'k6/http';
import { check } from 'k6';
import { Counter } from 'k6/metrics';
import { textSummary } from 'https://jslib.k6.io/k6-summary/0.0.2/index.js';

const bookedCount = new Counter('booked_201');
const conflictCount = new Counter('conflict_409');
const serverErrorCount = new Counter('server_5xx');

const ENV_VUS = __ENV.VUS ? Number(__ENV.VUS) : undefined;
const VUS = ENV_VUS || 50;

export const options = {
  vus: VUS,
  iterations: __ENV.ITERATIONS ? Number(__ENV.ITERATIONS) : VUS,
  summaryTrendStats: ["avg", "min", "med", "max", "p(90)", "p(95)", "p(99)"],
};

const BASE_URL = __ENV.BASE_URL || 'http://localhost:5080';
const EVENT_ID = __ENV.EVENT_ID || '73c4e925-49fb-46df-868b-0d80b56866aa';
const SEAT_ID = __ENV.SEAT_ID || 'cc297519-221e-4985-98b4-152fc508d325';
const ADMIN_TOKEN = __ENV.ADMIN_TOKEN || '';

export default function () {
  const url = `${BASE_URL}/api/bookings`;
  const payload = JSON.stringify({
    eventId: EVENT_ID,
    seatIds: [SEAT_ID],
  });

  const headers = {
    'Content-Type': 'application/json',
    'Idempotency-Key': 'race-key-' + __VU,
  };
  if (ADMIN_TOKEN) {
    headers['Authorization'] = `Bearer ${ADMIN_TOKEN}`;
  }

  const res = http.post(url, payload, { headers });
  if (res.status === 201) bookedCount.add(1);
  if (res.status === 409) conflictCount.add(1);
  if (res.status >= 500) serverErrorCount.add(1);

  check(res, {
    'status is 201 or 409': (r) => r.status === 201 || r.status === 409,
  });
}

export function handleSummary(data) {
  const dur = data.metrics.http_req_duration?.values || {};
  const reqs = data.metrics.http_reqs?.values || {};

  if (ADMIN_TOKEN) {
    const reportedVus = ENV_VUS || data.metrics?.vus?.values?.max || reqs.count || 50;
    const reportUrl = `${__ENV.REPORT_URL || BASE_URL}/api/admin/benchmarks`;
    const body = JSON.stringify({
      label: __ENV.RUN_LABEL || `k6 ${reportedVus}-VU Contention Run`,
      environment: __ENV.RUN_ENV || 'Local',
      vUs: reportedVus,
      totalRequests: reqs.count || 0,
      requestsPerSecond: Number((reqs.rate || 0).toFixed(2)),
      p50Ms: Number((dur.med || 0).toFixed(2)),
      p95Ms: Number((dur['p(95)'] || 0).toFixed(2)),
      p99Ms: Number((dur['p(99)'] || 0).toFixed(2)),
      maxMs: Number((dur.max || 0).toFixed(2)),
      successCount: data.metrics.booked_201?.values?.count || 0,
      conflictCount: data.metrics.conflict_409?.values?.count || 0,
      serverErrorCount: data.metrics.server_5xx?.values?.count || 0,
    });

    const uploadRes = http.post(reportUrl, body, {
      headers: {
        'Content-Type': 'application/json',
        Authorization: `Bearer ${ADMIN_TOKEN}`,
      },
    });
    console.log(`Benchmark report upload status: ${uploadRes.status}`);
  }

  return {
    stdout: textSummary(data, { indent: ' ', enableColors: true }),
  };
}
