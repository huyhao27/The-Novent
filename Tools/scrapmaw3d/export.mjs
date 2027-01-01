// Dumps web 164's phase 1 Scrapmaw meshes, exactly as trum-3d/khoi.mjs builds them, for Unity.
// node Tools/scrapmaw3d/export.mjs <path to greybox-web>
// Data stays in three.js space; Unity mirrors the root's z. Vertex: position3 normal3 uv2 uv1(4) tooth4 uv3(4) color3.
import { writeFileSync } from 'node:fs';
import { resolve, join, dirname } from 'node:path';
import { pathToFileURL, fileURLToPath } from 'node:url';

const web = resolve(process.argv[2]);
const load = (p) => import(pathToFileURL(join(web, p)).href);
const T = await load('thu-vien/three.module.js');
const { taoDoNghe } = await load('src/nhan-vat/khoi.mjs');
const { taoKhoi } = await load('src/trum-3d/khoi.mjs');
const { SO, CHO_THAN, dang2 } = await load('src/trum-3d/so.mjs');

const textures = ['da', 'vo', 'loi', 'rang', 'khoang', 'voTrong', 'gan']; // the last three are phase 2 only
const hv = Object.fromEntries(textures.map((n) => [n, {}])); // stand-ins: vertex colours become ratios of the pattern's base
const khoi = taoKhoi(T, taoDoNghe(T), hv, 32);
const claw = khoi.cang;
const fingers = claw.ban.children.filter((c) => c.isGroup).map((n) => n.children[0]);
const tubes = [null, 'NEO-N', 'NEO-S', 'NEO-E', 'cang'];
const rigid = [khoi.mieng, khoi.dau, claw.ban, ...fingers];
const tubeOf = (m) => {
  if (m.parent === claw.nhom) return 4;
  const id = Object.keys(khoi.xucTu).find((k) => khoi.xucTu[k].nhom === m.parent);
  return id ? tubes.indexOf(id) : 0;
};

const meshes = [];
khoi.goc.traverse((m) => {
  if (!m.isMesh || m.material.side === T.BackSide) return;
  const pillar = m.layers.mask === 2;
  if (!pillar && m.layers.mask !== 1) return; // shadows and the pillar's tint share or repeat geometry
  const g = m.geometry;
  const a = g.attributes;
  const isTube = !!a.cho;
  const outline = m.parent.children.some((o) => o !== m && o.isMesh && o.material.side === T.BackSide
    && (o.geometry === g || o.geometry.attributes.position === a.position));
  const picture = m.material.uniforms?.coHinh?.value ? textures.find((n) => m.material.uniforms.nenHinh.value.equals(
    khoiBase(n))) : null;
  meshes.push({ m, g, isTube, pillar, outline, picture });
});
function khoiBase(n) { // base colour of a pattern, as khoi.mjs holds it
  const hex = { da: '#725C72', vo: '#AC8D80', loi: '#A75E5E', rang: '#F2C6A3', khoang: '#3A2F45', voTrong: '#6E5E60', gan: '#B9706C' }[n];
  return new T.Vector3(...[1, 3, 5].map((i) => parseInt(hex.slice(i, i + 2), 16) / 255));
}

// The two rings of teeth flare about their roots (khoi.mjs vanh): what each vertex needs for that.
const { r } = SO.dau;
const nh = SO.nanh;
const RAD = Math.PI / 180;
const rings = [
  nh.to.map(([a]) => [a * RAD, { chan: nh.chan, lui: 0 }]),
  nh.to.map(([a], i) => [((a + (nh.to[i + 1]?.[0] ?? nh.to[0][0] + 360)) / 2) * RAD, nh.nho]),
];
const teeth = meshes.filter((x) => !x.isTube && x.picture === 'rang' && x.m.parent === khoi.mieng);
if (teeth.length !== 2) throw new Error(`expected two rings of teeth, got ${teeth.length}`);

