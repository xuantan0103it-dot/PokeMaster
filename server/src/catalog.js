/**
 * Game catalog = client data (Assets/Resources, shipped with the game)
 *              + detail data (Assets/Data/Database, extra fields/records only).
 * Each fact is stored once; this module joins both halves on the key declared in schema.json.
 */
const fs = require('fs');
const path = require('path');

const ROOT = path.resolve(__dirname, '../..');
const CLIENT_DIR = path.join(ROOT, 'Assets/Resources');
const DETAIL_DIR = path.join(ROOT, 'Assets/Data/Database');

const files = new Map();
function readJson(full) {
  if (!files.has(full)) {
    files.set(full, JSON.parse(fs.readFileSync(full, 'utf8').replace(/^\uFEFF/, '')));
  }
  return files.get(full);
}

const schema = readJson(path.join(DETAIL_DIR, 'schema.json')).tables;
const tables = new Map();

const clientRows = (ref) => {
  const [file, name] = ref.split('#');
  return readJson(path.join(CLIENT_DIR, file))[name] || [];
};

/** Joined table: Map(key -> record) for keyed tables, raw JSON for the others. */
function getTable(name) {
  if (tables.has(name)) return tables.get(name);
  const def = Object.hasOwn(schema, name) ? schema[name] : null;
  if (!def) return null;

  const detail = def.detail ? readJson(path.join(DETAIL_DIR, def.detail))[name] : null;
  let result;
  if (!def.key) {
    result = detail ?? clientRows(def.client);
  } else {
    result = new Map();
    if (def.client) {
      for (const row of clientRows(def.client)) result.set(String(row[def.clientKey || def.key]), row);
    }
    for (const [key, extra] of Object.entries(detail || {})) {
      result.set(key, { ...extra, ...result.get(key) });
    }
  }
  tables.set(name, result);
  return result;
}

/** Expands {"$ref":"table:id"} links and pets.qhGroup. */
function resolve(value) {
  if (Array.isArray(value)) return value.map(resolve);
  if (!value || typeof value !== 'object') return value;
  const out = {};
  if (typeof value.$ref === 'string') {
    const [table, id] = value.$ref.split(':');
    const target = getTable(table)?.get(id) || {};
    Object.assign(out, target);
    const element = getTable('elements')[target.element];
    if (element) Object.assign(out, { elementVi: element.vi, elementColor: element.color });
  }
  for (const [k, v] of Object.entries(value)) {
    if (k === '$ref') continue;
    if (k === 'qhGroup') out.qh = getTable('qhGroups')[v];
    else out[k] = resolve(v);
  }
  return out;
}

const tableNames = () => Object.keys(schema);

function getRecord(name, key) {
  const table = getTable(name);
  if (!table) return null;
  const row = table instanceof Map ? table.get(String(key)) : Object.hasOwn(table, key) ? table[key] : null;
  return row == null ? null : resolve(row);
}

function query(name, { q = '', offset = 0, limit = 50 } = {}) {
  const table = getTable(name);
  if (!table) return null;
  if (!(table instanceof Map) && !Array.isArray(table)) return { total: Object.keys(table).length, items: table };
  let rows = table instanceof Map ? [...table.values()] : table;
  const needle = String(q).trim().toLowerCase();
  if (needle) {
    rows = rows.filter((r) =>
      Object.values(r).some((v) => (typeof v === 'string' || typeof v === 'number') && String(v).toLowerCase().includes(needle))
    );
  }
  const from = Math.max(0, Number(offset) || 0);
  const size = Math.min(500, Math.max(1, Number(limit) || 50));
  return { total: rows.length, items: rows.slice(from, from + size).map(resolve) };
}

module.exports = { ROOT, CLIENT_DIR, clientRows, getTable, getRecord, query, resolve, tableNames };
