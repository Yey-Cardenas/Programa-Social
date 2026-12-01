import http from 'k6/http';
import { check } from 'k6';
import { parseHTML } from 'k6/html';

export const BASE_URL = (__ENV.BASE_URL || 'http://localhost:5288').replace(/\/+$/, '');

const AUTH_COOKIE_NAME = '.AspNetCore.Identity.Application';

export function login() {
  const username = __ENV.USUARIO;
  const password = __ENV.CLAVE;

  if (!username || !password) {
    throw new Error('Configura USUARIO y CLAVE en el entorno antes de ejecutar k6.');
  }

  const loginPage = http.get(`${BASE_URL}/Account/Login`, {
    tags: { name: 'GET /Account/Login' },
  });

  if (!check(loginPage, {
    'login page returns 200': (response) => response.status === 200,
  })) {
    throw new Error(`No se pudo abrir la página de login (HTTP ${loginPage.status}).`);
  }

  const document = parseHTML(loginPage.body);
  const token = document
    .find('input[name="__RequestVerificationToken"]')
    .attr('value');

  if (!token) {
    throw new Error('No se encontró __RequestVerificationToken en la página de login.');
  }

  const form = [
    `__RequestVerificationToken=${encodeURIComponent(token)}`,
    `Usuario=${encodeURIComponent(username)}`,
    `Contrasena=${encodeURIComponent(password)}`,
    'ReturnUrl=',
  ].join('&');

  const response = http.post(`${BASE_URL}/Account/Login`, form, {
    headers: {
      'Content-Type': 'application/x-www-form-urlencoded',
    },
    redirects: 0,
    tags: { name: 'POST /Account/Login' },
  });

  if (!check(response, {
    'login redirects after successful authentication': (result) =>
      result.status === 302 || result.status === 303,
  })) {
    throw new Error(`El login no fue exitoso (HTTP ${response.status}).`);
  }

  const issuedCookies = response.cookies[AUTH_COOKIE_NAME] || [];
  if (issuedCookies.length > 0 && issuedCookies[0].value) {
    return `${AUTH_COOKIE_NAME}=${issuedCookies[0].value}`;
  }

  const setCookieHeader = String(response.headers['Set-Cookie'] || '');
  const cookieMarker = `${AUTH_COOKIE_NAME}=`;
  const cookieStart = setCookieHeader.indexOf(cookieMarker);
  if (cookieStart >= 0) {
    const valueStart = cookieStart + cookieMarker.length;
    const valueEnd = setCookieHeader.indexOf(';', valueStart);
    const value = setCookieHeader.slice(
      valueStart,
      valueEnd < 0 ? undefined : valueEnd,
    );
    if (value) {
      return `${AUTH_COOKIE_NAME}=${value}`;
    }
  }

  throw new Error(`El login respondió correctamente, pero no emitió ${AUTH_COOKIE_NAME}.`);
}
