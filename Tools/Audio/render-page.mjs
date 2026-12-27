// Runs inside the headless browser started by export-audio.mjs.
const RATE = 48000;
const PEAK = 0.89;
const LOOP_BLEND_SECONDS = 0.5;
const PHRASE_SECONDS = 9;
const SILENCE = 10 ** (-66 / 20);

// Demo names -> file names. The rate is the lowest that still holds the layer's highest partials.
const SONGS = {
  tram: {
    id: 'Station',
    layers: { phim: ['Keys', 24000], phimDu: ['KeysFull', 24000], bass: ['Bass', 16000], xat: ['Percussion', 32000], moc: ['Mallet', 32000], sao: ['Flute', 24000] },
  },
  ngoai: {
    id: 'Void',
    layers: { nen: ['Pad', 24000], chude: ['Theme', 32000], giua: ['Mid', 24000], xa: ['Far', 16000], nha: ['Home', 24000], nguyhiem: ['Danger', 16000] },
  },
};
const PHRASES = {
  sao3: 'ThreeStars',
  banVe: 'Blueprint',
  'sua:KH04': 'Repair_KH04',
  'sua:KH05': 'Repair_KH05',
  'sua:KH06': 'Repair_KH06',
  'sua:KH07': 'Repair_KH07',
  'sua:ENG1': 'Repair_ENG1',
  ngayMoi: 'NewDay',
};

const post = (path, body) =>
  fetch(path, { method: 'POST', body }).then((r) => {
    if (!r.ok) throw new Error(`${path}: ${r.status}`);
  });
const log = (text) => post('/log', text);

function toWav(channels, rate) {
  const count = channels.length;
  const length = channels[0].length;
  const view = new DataView(new ArrayBuffer(44 + length * count * 2));
  const word = (at, text) => [...text].forEach((c, i) => view.setUint8(at + i, c.charCodeAt(0)));
  word(0, 'RIFF');
  view.setUint32(4, 36 + length * count * 2, true);
  word(8, 'WAVEfmt ');
  view.setUint32(16, 16, true);
  view.setUint16(20, 1, true);
  view.setUint16(22, count, true);
  view.setUint32(24, rate, true);
  view.setUint32(28, rate * count * 2, true);
  view.setUint16(32, count * 2, true);
  view.setUint16(34, 16, true);
  word(36, 'data');
  view.setUint32(40, length * count * 2, true);
  let at = 44;
  for (let i = 0; i < length; i++) {
    for (const channel of channels) {
      view.setInt16(at, Math.round(Math.max(-1, Math.min(1, channel[i])) * 32767), true);
      at += 2;
    }
  }
  return view.buffer;
}

const save = (name, channels, rate) => post(`/file?name=${encodeURIComponent(name)}`, toWav(channels, rate));
const channelsOf = (buffer) => Array.from({ length: buffer.numberOfChannels }, (_, i) => buffer.getChannelData(i));
const peakOf = (channels) => channels.reduce((top, c) => c.reduce((t, v) => Math.max(t, Math.abs(v)), top), 0);

async function decode(base64) {
  const bytes = Uint8Array.from(atob(base64), (c) => c.charCodeAt(0));
  return new OfflineAudioContext(1, 1, RATE).decodeAudioData(bytes.buffer);
}

function toMono(buffer, from, seconds) {
  const start = Math.round(from * RATE);
  const length = Math.min(Math.round(seconds * RATE), buffer.length - start);
  const mono = new Float32Array(length);
  let power = 0;
  for (const channel of channelsOf(buffer)) {
    for (let i = 0; i < length; i++) {
      mono[i] += channel[start + i] / buffer.numberOfChannels;
      power += channel[start + i] ** 2 / buffer.numberOfChannels;
    }
  }
  // Two sides that differ partly cancel out when averaged; bring the loudness back.
  const monoPower = mono.reduce((sum, v) => sum + v * v, 0);
  if (buffer.numberOfChannels > 1 && monoPower > 0) {
    const gain = Math.min(Math.sqrt(power / monoPower), 1 / peakOf([mono]));
    for (let i = 0; i < length; i++) mono[i] *= gain;
  }
  return mono;
}

