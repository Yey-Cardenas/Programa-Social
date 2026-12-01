import { sleep } from 'k6';
import { login } from './lib.js';

export const options = {
  scenarios: {
    login_mvc: {
      executor: 'constant-vus',
      vus: 20,
      duration: '30s',
    },
  },
  thresholds: {
    http_req_failed: ['rate<0.05'],
    http_req_duration: ['p(95)<2000'],
  },
};

export default function () {
  login();
  sleep(1);
}
