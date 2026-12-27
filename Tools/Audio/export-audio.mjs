// Turns the design demo's sound packs into WAV files Unity can import and renders its synthesized
// music into looping stems. Needs only node 22 and an installed Edge or Chrome; nothing leaves this machine.
//
//   node Tools/Audio/export-audio.mjs --demo <demo source root> --data <folder with bo-am.json ...>
//        [--out Assets/NoventAssets/Audio] [--only sfx|voice|music] [--browser <path to msedge.exe>]
//
// The demo source root is the folder that holds src/am-thanh/nhac-a.mjs. The browser does the audio work
// (Opus decoding, Web Audio rendering) because no codec library is installed; this script serves it the
// inputs on 127.0.0.1 and writes what it posts back, plus audio-manifest.json for the catalog builder.
import { spawn } from 'node:child_process';
import { existsSync, mkdirSync, mkdtempSync, readFileSync, rmSync, writeFileSync } from 'node:fs';
import { createServer } from 'node:http';
import { tmpdir } from 'node:os';
import { dirname, join, resolve } from 'node:path';
import { fileURLToPath } from 'node:url';
import { parseArgs } from 'node:util';

const HERE = dirname(fileURLToPath(import.meta.url));
const TIMEOUT_MS = 15 * 60 * 1000;
const BROWSERS = [
  'C:/Program Files (x86)/Microsoft/Edge/Application/msedge.exe',
  'C:/Program Files/Google/Chrome/Application/chrome.exe',
];

const { values: args } = parseArgs({
  options: {
    demo: { type: 'string' },
    data: { type: 'string' },
    out: { type: 'string', default: join(HERE, '../../Assets/NoventAssets/Audio') },
    only: { type: 'string', default: '' },
    browser: { type: 'string', default: BROWSERS.find(existsSync) },
  },
});
if (!args.demo || !args.data || !args.browser) {
  console.error('usage: node export-audio.mjs --demo <root> --data <folder> [--out <folder>] [--only sfx|voice|music] [--browser <exe>]');
  process.exit(2);
}

const out = resolve(args.out);
const manifestPath = join(out, 'audio-manifest.json');
const manifest = existsSync(manifestPath) ? JSON.parse(readFileSync(manifestPath, 'utf8')) : {};
const pages = {
  '/': ['text/html', () => readFileSync(join(HERE, 'render-page.html'))],
  '/render-page.mjs': ['text/javascript', () => readFileSync(join(HERE, 'render-page.mjs'))],
};
for (const name of ['nhac', 'nhac-a', 'nhac-may']) {
  pages[`/src/${name}.mjs`] = ['text/javascript', () => readFileSync(join(args.demo, 'src/am-thanh', `${name}.mjs`))];
}
for (const name of ['bo-am', 'bo-home', 'bo-giong']) {
  pages[`/data/${name}.json`] = ['application/json', () => readFileSync(join(args.data, `${name}.json`))];
}

const profile = mkdtempSync(join(tmpdir(), 'novent-audio-'));
let browser;
let files = 0;

function finish(code) {
  browser?.kill();
  server.close();
  server.closeAllConnections();
  setTimeout(() => {
    rmSync(profile, { recursive: true, force: true, maxRetries: 10, retryDelay: 200 });
    process.exit(code);
  }, 500);
}

async function receive(request, url) {
  const chunks = [];
  for await (const chunk of request) chunks.push(chunk);
  const body = Buffer.concat(chunks);
  switch (url.pathname) {
    case '/file': {
      const relative = url.searchParams.get('name');
      if (!/^(Sfx|Voice|Music)\/[A-Za-z0-9_]+\.wav$/.test(relative)) throw new Error(`refused file name ${relative}`);
      const target = join(out, relative);
      mkdirSync(dirname(target), { recursive: true });
      writeFileSync(target, body);
      files += 1;
      break;
    }
    case '/log':
      console.log(body.toString());
      break;
    case '/manifest':
      Object.assign(manifest, JSON.parse(body.toString()));
      mkdirSync(out, { recursive: true });
      writeFileSync(manifestPath, `${JSON.stringify(manifest, null, 2)}\n`);
      break;
    case '/done':
      console.log(`${files} files written to ${out}`);
      setTimeout(() => finish(0), 100);
      break;
    case '/fail':
      console.error(body.toString());
      setTimeout(() => finish(1), 100);
      break;
    default:
      throw new Error(`unknown post ${url.pathname}`);
  }
}

const server = createServer((request, response) => {
  const url = new URL(request.url, 'http://127.0.0.1');
  if (request.method === 'POST') {
    receive(request, url).then(
      () => response.end('ok'),
      (error) => {
        console.error(error);
        response.writeHead(500).end();
      },
    );
    return;
  }
  const page = pages[url.pathname];
  if (!page) {
    response.writeHead(404).end();
    return;
  }
  response.writeHead(200, { 'content-type': `${page[0]}; charset=utf-8` }).end(page[1]());
});

server.listen(0, '127.0.0.1', () => {
  const address = `http://127.0.0.1:${server.address().port}/?only=${encodeURIComponent(args.only)}`;
  browser = spawn(args.browser, ['--headless=new', '--disable-gpu', '--no-first-run', `--user-data-dir=${profile}`, address], {
    stdio: 'ignore',
  });
  setTimeout(() => {
    console.error('The browser did not finish in time.');
    finish(1);
  }, TIMEOUT_MS).unref();
});
