// Tesztadatok letrehozasa az API-n keresztul: projektek, alapertelmezett board, feladatok.
//
// Szandekosan az API-n at, nem SQL-bol: igy a sorrendkulcsok, a feladatszamlalo es az
// aktivitasnaplo pontosan ugy jon letre, ahogy valodi hasznalatnal.
//
// Futtatas (a 01-users.sql UTAN, a 02-members.sql ELOTT):
//   k6 run -e BASE_URL=http://<laptop-ip>:8088 seed.js
// Opcionalis: -e PROJECTS=8 -e TASKS_PER_PROJECT=300
//
// Ujrafuttatas elott a kornyezetet tisztan kell inditani (docker compose down -v),
// mert a projektkulcsok mar foglaltak lennenek.

import http from 'k6/http';
import { check } from 'k6';
import { BASE, PROJECTS, login, params, projKey } from './common.js';

const TASKS = parseInt(__ENV.TASKS_PER_PROJECT || '300', 10);
// A TaskPrioritys konstansai kisbetusek.
const PRIORITIES = [null, 'low', 'medium', 'high'];

export const options = {
    scenarios: {
        seed: { executor: 'shared-iterations', vus: 1, iterations: 1, maxDuration: '60m' },
    },
};

export default function () {
    for (let p = 0; p < PROJECTS; p++) {
        // A p. projekt tulajdonosa a (p+1). felhasznalo - a 02-members.sql erre epit.
        const token = login(p + 1);

        const created = http.post(
            `${BASE}/api/project`,
            JSON.stringify({ name: `Terheleses projekt ${p + 1}`, projKey: projKey(p) }),
            params(token, 'POST /project'),
        );
        check(created, { 'projekt letrejott': (r) => r.status === 201 });
        if (created.status !== 201) {
            throw new Error(`Projekt letrehozasa sikertelen: ${created.status} ${created.body}`);
        }
        const projectId = created.json('id');

        const boards = http.get(`${BASE}/api/projects/${projectId}/boards`, params(token, 'GET boards')).json();
        const board = boards.find((b) => b.isDefault) || boards[0];
        const columns = http
            .get(`${BASE}/api/projects/${projectId}/boards/${board.id}/columns`, params(token, 'GET columns'))
            .json();

        let failed = 0;
        for (let t = 0; t < TASKS; t++) {
            const column = columns[t % columns.length];
            const priority = PRIORITIES[t % PRIORITIES.length];
            const body = {
                title: `Feladat ${t + 1}`,
                description: t % 3 === 0 ? `Leiras a(z) ${t + 1}. feladathoz.` : null,
                boardId: board.id,
                columnId: column.id,
            };
            if (priority) body.priority = priority;

            const res = http.post(
                `${BASE}/api/projects/${projectId}/tasks`,
                JSON.stringify(body),
                params(token, 'POST tasks (seed)'),
            );
            if (res.status !== 201 && res.status !== 200) {
                failed++;
                if (failed <= 3) console.error(`Feladat letrehozasa sikertelen: ${res.status} ${res.body}`);
            }
        }
        console.log(`${projKey(p)}: ${TASKS - failed}/${TASKS} feladat letrehozva`);
    }
}
