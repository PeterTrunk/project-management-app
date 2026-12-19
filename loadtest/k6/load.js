// Lepcsos terheles: valodi hasznalatot utanzo REST-forgalom es nyitott valos ideju kapcsolatok.
//
//   k6 run -e BASE_URL=http://<laptop-ip>:8088 load.js
//
// Opcionalis kapcsolok:
//   -e STAGES=25,50,100,150,200   egyideju virtualis felhasznalok lepcsonkent
//   -e STEP=4m                    egy lepcso hossza
//   -e RAMP=1m                    atmenet ket lepcso kozott
//   -e WS_CONNECTIONS=40          nyitott valos ideju kapcsolatok szama
//
// A virtualis felhasznalok tobben is osztozhatnak egy fiokon (40 fiok van): a szerver
// szamara ez ugyanaz, mint egy felhasznalo tobb bongeszolapon. Igy a lepcsok a bejelentkezesi
// korlat (50 / 15 perc / IP) fole is mehetnek.

import http from 'k6/http';
import ws from 'k6/ws';
import exec from 'k6/execution';
import { check, sleep } from 'k6';
import { Counter } from 'k6/metrics';
import { BASE, USERS, login, params, pick, randomInt } from './common.js';

const STAGES = (__ENV.STAGES || '25,50,100,150,200').split(',').map((s) => parseInt(s, 10));
const STEP = __ENV.STEP || '4m';
const RAMP = __ENV.RAMP || '1m';
const WS_CONNECTIONS = parseInt(__ENV.WS_CONNECTIONS || '40', 10);

function toMs(d) {
    const m = /^(\d+)(s|m)$/.exec(d);
    if (!m) throw new Error(`Ismeretlen idotartam: ${d} (pl. 30s vagy 4m)`);
    return parseInt(m[1], 10) * (m[2] === 'm' ? 60000 : 1000);
}

const stages = [];
for (const target of STAGES) {
    stages.push({ duration: RAMP, target });
    stages.push({ duration: STEP, target });
}
const TOTAL_MS = STAGES.length * (toMs(RAMP) + toMs(STEP));

const moveConflicts = new Counter('move_conflicts');
const wsEvents = new Counter('ws_events_received');
const wsErrors = new Counter('ws_errors');

export const options = {
    setupTimeout: '10m',
    scenarios: {
        rest: {
            executor: 'ramping-vus',
            exec: 'rest',
            startVUs: 0,
            stages,
            gracefulRampDown: '30s',
        },
        realtime: {
            executor: 'per-vu-iterations',
            exec: 'realtime',
            vus: WS_CONNECTIONS,
            iterations: 1,
            maxDuration: `${Math.ceil(TOTAL_MS / 60000) + 2}m`,
        },
    },
    // Tajekoztato kuszobok: a futast NEM allitjak meg, a vegso osszesitoben latszik,
    // melyik teljesult. A toresponthoz a lepcsonkenti adatot kell nezni (--out csv).
    thresholds: {
        'http_req_failed{scenario:rest}': ['rate<0.01'],
        'http_req_duration{scenario:rest}': ['p(95)<1000'],
    },
};

export function setup() {
    const users = [];
    for (let i = 1; i <= USERS; i++) {
        const token = login(i);
        const projects = http.get(`${BASE}/api/project`, params(token, 'GET /project')).json();
        const project = projects.find((p) => p.projKey && p.projKey.startsWith('LT'));
        if (!project) throw new Error(`A(z) ${i}. felhasznalonak nincs tesztprojektje - lefutott a 02-members.sql?`);

        const boards = http.get(`${BASE}/api/projects/${project.id}/boards`, params(token, 'GET boards')).json();
        const board = boards.find((b) => b.isDefault) || boards[0];
        const columns = http
            .get(`${BASE}/api/projects/${project.id}/boards/${board.id}/columns`, params(token, 'GET columns'))
            .json();

        users.push({ token, projectId: project.id, boardId: board.id, columnIds: columns.map((c) => c.id) });
    }
    return { users };
}

function userFor(data) {
    return data.users[(exec.vu.idInTest - 1) % data.users.length];
}

