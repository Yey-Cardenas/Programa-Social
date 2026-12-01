import http from 'k6/http';
import { check } from 'k6';
import { BASE_URL, login } from './lib.js';

const COMITE_ID = Number(__ENV.COMITE_ID || 1);
const PROGRAMA_ID = Number(__ENV.PROGRAMA_ID || 1);
const DNI_OFFSET = __ENV.DNI_OFFSET === undefined
  ? (Date.now() % 8000) * 1000
  : Number(__ENV.DNI_OFFSET);

if (!Number.isInteger(COMITE_ID) || COMITE_ID < 1
  || !Number.isInteger(PROGRAMA_ID) || PROGRAMA_ID < 1
  || !Number.isInteger(DNI_OFFSET) || DNI_OFFSET < 0 || DNI_OFFSET > 39000000) {
  throw new Error('COMITE_ID, PROGRAMA_ID y DNI_OFFSET deben tener valores válidos.');
}

http.setResponseCallback(http.expectedStatuses(201, 409));

let erroresMostrados = 0;

function registrarRespuestaInesperada(response, operacion) {
  if ((response.status === 201 || response.status === 409) || erroresMostrados >= 5) {
    return;
  }

  erroresMostrados += 1;
  console.error(
    `${operacion}: HTTP ${response.status}; cuerpo: ${String(response.body || '').slice(0, 200)}`,
  );
}

export const options = {
  scenarios: {
    escritura: {
      executor: 'shared-iterations',
      vus: 5,
      iterations: 50,
      maxDuration: '5m',
    },
  },
};

export function setup() {
  return { cookie: login() };
}

export default function (data) {
  const dni = String(60000000 + DNI_OFFSET + (__VU * 1000) + __ITER);
  const payload = JSON.stringify({
    id: 0,
    dni,
    nombres: 'Prueba de carga',
    apellidos: 'Beneficiario k6',
    direccion: 'Registro local de prueba',
    comiteId: COMITE_ID,
    programaId: PROGRAMA_ID,
    activo: true,
  });
  const params = {
    headers: {
      Cookie: data.cookie,
      'Content-Type': 'application/json',
      Accept: 'application/json',
    },
    tags: { name: 'POST /api/beneficiarios' },
  };

  const created = http.post(`${BASE_URL}/api/beneficiarios`, payload, params);
  registrarRespuestaInesperada(created, 'POST inicial');
  check(created, {
    'first POST returns 201': (response) => response.status === 201,
  });

  const duplicate = http.post(`${BASE_URL}/api/beneficiarios`, payload, params);
  registrarRespuestaInesperada(duplicate, 'POST repetido');
  check(duplicate, {
    'repeated POST returns 409': (response) => response.status === 409,
  });
}
