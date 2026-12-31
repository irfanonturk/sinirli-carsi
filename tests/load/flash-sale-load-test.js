import http from 'k6/http';
import { check, sleep } from 'k6';

export const options = {
  vus: 30,
  duration: '15s',
  thresholds: {
    http_req_duration: ['p(95)<500'],
    http_req_failed: ['rate<0.01'],
  },
};

const BASE_URL = __ENV.API_URL || 'http://localhost:5100';
if (!/^http:\/\/(localhost|127\.0\.0\.1)(:\d+)?$/.test(BASE_URL)) {
  throw new Error('Use a disposable loopback demo for this load scenario.');
}
if (!__ENV.DEMO_PASSWORD) throw new Error('Set DEMO_PASSWORD for the local demo.');

export function setup() {
  const loginRes = http.post(`${BASE_URL}/api/auth/login`, JSON.stringify({
    email: 'musteri@sinirlicarsi.com',
    password: __ENV.DEMO_PASSWORD
  }), { headers: { 'Content-Type': 'application/json' } });

  const token = loginRes.json('token');
  const productsRes = http.get(`${BASE_URL}/api/products`);
  const products = productsRes.json();
  const dropProduct = products.find(p => p.isLimitedDrop) || products[0];

  return { token, productId: dropProduct.id };
}

export default function (data) {
  http.setResponseCallback(http.expectedStatuses(200, 400, 409));

  const res = http.post(`${BASE_URL}/api/orders`, JSON.stringify({
    items: [{ productId: data.productId, quantity: 1 }]
  }), {
    headers: {
      'Content-Type': 'application/json',
      'Authorization': `Bearer ${data.token}`
    }
  });

  check(res, {
    'no server error (not 500)': (r) => r.status !== 500,
    'valid business response (200, 400 or 409)': (r) => [200, 400, 409].includes(r.status),
  });

  sleep(0.2);
}