async function exportPack(name, folder) {
  const pack = await (await fetch(`/data/${name}.json`)).json();
  const entries = [];
  for (const sound of pack.am) {
    const files = [];
    for (const file of sound.file) {
      const buffer = await decode(file.am);
      const mono = toMono(buffer, sound.lap ? pack.le : 0, file.dai);
      const peak = peakOf([mono]);
      if (peak < SILENCE) throw new Error(`${file.ten} decoded to silence`);
      await save(`${folder}/${file.ten}.wav`, [mono], RATE);
      files.push(file.ten);
      await log(`${file.ten} ch=${buffer.numberOfChannels} s=${(mono.length / RATE).toFixed(3)} peak=${peak.toFixed(3)}`);
    }
    entries.push({ id: sound.ten, isLoop: !!sound.lap, files });
  }
  return entries;
}

// Two rounds are rendered and the second kept, so the tails of the last notes already ring at its start.
// Its end is blended into what came right before it: free-running noise and chorus meet without a click.
async function renderStem(engine, song, layer, rate) {
  const context = new OfflineAudioContext(2, Math.round(song.dai * 2 * rate), rate);
  const alone = { ...song, lop: { [layer]: song.lop[layer] } };
  const player = engine.moBai(context, alone, context.destination, { batDau: 0, tu: 0, mucDau: 1 });
  player.lich(song.dai * 2);
  const rendered = channelsOf(await context.startRendering());
  const length = Math.round(song.dai * rate);
  const blend = Math.round(LOOP_BLEND_SECONDS * rate);
  return rendered.map((channel) => {
    const loop = channel.slice(length, length * 2);
    for (let i = 0; i < blend; i++) {
      const share = (i + 1) / blend;
      const at = length - blend + i;
      loop[at] = loop[at] * (1 - share) + channel[at] * share;
    }
    return loop;
  });
}

function normalize(channels) {
  const peak = peakOf(channels);
  const gain = peak / PEAK;
  for (const channel of channels) {
    for (let i = 0; i < channel.length; i++) channel[i] /= gain;
  }
  return gain;
}

async function exportMusic() {
  const [engine, { default: songs }, { CAU }] = await Promise.all([
    import('/src/nhac-may.mjs'),
    import('/src/nhac-a.mjs'),
    import('/src/nhac.mjs'),
  ]);
  const stems = [];
  for (const [name, { id, layers }] of Object.entries(SONGS)) {
    for (const [layer, [layerId, rate]] of Object.entries(layers)) {
      const channels = await renderStem(engine, songs[name], layer, rate);
      const gain = normalize(channels);
      const file = `MUS_${id}_${layerId}`;
      await save(`Music/${file}.wav`, channels, rate);
      stems.push({ id: file, song: id, layer: layerId, gain, seconds: songs[name].dai });
      await log(`${file} s=${songs[name].dai} gain=${gain.toFixed(3)}`);
    }
  }
  const phrases = [];
  for (const [name, id] of Object.entries(PHRASES)) {
    const rendered = [];
    for (const phrase of CAU[name]) {
      const context = new OfflineAudioContext(2, PHRASE_SECONDS * RATE, RATE);
      const store = engine.taoKho(context);
      for (const note of phrase) engine.datNot(context, store, context.destination, note, note[0]);
      const channels = channelsOf(await context.startRendering());
      let end = channels[0].length;
      while (end > 1 && channels.every((c) => Math.abs(c[end - 1]) < SILENCE * 0.1)) end -= 1;
      rendered.push(channels.map((c) => c.slice(0, end)));
    }
    // One gain for all variants of a phrase: the catalog keeps a single number per sound.
    const gain = Math.max(...rendered.map(peakOf)) / PEAK;
    const files = [];
    for (const [i, channels] of rendered.entries()) {
      for (const c of channels) c.forEach((v, at) => (c[at] = v / gain));
      const file = `MUS_Phrase_${id}_${i + 1}`;
      await save(`Music/${file}.wav`, channels, RATE);
      files.push(file);
    }
    phrases.push({ id: `MUS_Phrase_${id}`, gain, files });
    await log(`MUS_Phrase_${id} gain=${gain.toFixed(3)} s=${rendered.map((r) => (r[0].length / RATE).toFixed(2))}`);
  }
  return { stems, phrases };
}

try {
  const only = new URLSearchParams(location.search).get('only');
  if (!only || only === 'sfx') {
    const sounds = [...(await exportPack('bo-home', 'Sfx')), ...(await exportPack('bo-am', 'Sfx'))];
    await post('/manifest', JSON.stringify({ sounds }));
  }
  if (!only || only === 'voice') {
    await post('/manifest', JSON.stringify({ voices: (await exportPack('bo-giong', 'Voice')).map((v) => v.files[0]) }));
  }
  if (!only || only === 'music') await post('/manifest', JSON.stringify({ music: await exportMusic() }));
  await post('/done', '');
} catch (error) {
  await post('/fail', `${error.stack ?? error}`);
}
