// Runs web 164's phase 2 motion through one scripted fight and saves the numbers the C# port must give.
// node Tools/scrapmaw3d/golden2.mjs <path to greybox-web>
import { writeFileSync } from 'node:fs';
import { resolve, join, dirname } from 'node:path';
import { pathToFileURL, fileURLToPath } from 'node:url';

const web = resolve(process.argv[2]);
const { createDongTac2, createRoiTo } = await import(pathToFileURL(join(web, 'src/trum-3d/dong-tac-2.mjs')).href);
const { CHO_THAN } = await import(pathToFileURL(join(web, 'src/trum-3d/so.mjs')).href);
let dongTac = createDongTac2();

const TEN = ['C1', 'C2', 'C3'];
const NAMES = ['scrapmaw_charge_long', 'scrapmaw_charge_repeat', 'scrapmaw_charge_wall', 'scrapmaw_stab', 'scrapmaw_tail'];
const PARTS = ['telegraph', 'active', 'recover'];
const core = { x: 48, z: 6 };
const wall = (g) => 8 + 3 * Math.cos(g) + 1.5 * Math.sin(2 * g); // ScrapmawReplay has the same
// [start s, attack, warning s, active s, recover s, heading deg]
const attacks = [
  [1, 0, 1.25, 0.6, 0.9, 20],
  [4, 1, 1.6, 0.5, 0.8, 140],
  [8, 2, 1.4, 0.7, 0, 250],
  [14.5, 3, 1.3, 0.25, 0.8, 200],
  [17.5, 4, 1.2, 0.3, 0.7, 90],
  [20.5, 3, 1.0, 0.25, 0.8, 330],
];
// The core opens after a ram: [at s, seconds open, cracks when it shuts]
const sits = [[10.1, 3, 1], [24, 2.5, 1], [28, 2, 3]];
const hits = [10.8, 11.0, 12.5, 24.8]; // body hurt

