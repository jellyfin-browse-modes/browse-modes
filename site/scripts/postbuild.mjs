import { copyFile, mkdir } from 'node:fs/promises';
import { fileURLToPath } from 'node:url';
import path from 'node:path';

const siteRoot = path.resolve(path.dirname(fileURLToPath(import.meta.url)), '..');
const repoRoot = path.resolve(siteRoot, '..');
const dist = path.join(siteRoot, 'dist');

await mkdir(path.join(dist, 'tv'), { recursive: true });
await copyFile(path.join(repoRoot, 'manifest.json'), path.join(dist, 'manifest.json'));
await copyFile(path.join(repoRoot, 'tv', 'index.html'), path.join(dist, 'tv', 'index.html'));

console.log('postbuild: copied manifest.json and tv/index.html into dist/');
