const test = require('node:test');
const assert = require('node:assert/strict');
const catalog = require('../src/catalog');

test('every table in schema.json loads and is not empty', () => {
  for (const name of catalog.tableNames()) {
    const t = catalog.getTable(name);
    const size = t instanceof Map ? t.size : Object.keys(t).length;
    assert.ok(size > 0, `${name} is empty`);
  }
});

test('joined tables contain all records', () => {
  const expected = { items: 5893, equips: 1777, pets: 942, skills: 4550, texings: 830, quests: 557, chapters: 28, masterLevels: 1000, pokemonModels: 1125 };
  for (const [name, n] of Object.entries(expected)) assert.equal(catalog.getTable(name).size, n, name);
});

test('every $ref and qhGroup points to an existing record', () => {
  const walk = (v) => {
    if (!v || typeof v !== 'object') return;
    if (v.$ref) {
      const [table, id] = v.$ref.split(':');
      assert.ok(catalog.getTable(table).has(id), v.$ref);
    }
    if ('qhGroup' in v) assert.ok(catalog.getTable('qhGroups')[v.qhGroup]);
    Object.values(v).forEach(walk);
  };
  for (const t of ['pets', 'specialPets']) for (const row of catalog.getTable(t).values()) walk(row);
});

test('client values win over detail values and unknown tables are rejected', () => {
  const sticker = catalog.getRecord('stickers', 3001);
  assert.equal(sticker.needShards, 100);
  assert.equal(catalog.getTable('__proto__'), null);
  assert.equal(catalog.query('constructor'), null);
});