const here = dirname(fileURLToPath(import.meta.url));
function write(name, list) {
const out = [];
const int = (v) => { const b = Buffer.alloc(4); b.writeInt32LE(v); out.push(b); };
int(list.length);
for (const x of list) {
  const a = x.g.attributes;
  const n = x.isTube ? a.cho.count : a.position.count;
  const ring = teeth.indexOf(x);
  const part = x.part ?? (x.isTube ? tubeOf(x.m) : x.pillar ? -1 : rigid.indexOf(x.m.parent));
  if (!x.pillar && part < 0 && x.part === undefined) throw new Error('mesh with an unknown parent');
  const index = x.g.index.array;
  const vertenormals = x.outline && !x.isTube ? x.m.parent.children.find((o) => o.isMesh && o.material.side === T.BackSide
    && o.geometry.attributes.position === a.position).geometry.attributes.normal : null;
  [x.isTube ? 0 : x.pillar ? 2 : 1, part, textures.indexOf(x.picture), x.outline ? 1 : 0, (x.m.material.defines?.UV_THEO_ONG ? 1 : 0) + (x.noShadow ? 2 : 0), n, index.length].forEach(int);
  const v = new Float32Array(n * 23);
  const get = (att, i, c, or = 0) => (att ? att.getComponent(i, c) : or);
  for (let i = 0; i < n; i++) {
    const o = i * 23;
    for (let c = 0; c < 3; c++) v[o + c] = x.isTube ? a.cho.getComponent(i, c) : a.position.getComponent(i, c);
    // Normal: the shading normal; a rigid outline pushes along it scaled by the thinning in uv1.y.
    for (let c = 0; c < 3; c++) v[o + 3 + c] = x.isTube ? (c === 1 ? 1 : 0) : get(a.normal, i, c, 0);
    v[o + 6] = get(a.uvH, i, 0); v[o + 7] = get(a.uvH, i, 1);
    const thin = vertenormals ? Math.hypot(vertenormals.getX(i), vertenormals.getY(i), vertenormals.getZ(i)) : 0;
    v[o + 8] = x.isTube ? a.cho.getW(i) : get(a.nep, i, 0);
    v[o + 9] = x.isTube ? get(a.vien, i, 0) : thin;
    v[o + 10] = get(a.nhom, i, 0);
    v[o + 11] = get(a.am, i, 0);
    if (ring >= 0) {
      const [angle, o2] = rings[ring][Math.floor(i / (n / rings[ring].length))];
      v[o + 12] = Math.cos(angle); v[o + 13] = Math.sin(angle);
      v[o + 14] = r * o2.chan; v[o + 15] = 0.1 - r * (o2.lui ?? 0);
    }
    v[o + 16] = get(a.toi, i, 0); v[o + 17] = get(a.trong, i, 0); v[o + 18] = ring + 1; v[o + 19] = a.mon ? a.mon.getX(i) + 1 : 0;
    for (let c = 0; c < 3; c++) v[o + 20 + c] = get(a.mau, i, c);
  }
  out.push(Buffer.from(v.buffer));
  out.push(Buffer.from(Int32Array.from(index).buffer));
}
writeFileSync(join(here, `../../Assets/_Project/Resources/Boss3D/${name}.bytes`), Buffer.concat(out));
console.log(name, list.length, 'meshes', Buffer.concat(out).length, 'bytes; body rings', CHO_THAN.length);
}
write('ScrapmawPhase1', meshes);
for (const x of meshes) console.log(x.isTube ? 'tube' : x.pillar ? 'pillar' : 'rigid', x.isTube ? tubeOf(x.m) : rigid.indexOf(x.m.parent), x.picture, x.outline, x.isTube ? x.g.attributes.cho.count : x.g.attributes.position.count);

// ---- Phase 2: what khoi-2.mjs adds. The body, mouth and teeth are the phase 1 meshes. ----
const seen = new Set();
khoi.goc.traverse((m) => seen.add(m));
const rest = dang2();
khoi.datThan2(rest, { mat: 0 });
const claws = []; // claw tubes in the order C1, C2, C3
const added = [];
khoi.goc.traverse((m) => {
  if (seen.has(m) || !m.isMesh || !(m.layers.mask & 1)) return;
  const g = m.geometry;
  const a = g.attributes;
  const crystal = !!m.material.uniforms?.soRan;
  const back = m.material.side === T.BackSide;
  if (back && !crystal) return; // outline shells, redrawn from the same mesh
  const isTube = !!a.cho;
  const twins = m.parent.children.filter((o) => o !== m && o.isMesh && (o.geometry === g || o.geometry.attributes.position === a.position));
  const picture = m.material.uniforms?.coHinh?.value ? textures.find((n) => m.material.uniforms.nenHinh.value.equals(khoiBase(n))) : null;
  let part;
  if (isTube) {
    if (m.material.defines.SO_VONG === CHO_THAN.length) part = 0;
    else {
      if (!claws.includes(m.parent)) claws.push(m.parent);
      part = 5 + claws.indexOf(m.parent);
    }
  } else part = a.mon ? 0 : crystal ? (back ? 8 : 7) : 6; // solids: own matrix each, chest, crystal, crystal outline
  added.push({
    m, g, isTube, pillar: false, part, picture,
    outline: !crystal && twins.some((o) => o.material.side === T.BackSide),
    noShadow: !twins.some((o) => o.layers.mask === 16),
  });
});
write('ScrapmawPhase2', added);
for (const x of added) console.log(x.part, x.isTube ? 'tube' : x.g.attributes.mon ? 'solid-many' : 'solid', x.picture, x.outline, !x.noShadow, x.isTube ? x.g.attributes.cho.count : x.g.attributes.position.count);
