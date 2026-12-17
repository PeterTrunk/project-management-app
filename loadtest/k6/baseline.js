// Alapvonal: mennyit bir maga az ut (WiFi + Traefik + Kestrel), alkalmazaslogika nelkul.
//
// A /health csak "OK"-t ad, adatbazishoz nem nyul. Amit itt merunk, az a halozat es a
// webszerver plafonja - ha egy valodi vegpont ennel joval kevesebbet bir, a korlat az
// alkalmazasban van, nem a WiFi-ben.
//
//   k6 run -e BASE_URL=http://<laptop-ip>:8088 baseline.js

import http from 'k6/http';
import { BASE } from './common.js';

export const options = {
    scenarios: {
        health: {
            executor: 'ramping-arrival-rate',
            startRate: 50,
            timeUnit: '1s',
            preAllocatedVUs: 100,
            maxVUs: 600,
            stages: [
                { target: 100, duration: '1m' },
                { target: 250, duration: '1m' },
                { target: 500, duration: '1m' },
                { target: 1000, duration: '1m' },
            ],
        },
    },
};

export default function () {
    http.get(`${BASE}/health`, { tags: { name: 'GET /health' } });
}