// Egy "munkamenet-lepes": a board megnyitasa, majd egy valoszinusegi muvelet.
export function rest(data) {
    const u = userFor(data);
    const base = `${BASE}/api/projects/${u.projectId}`;

    // A board megnyitasa: a felulet is ezt a harom kerest kuldi.
    const tasksRes = http.get(`${base}/tasks?boardId=${u.boardId}`, params(u.token, 'GET tasks'));
    http.get(`${base}/boards`, params(u.token, 'GET boards'));
    http.get(`${base}/boards/${u.boardId}/columns`, params(u.token, 'GET columns'));
    check(tasksRes, { 'feladatlista 200': (r) => r.status === 200 });

    const tasks = tasksRes.status === 200 ? tasksRes.json() : [];
    sleep(randomInt(1, 3));

    const roll = Math.random();
    if (roll < 0.4 && tasks.length > 0) {
        moveTask(u, base, tasks);
    } else if (roll < 0.55 && tasks.length > 0) {
        comment(u, base, pick(tasks));
    } else if (roll < 0.65) {
        statistics(u, base);
    }
    // A maradek ~35%: csak nezelodes, a board ujranyitasa a kovetkezo korben.

    sleep(randomInt(1, 3));
}

function moveTask(u, base, tasks) {
    const task = pick(tasks);
    const targets = u.columnIds.filter((id) => id !== task.columnId);
    const columnId = targets.length > 0 ? pick(targets) : task.columnId;

    // Egy veletlen feladat moge a cel oszlopban, ha van ott ilyen - kulonben az elejere.
    const inTarget = tasks.filter((t) => t.columnId === columnId && t.id !== task.id);
    const afterTaskId = inTarget.length > 0 ? pick(inTarget).id : null;

    const res = http.patch(
        `${base}/tasks/${task.id}/move`,
        JSON.stringify({ columnId, afterTaskId, rowVersion: task.rowVersion }),
        // A 409 VARHATO: egy masik felhasznalo kozben mar mozgatta ugyanazt a feladatot.
        // Ez a konkurencia-vedelem helyes mukodese, nem hiba.
        Object.assign(params(u.token, 'PATCH move'), { responseCallback: http.expectedStatuses(200, 409) }),
    );
    if (res.status === 409) moveConflicts.add(1);
}

function comment(u, base, task) {
    http.get(`${base}/tasks/${task.id}/comments`, params(u.token, 'GET comments'));
    http.post(
        `${base}/tasks/${task.id}/comments`,
        JSON.stringify({ body: `Terheleses teszt komment ${Date.now()}` }),
        params(u.token, 'POST comment'),
    );
}

function statistics(u, base) {
    const to = new Date();
    const from = new Date(to.getTime() - 30 * 24 * 3600 * 1000);
    const range = `dateFrom=${from.toISOString()}&dateTo=${to.toISOString()}`;
    http.get(`${base}/statistics/task-status`, params(u.token, 'GET stats task-status'));
    http.get(`${base}/statistics/workload`, params(u.token, 'GET stats workload'));
    http.get(`${base}/statistics/cumulative-flow?${range}`, params(u.token, 'GET stats cumulative-flow'));
}

// Egy nyitott valos ideju kapcsolat a teljes meres idejere.
//
// A kliens WebSocket-only, negotiate nelkul csatlakozik (4.2.), tehat a hub egyetlen
// WebSocket-kapcsolat: JSON kezfogas, csatlakozas a projekt csoportjahoz, es ping.
const RS = '\x1e';

export function realtime(data) {
    const u = userFor(data);
    const url = `${BASE.replace(/^http/, 'ws')}/hubs/project?access_token=${encodeURIComponent(u.token)}`;

    const res = ws.connect(url, { tags: { name: 'WS hub' } }, (socket) => {
        socket.on('open', () => {
            socket.send(JSON.stringify({ protocol: 'json', version: 1 }) + RS);
        });

        socket.on('message', (raw) => {
            for (const part of raw.split(RS)) {
                if (!part) continue;
                const msg = JSON.parse(part);
                if (msg.type === undefined) {
                    // A kezfogas valasza ({}), utana lehet csatlakozni a csoporthoz.
                    if (msg.error) {
                        wsErrors.add(1);
                        socket.close();
                        return;
                    }
                    socket.send(JSON.stringify({ type: 1, target: 'JoinProject', arguments: [u.projectId] }) + RS);
                } else if (msg.type === 1) {
                    wsEvents.add(1);
                } else if (msg.type === 7) {
                    // A szerver lezarta a kapcsolatot.
                    wsErrors.add(1);
                    socket.close();
                }
            }
        });

        socket.on('error', () => wsErrors.add(1));

        // A szerver 60 mp csend utan bontja a kapcsolatot; a felulet 15 mp-enkent pingel.
        socket.setInterval(() => socket.send(JSON.stringify({ type: 6 }) + RS), 15000);
        socket.setTimeout(() => socket.close(), TOTAL_MS);
    });

    check(res, { 'WS kapcsolat letrejott (101)': (r) => r && r.status === 101 });
}