const out = [];
const f = (v) => +v.toFixed(5);
const row = (name, values) => out.push(`${name} ${values.map(f).join(' ')}`);
const dt = 1 / 60;
let [hp, cracks] = [900, 0];
for (let frame = 0; frame <= 60 * 32; frame++) {
  const time = 40 + frame * dt;
  const s = frame * dt;
  const boss = { x: core.x + 3.5 * Math.cos(s * 0.23), z: core.z + 3 * Math.sin(s * 0.31), exposed: false, exposedTime: 0, cracks, core };
  const player = { x: core.x + 6 * Math.cos(s * 0.7), z: core.z + 5 * Math.sin(s * 0.9) };
  const faceDeg = (s * 25) % 360;
  let don = null;
  let [attack, part, t, telegraph, dir] = [-1, 0, 0, 0, 0];
  for (const [at, a, warn, active, rec, deg] of attacks) {
    const u = s - at;
    if (u < 0 || u >= warn + active + rec) continue;
    part = u < warn ? 0 : u < warn + active ? 1 : 2;
    [attack, t, telegraph, dir] = [a, part === 0 ? u : part === 1 ? u - warn : u - warn - active, [warn, active, rec][part], deg];
    don = { name: NAMES[a], phase: PARTS[part], t, telegraph, dirDeg: deg };
  }
  let vach = null;
  for (const [at, open, after] of sits) {
    if (s >= at && s < at + open) { boss.exposed = true; boss.exposedTime = at + open - s; vach = { x: boss.x + 4, z: boss.z - 2.5 }; }
    if (s >= at + open) cracks = after;
  }
  boss.cracks = cracks;
  for (const at of hits) if (s >= at && s - dt < at) hp -= 20;
  out.push(`in ${[time, dt, boss.x, boss.z, player.x, player.z, faceDeg, hp, Number(boss.exposed), boss.exposedTime, cracks, attack, part, t, telegraph, dir, vach ? 1 : 0, vach?.x ?? 0, vach?.z ?? 0].join(' ')}`); // full precision: the port integrates these

  const D = (g) => wall(g);
  const d = dongTac.capNhat({ boss, don, faceDeg, mauThan: hp, player, D, time, dt, vach });
  if (frame % 11 !== 0) continue;
  row('body', d.dang.hang.filter((_, i) => i % 4 === 0 || i === d.dang.hang.length - 1).flat());
  row('back', d.dang.len.filter((_, i) => i % 4 === 0 || i === d.dang.len.length - 1).flat());
  TEN.forEach((n, i) => row(`arm${i}`, d.dang.cang[n].flat()));
  row('head', [...d.dang.dau.slice(0, 3), d.dang.ngua, d.dang.dai, d.mat, d.ham, d.xoe, d.vo, d.nac, d.sangLoi, d.trang.loi, d.huong, d.mo]);
  row('numbers', Object.values(d.P));
  row('claws', TEN.flatMap((n) => d.chan[n].p));
}
// Leaving the nest: the slide off the pillar from a scripted coil, then the landing with a fresh motion.
const coil = CHO_THAN.map(([v]) => [3 * Math.cos(6 * v), 0.6 + 2 * v, 3 * Math.sin(6 * v), 0.3 + 0.4 * v]);
const leave = createRoiTo({ hang0: coil, dau0: [0.5, 2.9, -1.2], mat0: -2, ngua0: 0.3, ham0: 1 });
for (let i = 0; i <= 15; i++) {
  const T = 0.75 + i * 0.05;
  const d = leave.dang(T);
  row('leave', [T]);
  row('body', d.dang.hang.filter((_, k) => k % 4 === 0 || k === d.dang.hang.length - 1).flat());
  row('back', d.dang.len.filter((_, k) => k % 4 === 0 || k === d.dang.len.length - 1).flat());
  TEN.forEach((n, k) => row(`arm${k}`, d.dang.cang[n].flat()));
  row('scene', [...d.dang.dau.slice(0, 3), d.dang.ngua, d.dang.dai, d.mat, d.ham, d.xoe, d.moc, d.co.tu, d.co.lui, Number(d.giap1)]);
}
dongTac = createDongTac2();
out.push('reset');
for (let frame = 0; frame <= 60; frame++) {
  const time = 90 + frame * dt;
  const roi = 1.5 + frame * dt;
  const boss = { x: core.x - 3.2, z: core.z, exposed: false, exposedTime: 9, cracks: 0, core };
  const player = { x: core.x - 8, z: core.z + 2 };
  const faceDeg = roi < 1.55 ? 180 : (Math.atan2(player.z - boss.z, player.x - boss.x) * 180) / Math.PI;
  const left = roi < 2 ? roi : null;
  out.push(`in ${[time, dt, boss.x, boss.z, player.x, player.z, faceDeg, 900, 0, 9, 0, -1, 0, 0, 0, 0, 0, 0, 0, left ?? -1].join(' ')}`);
  const d = dongTac.capNhat({ boss, don: null, faceDeg, mauThan: 900, player, D: (g) => wall(g), time, dt, roi: left });
  if (frame % 5 !== 0) continue;
  row('body', d.dang.hang.filter((_, i) => i % 4 === 0 || i === d.dang.hang.length - 1).flat());
  TEN.forEach((n, i) => row(`arm${i}`, d.dang.cang[n].flat()));
  row('numbers', Object.values(d.P));
  row('claws', TEN.flatMap((n) => d.chan[n].p));
}
// Dying: the core is open after a ram, then breaks.
dongTac = createDongTac2();
out.push('reset');
for (let frame = 0; frame <= 150; frame++) {
  const time = 120 + frame * dt;
  const dead = frame >= 30;
  const boss = { x: core.x - 5, z: core.z + 1, exposed: !dead, exposedTime: 5, cracks: 3, core, state: dead ? 'dead' : 'p2' };
  const player = { x: core.x - 11, z: core.z + 3 };
  out.push(`in ${[time, dt, boss.x, boss.z, player.x, player.z, 20, 900, dead ? 0 : 1, 5, 3, -1, 0, 0, 0, 0, 1, boss.x + 4, boss.z, -1, dead ? 1 : 0].join(' ')}`);
  const d = dongTac.capNhat({ boss, don: null, faceDeg: 20, mauThan: 900, player, D: (g) => wall(g), time, dt, vach: { x: boss.x + 4, z: boss.z } });
  if (frame % 7 !== 0 && frame !== 150) continue;
  row('body', d.dang.hang.filter((_, i) => i % 4 === 0 || i === d.dang.hang.length - 1).flat());
  row('back', d.dang.len.filter((_, i) => i % 4 === 0 || i === d.dang.len.length - 1).flat());
  TEN.forEach((n, i) => row(`arm${i}`, d.dang.cang[n].flat()));
  row('death', [...d.dang.dau.slice(0, 3), d.dang.ngua, d.mat, d.ham, d.xoe, d.vo, d.nac, d.giapRoi, d.xac, ...(dead ? [...d.dang.cang.giap0[0].slice(0, 3), ...d.dang.cang.giap1[0].slice(0, 3)] : [])]);
  row('numbers', Object.values(d.P));
}
const folder = join(dirname(fileURLToPath(import.meta.url)), '../../Assets/_Project/Tests/EditMode/Gameplay');
writeFileSync(join(folder, 'ScrapmawGolden2.txt'), out.join('\n') + '\n');
console.log(out.length, 'lines');
