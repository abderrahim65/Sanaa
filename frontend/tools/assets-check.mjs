import { readdirSync, readFileSync, statSync, existsSync } from 'node:fs';
import { join, resolve } from 'node:path';

const root = resolve(import.meta.dirname, '..');
const MAX_GLB_BYTES = 3 * 1024 * 1024;
const MAX_POSTER_BYTES = 150 * 1024;
const MAX_SEQUENCE_BYTES = 4 * 1024 * 1024;

let failed = false;

function checkDir(dir, maxBytes, label) {
  if (!existsSync(dir)) return;
  for (const entry of readdirSync(dir)) {
    if (entry.endsWith('.md')) continue;
    const full = join(dir, entry);
    const stat = statSync(full);
    if (!stat.isFile()) continue;
    if (stat.size > maxBytes) {
      console.error(`FAIL ${label}: ${entry} is ${(stat.size / 1024).toFixed(1)} KB (limit ${(maxBytes / 1024).toFixed(0)} KB)`);
      failed = true;
    } else {
      console.log(`OK   ${label}: ${entry} (${(stat.size / 1024).toFixed(1)} KB)`);
    }
  }
}

checkDir(join(root, 'public', 'models'), MAX_GLB_BYTES, 'GLB');
checkDir(join(root, 'public', 'images'), MAX_POSTER_BYTES, 'Poster');

const sequencesRoot = join(root, 'public', 'sequences');
if (existsSync(sequencesRoot)) {
  for (const seq of readdirSync(sequencesRoot)) {
    const seqDir = join(sequencesRoot, seq);
    if (!statSync(seqDir).isDirectory()) continue;
    let total = 0;
    for (const file of readdirSync(seqDir)) {
      const stat = statSync(join(seqDir, file));
      if (stat.isFile()) total += stat.size;
    }
    if (total > MAX_SEQUENCE_BYTES) {
      console.error(`FAIL Sequence ${seq}: ${(total / 1024 / 1024).toFixed(2)} MB (limit 4.00 MB)`);
      failed = true;
    } else {
      console.log(`OK   Sequence ${seq}: ${(total / 1024 / 1024).toFixed(2)} MB`);
    }
  }
}

const indexHtml = readFileSync(join(root, 'src', 'index.html'), 'utf-8');
if (/<link[^>]+href=["']https?:/i.test(indexHtml) || /<script[^>]+src=["']https?:/i.test(indexHtml)) {
  console.error('FAIL index.html contains an external http(s) <link> or <script>.');
  failed = true;
} else {
  console.log('OK   index.html has zero external http(s) links or scripts.');
}

if (failed) {
  process.exit(1);
}
console.log('All asset and offline checks passed.');
