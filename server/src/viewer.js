/**
 * Web asset viewers (/viewer). The original viewers shipped base64 copies of every GLB/texture and
 * inlined whole databases; here both are generated on demand from the single copy under Assets/.
 */
const fs = require('fs');
const path = require('path');
const express = require('express');
const catalog = require('./catalog');

const VIEWER_DIR = path.join(catalog.ROOT, 'web-viewer');
const VFX_DIR = path.join(VIEWER_DIR, 'data/skill_vfx');
const readJson = (p) => JSON.parse(fs.readFileSync(p, 'utf8'));

const routes = readJson(path.join(VIEWER_DIR, 'asset-routes.json'));
const aliases = readJson(path.join(catalog.ROOT, 'Assets/Data/Catalog/asset_aliases.json'));

// <script src="data/<variable>.js"> -> [catalog table, records that have a viewer]
const DATASETS = {
  pokemonData: 'pokemonModels',
  ALL_FX: 'effectModels',
  dollData: 'dollModels',
  fashionData: 'fashionModels',
  mountData: 'mountModels',
  mapsData: 'mapModels',
};

const GLB_LOADERS = {
  Pokemon_3D_Web: 'onPokemonGlbLoaded',
  Effects_3D_Web: 'onEffectGlbLoaded',
  Doll_3D_Web: 'onDollGlbLoaded',
  Fashion_3D_Web: 'onFashionGlbLoaded',
  Thu_Cuoi_3D_Web: 'onMountGlbLoaded',
  Ban_Do_Hoan_Chinh_3D: 'onMapGlbLoaded',
};

const SAFE_NAME = /^[\w.()&' -]+$/;

/** Original asset path (as stored in the databases) -> file on disk, or null. */
function resolveAsset(original) {
  const slash = original.lastIndexOf('/');
  const dir = original.slice(0, slash);
  const name = original.slice(slash + 1);
  if (!Object.hasOwn(routes, dir) || !SAFE_NAME.test(name) || name.startsWith('.')) return null;
  const names = [name, name.replace(/\.(jpe?g|gif)$/i, '.png')];
  for (const n of names) {
    const target = `${routes[dir]}/${n}`;
    const full = path.join(catalog.ROOT, aliases[target] || target);
    if (fs.existsSync(full)) return full;
  }
  return null;
}

const sendScript = (res, body) => res.type('application/javascript').set('Cache-Control', 'public, max-age=3600').send(body);

const router = express.Router();

router.get('/data/:name.js', (req, res) => {
  const { name } = req.params;
  if (!Object.hasOwn(DATASETS, name)) return res.status(404).end();
  const rows = [...catalog.getTable(DATASETS[name]).values()].map(catalog.resolve);
  sendScript(res, `const ${name} = ${JSON.stringify(rows)};`);
});

router.get('/:group/js_data/:id.js', (req, res) => {
  const { group, id } = req.params;
  if (!Object.hasOwn(GLB_LOADERS, group)) return res.status(404).end();
  const dir = group === 'Ban_Do_Hoan_Chinh_3D' ? group : `${group}/glb`;
  const file = resolveAsset(`${dir}/${id}.glb`);
  if (!file) return res.status(404).end();
  sendScript(res, `window.${GLB_LOADERS[group]}(${JSON.stringify(id)}, "${fs.readFileSync(file).toString('base64')}");`);
});

router.get('/Pokemon_3D_Web/skill_vfx/:id.js', (req, res) => {
  const { id } = req.params;
  const file = path.join(VFX_DIR, `${id}.json`);
  if (!SAFE_NAME.test(id) || !fs.existsSync(file)) return res.status(404).end();
  const vfx = readJson(file);
  vfx.textures = vfx.textures.map((t) => fs.readFileSync(path.join(catalog.ROOT, t)).toString('base64'));
  for (const [mesh, hash] of Object.entries(vfx.meshes)) {
    vfx.meshes[mesh] = readJson(path.join(VFX_DIR, 'meshes', `${hash}.json`));
  }
  sendScript(res, `window.onPokemonSkillVfxLoaded(${JSON.stringify(id)},${JSON.stringify(vfx)});`);
});

router.use(express.static(VIEWER_DIR));

router.get(/^\/(.+)$/, (req, res) => {
  const file = resolveAsset(req.params[0]);
  if (!file) return res.status(404).end();
  res.sendFile(file, { maxAge: '1h' });
});

module.exports = { router, resolveAsset };
