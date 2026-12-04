import http from 'k6/http';
import { check } from 'k6';
import { Counter } from 'k6/metrics';

const bookedCount = new Counter('booked_201');
const conflictCount = new Counter('conflict_409');

export const options = {
  vus: 50,
  iterations: 50,
};

export default function () {
  const url = 'http://localhost:5080/api/bookings';
  const payload = JSON.stringify({
    eventId: '73c4e925-49fb-46df-868b-0d80b56866aa',
    seatId: 'cc297519-221e-4985-98b4-152fc508d325',
    userId: 'user-' + __VU
  });

  const params = {
    headers: {
      'Content-Type': 'application/json',
      'Idempotency-Key': 'race-key-' + __VU
    }
  };

  const res = http.post(url, payload, params);
  if (res.status === 201) bookedCount.add(1);
  if (res.status === 409) conflictCount.add(1);

  check(res, {
    'status is 201 or 409': (r) => r.status === 201 || r.status === 409,
  });
}
