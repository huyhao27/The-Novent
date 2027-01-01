// Runs web 164's phase 1 motion through one scripted fight and saves the numbers the C# port must give.
// node Tools/scrapmaw3d/golden.mjs <path to greybox-web>
import { writeFileSync } from 'node:fs';
import { resolve, join, dirname } from 'node:path';
import { pathToFileURL, fileURLToPath } from 'node:url';

const web = resolve(process.argv[2]);
const load = (p) => import(pathToFileURL(join(web, p)).href);
const T = await load('thu-vien/three.module.js');
const { taoDoNghe } = await load('src/nhan-vat/khoi.mjs');
const { taoKhoi } = await load('src/trum-3d/khoi.mjs');
const { createDongTac } = await load('src/trum-3d/dong-tac.mjs');

const khoi = taoKhoi(T, taoDoNghe(T), {}, 32);
const dongTac = createDongTac();
const NAMES = ['scrapmaw_stab', 'scrapmaw_whip', 'scrapmaw_sweep_near'];
const IDS = ['NEO-N', 'NEO-S', 'NEO-E'];
const pillar = { x: 48, z: 6 };
const hp = [120, 120, 120];
const broken = [false, false, false];
// [start s, attack, warning s, active s, heading deg, wall u, cancelled after s]
const attacks = [
  [0.6, 0, 1.25, 0.25, 200, 7.5],
  [3.2, 2, 1.3, 0.3, 160, 12],
  [7.6, 1, 1.1, 0.25, 250, 6],
  [11.6, 0, 1.0, 0.25, 40, 9, 0.6],
  [12.8, 2, 1.3, 0.3, 300, 12],
];
const hits = [[2.9, 0, 30], [4.9, 2, 45], [5.4, 0, 90], [6.6, 1, 40], [10.4, 2, 200], [14.2, 1, 200]]; // [s, anchor, damage]

const out = [];
const f = (v) => +v.toFixed(5);
const row = (name, values) => out.push(`${name} ${values.map(f).join(' ')}`);
const every4 = (ds) => ds.filter((_, i) => i % 4 === 0 || i === ds.length - 1).flatMap((q) => [...q]);
const dt = 1 / 60;
let serial = 0;
let before = null;
for (let frame = 0; frame <= 60 * 16; frame++) {
  const time = 20 + frame * dt;
  const s = frame * dt;
  for (const [at, a, damage] of hits) {
    if (s >= at && s - dt < at && !broken[a]) { hp[a] -= damage; if (hp[a] <= 0) { hp[a] = 0; broken[a] = true; } }
  }
  const player = { x: pillar.x + 5 * Math.cos(s * 0.7), z: pillar.z + 4 * Math.sin(s * 0.9) };
  let don = null;
  let warning = false;
  let t = 0;
  let telegraph = 0;
  let dir = 0;
  let wall = 12;
  let attack = -1;
  for (const [at, name, warn, active, deg, far, cut] of attacks) {
    const u = s - at;
    if (u < 0 || u >= warn + active || (cut !== undefined && u >= cut)) continue;
    warning = u < warn;
    [attack, t, telegraph, dir, wall] = [name, warning ? u : u - warn, warning ? warn : active, (deg * Math.PI) / 180, far];
    don = { name: NAMES[name], phase: warning ? 'telegraph' : 'active', t, telegraph, dirDeg: deg };
  }
  if (don && (!before || before.name !== don.name || (don.phase === 'telegraph' && (before.phase !== 'telegraph' || don.t < before.t)))) serial += 1;
  before = don && { name: don.name, phase: don.phase, t: don.t };
  out.push(`in ${[time, dt, player.x, player.z, ...broken.map(Number), ...hp, attack, Number(warning), t, telegraph, dir, wall].join(' ')}`); // full precision: the port integrates these

  const anchors = IDS.map((id, i) => ({ id, broken: broken[i] }));
  const mau = Object.fromEntries(IDS.map((id, i) => [id, broken[i] ? undefined : hp[i]]));
  const d = dongTac.capNhat({ boss: { ...pillar, anchors }, don, serial, mau, player, D: () => wall, time, dt });
  khoi.datThan(d.dang, d);
  for (const id of IDS) khoi.datXucTu(id, d.xucTu[id]);
  khoi.datCang(d.cang?.hang ?? null, d.cang?.huong, d.cang?.chum);
  if (frame % 13 !== 0 && frame !== 60) continue;

  khoi.goc.updateMatrixWorld(true);
  row('body', every4(d.hang));
  row('skin', every4(khoi.hangThan)); // after the neck is gathered behind the mouth
  IDS.forEach((id, i) => row(`arm${i}`, every4(d.xucTu[id])));
  if (d.cang) row('claw', every4(d.cang.hang));
  row('head', [d.mat, d.cui, d.ham, d.xoe, d.rungTam, khoi.dau.position.x, khoi.dau.position.y, khoi.dau.position.z, khoi.dau.rotation.y, khoi.mieng.rotation.x, khoi.mieng.rotation.y, khoi.mieng.scale.x, khoi.mieng.scale.y]);
  for (const [i, id] of IDS.entries()) {
    const u = khoi.xucTu[id].ong.du;
    row(`tube${i}`, [u.D, u.U, u.L].flatMap((x) => [...x.value].filter((_, k) => (k >> 2) % 5 === 0)));
  }
  row('mouth', khoi.mieng.matrixWorld.elements);
  if (d.cang) {
    const fingers = khoi.cang.ban.children.filter((c) => c.isGroup).map((n) => n.children[0]);
    [khoi.cang.ban, ...fingers].forEach((m, i) => row(`hand${i}`, m.matrixWorld.elements));
  }
}
const folder = join(dirname(fileURLToPath(import.meta.url)), '../../Assets/_Project/Tests/EditMode/Gameplay');
writeFileSync(join(folder, 'ScrapmawGolden.txt'), out.join('\n') + '\n');
console.log(out.length, 'lines', out.filter((l) => l.startsWith('claw')).length, 'claw samples');
