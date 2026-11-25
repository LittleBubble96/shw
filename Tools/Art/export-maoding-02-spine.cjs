const fs = require('node:fs');
const path = require('node:path');
const crypto = require('node:crypto');

const sharp = require(process.env.SHW_ART_SHARP || path.join(
  process.env.USERPROFILE, '.cache/codex-runtimes/codex-primary-runtime/dependencies/node/node_modules/sharp'
));
const root = path.resolve(__dirname, '../..');
const project = path.join(root, 'TEngine/UnityProject');
const source = path.join(project, 'Assets/AssetOther/Layer Lab/2D Characters-Cute Adventurers/Export');
const art = path.join(root, 'Doc/Art/JieMao/StaticAssembly/MaoDing-02');
const runtime = path.join(project, 'Assets/AssetRaw/Actor/JieMao/MaoDingStatic02');
const editable = path.join(art, 'SpineSource');
const textureName = 'maoding.png';
const scale = 4;

function parseRegions(atlas) {
  const regions = new Map();
  let current;
  for (const raw of atlas.split(/\r?\n/)) {
    const line = raw.trim();
    if (!line) continue;
    const split = line.indexOf(':');
    if (split < 0) {
      current = {};
      regions.set(line, current);
    } else if (current) {
      current[line.slice(0, split)] = line.slice(split + 1).trim();
    }
  }
  return regions;
}

function sha256(data) {
  return crypto.createHash('sha256').update(data).digest('hex');
}

async function build() {
  const sourceJson = fs.readFileSync(path.join(source, 'redhood.json'));
  const data = JSON.parse(sourceJson);
  const skin = data.skins.find(entry => entry.name === 'skin_3');
  if (!skin) throw new Error('Missing soldier prototype skin_3');
  const names = new Set();
  for (const attachments of Object.values(skin.attachments)) {
    for (const [key, attachment] of Object.entries(attachments)) {
      names.add(attachment.path || attachment.name || key);
    }
  }

  const sourceRegions = parseRegions(fs.readFileSync(path.join(source, 'redhood.atlas.txt'), 'utf8'));
  const approvedAtlas = path.join(art, 'maoding-static-atlas.png');
  const entries = [];
  for (const name of names) {
    const region = sourceRegions.get(name);
    if (!region?.bounds) throw new Error(`Missing original atlas region ${name}`);
    const [left, top, width, height] = region.bounds.split(',').map(Number);
    const offsets = region.offsets ? region.offsets.split(',').map(Number) : [0, 0, width, height];
    const rotated = region.rotate === '90';
    if (region.rotate && !rotated) throw new Error(`Unsupported atlas rotation: ${name}`);
    const part = fs.readFileSync(path.join(art, 'Parts', `${path.basename(name)}.png`));
    const meta = await sharp(part).metadata();
    if (!meta.hasAlpha || meta.width !== offsets[2] * scale || meta.height !== offsets[3] * scale) {
      throw new Error(`Cutout no longer matches the original canvas: ${name}`);
    }
    const imageWidth = (rotated ? height : width) * scale;
    const imageHeight = (rotated ? width : height) * scale;
    const packed = await sharp(approvedAtlas).extract({
      left: left * scale, top: top * scale, width: imageWidth, height: imageHeight
    }).png().toBuffer();
    entries.push({ name, width, height, offsets, rotated, part, packed, imageWidth, imageHeight });
  }

  // Only atlas locations change. Keep the original UV rotation and trimmed-region ratios.
  const size = 1024;
  const gap = 8;
  const layers = [];
  const lines = [textureName, `size: ${size},${size}`, 'filter: Linear,Linear', 'pma: false'];
  let x = gap;
  let y = gap;
  let rowHeight = 0;
  entries.sort((a, b) => b.imageHeight - a.imageHeight);
  for (const entry of entries) {
    if (x + entry.imageWidth + gap > size) {
      x = gap;
      y += rowHeight + gap;
      rowHeight = 0;
    }
    if (y + entry.imageHeight + gap > size) throw new Error('Atlas overflow');
    layers.push({ input: entry.packed, left: x, top: y });
    lines.push(entry.name, `bounds: ${x},${y},${entry.width * scale},${entry.height * scale}`);
    lines.push(`offsets: ${entry.offsets.map(value => value * scale).join(',')}`);
    if (entry.rotated) lines.push('rotate: 90');
    entry.position = [x, y];
    x += entry.imageWidth + gap;
    rowHeight = Math.max(rowHeight, entry.imageHeight);
  }
  const texture = await sharp({ create: {
    width: size, height: size, channels: 4, background: { r: 0, g: 0, b: 0, alpha: 0 }
  } }).composite(layers).png().toBuffer();

  const json = { ...data, skeleton: { ...data.skeleton, images: './PartsNative/' }, skins: [{ ...skin, name: 'maoding' }] };
  // The upstream audio location is machine-specific; timeline data and event names remain available.
  delete json.skeleton.audio;
  json.skeleton.hash = sha256(texture).slice(0, 16);
  const jsonText = JSON.stringify(json);
  fs.mkdirSync(runtime, { recursive: true });
  fs.mkdirSync(editable, { recursive: true });
  fs.writeFileSync(path.join(runtime, textureName), texture);
  fs.writeFileSync(path.join(runtime, 'maoding.atlas.txt'), `${lines.join('\n')}\n`);
  fs.writeFileSync(path.join(runtime, 'maoding.json'), jsonText);
  fs.writeFileSync(path.join(editable, 'maoding.json'), jsonText);
  for (const entry of entries) {
    const name = path.join(editable, 'PartsNative', `${entry.name}.png`);
    fs.mkdirSync(path.dirname(name), { recursive: true });
    await sharp(entry.part).resize(entry.offsets[2], entry.offsets[3]).png().toFile(name);
  }
  const report = {
    source: 'MaoDing-02', sourceJsonSha256: sha256(sourceJson), skin: 'maoding', prototype: 'skin_3',
    atlasSize: [size, size], textureSha256: sha256(texture), animations: Object.keys(data.animations),
    regions: entries.map(entry => ({ name: entry.name, position: entry.position, approvedPartSha256: sha256(entry.part) }))
  };
  fs.writeFileSync(path.join(art, 'spine-export.json'), `${JSON.stringify(report, null, 2)}\n`);
  console.log(JSON.stringify({ runtime, editable, regions: report.regions.length, animations: report.animations }));
}

build().catch(error => { console.error(error); process.exitCode = 1; });
