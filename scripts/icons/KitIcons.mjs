// Builds Elin Kit's icon set: the Tabler icons named in icons.json, numbered from U+E000 in list
// order, written as a generated C# file with the icon constants and the outlines as base64.
// The kit draws the outlines itself (UiIconRaster.cs), so no font is installed or loaded.
// Run it through scripts/KitIcons.ps1, which installs the two npm packages it needs.
import fs from 'node:fs';
import path from 'node:path';
import crypto from 'node:crypto';
import { createRequire } from 'node:module';

const [, , listPath, outPath, modulesDir, previewPath] = process.argv;
if (!listPath || !outPath || !modulesDir) throw new Error('usage: KitIcons.mjs <icons.json> <UiIconSet.cs> <npm folder> [preview.html]');
const require = createRequire(path.join(path.resolve(modulesDir), 'package.json'));
const { Font } = require('fonteditor-core');
const tabler = path.dirname(require.resolve('@tabler/icons-webfont/package.json'));
const version = JSON.parse(fs.readFileSync(path.join(tabler, 'package.json'), 'utf8')).version;

// Icon name -> code point, from the stylesheet that ships beside each font.
function codePoints(css) {
  const map = new Map();
  for (const m of fs.readFileSync(path.join(tabler, 'dist', css), 'utf8').matchAll(/\.ti-([a-z0-9-]+):before\s*\{\s*content:\s*"\\([0-9a-f]+)"/g))
    map.set(m[1], parseInt(m[2], 16));
  return map;
}
const sources = {
  outline: { css: 'tabler-icons.css', ttf: 'tabler-icons.ttf' },
  filled: { css: 'tabler-icons-filled.css', ttf: 'tabler-icons-filled.ttf' },
};
for (const s of Object.values(sources)) s.codes = codePoints(s.css);

const icons = JSON.parse(fs.readFileSync(listPath, 'utf8')).icons;
const seen = new Set();
const problems = [];
for (const i of icons) {
  if (!/^[A-Z][A-Za-z0-9]*$/.test(i.name)) problems.push(`bad name ${i.name}`);
  if (seen.has(i.name)) problems.push(`duplicate name ${i.name}`);
  seen.add(i.name);
  i.set = i.filled ? 'filled' : 'outline';
  i.from = sources[i.set].codes.get(i.icon);
  if (i.from === undefined) problems.push(`no ${i.set} icon "${i.icon}" for ${i.name}`);
}
if (problems.length) throw new Error(problems.join('\n'));

// One code point per source glyph, in list order; two names for one glyph share it.
const assigned = new Map();
let next = 0xe000;
for (const i of icons) {
  const key = i.set + ':' + i.icon;
  if (!assigned.has(key)) assigned.set(key, next++);
  i.code = assigned.get(key);
}

function subset(set) {
  const wanted = icons.filter(i => i.set === set);
  if (!wanted.length) return null;
  const font = Font.create(fs.readFileSync(path.join(tabler, 'dist/fonts', sources[set].ttf)), {
    type: 'ttf', subset: [...new Set(wanted.map(i => i.from))], hinting: false, kerning: false, compound2simple: true,
  });
  const data = font.get();
  const found = new Set();
  for (const g of data.glyf) {
    const hit = wanted.find(i => (g.unicode || []).includes(i.from));
    g.unicode = hit ? [hit.code] : [];
    if (hit) { g.name = 'kit-' + (set === 'filled' ? 'filled-' : '') + hit.icon; found.add(hit.from); }
  }
  const lost = wanted.filter(i => !found.has(i.from)).map(i => i.icon);
  if (lost.length) throw new Error(`the ${set} font gave no glyph for: ${lost.join(', ')}`);
  return { font, data };
}
const outline = subset('outline');
const filled = subset('filled');
const data = outline.data;
if (filled) {
  if (filled.data.head.unitsPerEm !== data.head.unitsPerEm) throw new Error('the two fonts differ in unitsPerEm');
  data.glyf.push(...filled.data.glyf.filter(g => g.unicode.length));
}
for (const key of ['fontFamily', 'fullName', 'uniqueSubFamily', 'postScriptName'])
  data.name[key] = key === 'postScriptName' ? 'ElinKitIcons' : 'Elin Kit Icons';
outline.font.set(data);
// The font itself is only for the preview page.
const ttf = Buffer.from(outline.font.write({ type: 'ttf', hinting: false }));

// Outlines: per glyph a byte with its contour count, per contour a 16-bit point count, per point
// three bytes: x (10 bits), y (10 bits, downward from the top of the em box) and the on-curve flag.
// The em box is 1000 units and holds the 24-unit grid the icons are drawn on.
const { unitsPerEm } = data.head;
const top = data.hhea.ascent;
if (unitsPerEm !== 1000 || top - data.hhea.descent !== 1000) throw new Error(`unexpected metrics: unitsPerEm ${unitsPerEm}, ascent ${top}, descent ${data.hhea.descent}`);
const byCode = new Map();
for (const g of data.glyf) for (const u of g.unicode || []) byCode.set(u, g);
const bytes = [];
let points = 0;
for (let code = 0xe000; code < next; code++) {
  const contours = (byCode.get(code).contours || []).filter(c => c.length > 1);
  if (!contours.length || contours.length > 255) throw new Error(`glyph ${code.toString(16)} has ${contours.length} contours`);
  bytes.push(contours.length);
  for (const c of contours) {
    bytes.push(c.length & 255, c.length >> 8);
    for (const p of c) {
      const x = Math.round(p.x), y = Math.round(top - p.y);
      if (x < 0 || x > 1000 || y < 0 || y > 1000) throw new Error(`glyph ${code.toString(16)} leaves the em box at ${p.x},${p.y}`);
      const v = x | y << 10 | (p.onCurve ? 1 << 20 : 0);
      bytes.push(v & 255, v >> 8 & 255, v >> 16);
      points++;
    }
  }
}
const shapes = Buffer.from(bytes);

const esc = c => '\\u' + c.toString(16).toUpperCase().padStart(4, '0');
const consts = icons.map(i => `Ic${i.name}="${esc(i.code)}"`);
const lines = [];
for (let i = 0; i < consts.length; i += 6) lines.push('            ' + consts.slice(i, i + 6).join(', '));
const b64 = ttf.toString('base64');
const chunks = shapes.toString('base64').match(/.{1,160}/g).map(c => `            "${c}"`);
const cs = `// Generated by scripts/KitIcons.ps1 from src/assets/icons/icons.json. Do not edit by hand.
// The outlines are Tabler Icons ${version} (MIT, Copyright (c) 2020-2026 Pawel Kuna); the package ships the license.
namespace HamElinKit {
    public sealed partial class Lab {
        const string
${lines.join(',\n')};
        const int IconSetGlyphs=${assigned.size};
        // The outlines of the glyphs from U+E000 on; UiIconRaster.cs reads them.
        const string IconSetData=
${chunks.join('+\n')};
    }
}
`;
fs.writeFileSync(outPath, cs.replace(/\n/g, '\r\n'));

if (previewPath) {
  const cell = i => `<div class="c"><i>&#x${i.code.toString(16)};</i><b>${i.name}</b><u>${i.icon}${i.filled ? ' (filled)' : ''}</u></div>`;
  fs.writeFileSync(previewPath, `<!doctype html><meta charset="utf-8"><style>
@font-face{font-family:k;src:url(data:font/ttf;base64,${b64})}
body{background:#383838;color:#d2d2d2;font:12px "Segoe UI",sans-serif;margin:16px}
.g{display:grid;grid-template-columns:repeat(10,1fr);gap:6px}
.c{background:#2e2e2e;border-radius:4px;padding:8px 4px;text-align:center}
i{font:normal 32px k;display:block;color:#f0f0f0}b{display:block;font-weight:600}u{text-decoration:none;color:#929292;font-size:10px}
.s i{font-size:16px;display:inline-block;width:22px}
</style><div class="g">${icons.map(cell).join('')}</div>
<p class="s">${icons.map(i => `<i>&#x${i.code.toString(16)};</i>`).join('')}</p>`);
}
console.log(`Elin Kit icons: ${icons.length} names, ${assigned.size} glyphs, ${points} points, ${shapes.length} bytes, Tabler ${version}`);
