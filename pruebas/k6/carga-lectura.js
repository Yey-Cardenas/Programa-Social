import http from 'k6/http';
import { check, sleep } from 'k6';
import { BASE_URL, login } from './lib.js';

const VUS = Number(__ENV.VUS || 10);
const DURACION = __ENV.DURACION || '1m';
const DNI_MIN = Number(__ENV.DNI_MIN || 10000001);
const DNI_MAX = Number(__ENV.DNI_MAX || 10001000);
const ID_MIN = Number(__ENV.ID_MIN || 1);
const ID_MAX = Number(__ENV.ID_MAX || 1000);

if (!Number.isInteger(VUS) || VUS < 1
  || !Number.isInteger(DNI_MIN) || !Number.isInteger(DNI_MAX) || DNI_MIN > DNI_MAX
  || !Number.isInteger(ID_MIN) || !Number.isInteger(ID_MAX) || ID_MIN > ID_MAX) {
  throw new Error('VUS, DNI_MIN, DNI_MAX, ID_MIN e ID_MAX deben ser enteros válidos.');
}

function enteroAleatorio(minimo, maximo) {
  return Math.floor(Math.random() * (maximo - minimo + 1)) + minimo;
}

export const options = {
  scenarios: {
    lectura: {
      executor: 'ramping-vus',
      startVUs: 0,
      stages: [
        { duration: '20s', target: VUS },
        { duration: DURACION, target: VUS },
        { duration: '20s', target: 0 },
      ],
    },
  },
  thresholds: {
    'http_req_failed{api_request:true}': ['rate<0.01'],
    'http_req_duration{name:dni}': ['p(95)<500'],
    'http_req_duration{name:id}': ['p(95)<500'],
    'http_req_duration{name:lista}': ['p(95)<500'],
  },
};

export function setup() {
  return { cookie: login() };
}

export default function (data) {
  const headers = {
    Cookie: data.cookie,
    Accept: 'application/json',
  };
  const seleccion = Math.random();

  if (seleccion < 0.75) {
    const dni = String(enteroAleatorio(DNI_MIN, DNI_MAX));
    const response = http.get(
      `${BASE_URL}/api/beneficiarios/dni/${dni}`,
      {
        headers,
        tags: { name: 'dni', api_request: 'true' },
      },
    );
    check(response, {
      'consulta DNI returns 200': (result) => result.status === 200,
      'consulta DNI body contains requested DNI': (result) =>
        result.body !== null && result.body.includes(dni),
    });
  } else if (seleccion < 0.95) {
    const id = enteroAleatorio(ID_MIN, ID_MAX);
    const response = http.get(
      `${BASE_URL}/api/beneficiarios/${id}`,
      {
        headers,
        tags: { name: 'id', api_request: 'true' },
      },
    );
    check(response, {
      'consulta ID returns 200': (result) => result.status === 200,
    });
  } else {
    const response = http.get(`${BASE_URL}/api/beneficiarios`, {
      headers,
      tags: { name: 'lista', api_request: 'true' },
    });
    check(response, {
      'consulta completa returns 200': (result) => result.status === 200,
    });
  }

  sleep(1 + Math.random() * 2);
}
