// Kozos beallitasok a k6 szkripteknek.
//
// A BASE_URL a laptop cime a helyi halozaton, pl.:
//   k6 run -e BASE_URL=http://192.168.0.50:8088 load.js

import http from 'k6/http';

export const BASE = (__ENV.BASE_URL || 'http://localhost:8088').replace(/\/$/, '');

// TESZTERTEK, NEM TITOK - a sql/01-users.sql hash-e ehhez keszult.
export const PASSWORD = 'LoadTest-2026!';

export const USERS = parseInt(__ENV.USERS || '40', 10);
export const PROJECTS = parseInt(__ENV.PROJECTS || '8', 10);

// 1-tol szamolt index: lt001@loadtest.local ...
export function email(i) {
    return `lt${String(i).padStart(3, '0')}@loadtest.local`;
}

export function projKey(p) {
    // p: 0-tol szamolt projektindex -> LT01, LT02, ...
    return `LT${String(p + 1).padStart(2, '0')}`;
}

export function params(token, name) {
    return {
        headers: {
            Authorization: `Bearer ${token}`,
            'Content-Type': 'application/json',
        },
        tags: { name },
    };
}

// FIGYELEM: a bejelentkezest a backend IP-nkent 15 percenkent 50-re korlatozza, es a
// proxy mogott minden keres a proxy cimerol erkezik. Egy teljes futas (seed + load)
// ezert a Redis uritese utan induljon - lasd README.
export function login(i) {
    const res = http.post(
        `${BASE}/api/auth/login`,
        JSON.stringify({ email: email(i), password: PASSWORD }),
        { headers: { 'Content-Type': 'application/json' }, tags: { name: 'POST /auth/login' } },
    );
    if (res.status !== 200) {
        throw new Error(`Bejelentkezes sikertelen (${email(i)}): ${res.status} ${res.body}`);
    }
    return res.json('token');
}

export function randomInt(min, max) {
    return Math.floor(Math.random() * (max - min + 1)) + min;
}

export function pick(list) {
    return list[Math.floor(Math.random() * list.length)];
}
