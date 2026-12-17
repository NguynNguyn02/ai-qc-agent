// Kiểm thử chính Oracle (Mục 6.3.1): mẫu đúng, sai, thiếu dữ liệu, sai kiểu, mutation.
import assert from 'node:assert/strict';
import { test } from 'node:test';
import path from 'node:path';
import { fileURLToPath } from 'node:url';
import { loadBundle } from '../src/assets.js';
import { aggregate, evaluateAssertion, type Observations } from '../src/oracle-engine.js';

const assets = path.resolve(path.dirname(fileURLToPath(import.meta.url)), '../../../qc-assets');
const bundle = loadBundle(assets, 'ORDER-001');
const fixtureExpected = bundle.fixture.data.expected;
const ac01 = bundle.oracle.data.assertions.filter((a) => a.requirement === 'AC-01');

function obsFor(unitA: number, unitB: number): Observations {
  const lines = [
    { sku: 'SKU-A', qty: 2, unit_minor: unitA, line_minor: 2 * unitA },
    { sku: 'SKU-B', qty: 3, unit_minor: unitB, line_minor: 3 * unitB },
  ];
  const total = lines.reduce((s, l) => s + l.line_minor, 0);
  return {
    'order.code': 'ORD-TEST-01',
    'order.total_minor_units': total,
    'order.line_totals_minor_units': lines.map((l) => l.line_minor),
    'order.lines_by_sku': lines,
    'after_reload.order.total_minor_units': total,
  };
}

const run = (o: Observations) => ac01.map((a) => evaluateAssertion(a, { observations: o, fixtureExpected }));

test('đơn đúng 2x100k + 3x50k = 350k => PASS', () => {
  const r = run(obsFor(100000, 50000));
  assert.equal(aggregate(r), 'PASS');
});

test('mutation: đơn giá A = 125k, tổng 400k vẫn nhất quán nội bộ => FAIL', () => {
  const r = run(obsFor(125000, 50000));
  const byId = Object.fromEntries(r.map((x) => [x.assertionId, x]));
  assert.equal(byId['AC-01.total_consistent'].verdict, 'PASS', 'nhất quán nội bộ vẫn PASS');
  assert.equal(byId['AC-01.total_matches_fixture'].verdict, 'FAIL');
  assert.equal(byId['AC-01.total_matches_fixture'].actual, 400000);
  assert.equal(byId['AC-01.total_matches_fixture'].expected, 350000);
  assert.equal(aggregate(r), 'FAIL');
});

test('thiếu binding => INCONCLUSIVE, không PASS', () => {
  const o = obsFor(100000, 50000);
  delete o['order.total_minor_units'];
  assert.equal(aggregate(run(o)), 'INCONCLUSIVE');
});

test('FAIL thắng INCONCLUSIVE khi gộp', () => {
  const o = obsFor(125000, 50000);
  delete o['order.code'];
  assert.equal(aggregate(run(o)), 'FAIL');
});

test('binding bị chặn => BLOCKED', () => {
  const o = obsFor(100000, 50000);
  delete o['order.total_minor_units'];
  const r = ac01.map((a) =>
    evaluateAssertion(a, { observations: o, fixtureExpected, issues: { 'order.total_minor_units': { kind: 'BLOCKED', reason: 'API đọc trả 403' } } }),
  );
  assert.equal(aggregate(r), 'BLOCKED');
});

test('sai kiểu (float) trong sum => INCONCLUSIVE', () => {
  const o = obsFor(100000, 50000);
  o['order.line_totals_minor_units'] = [200000.5, 150000];
  const r = run(o).find((x) => x.assertionId === 'AC-01.total_consistent')!;
  assert.equal(r.verdict, 'INCONCLUSIVE');
});

test('fixture thiếu expected => INCONCLUSIVE', () => {
  const r = ac01.map((a) => evaluateAssertion(a, { observations: obsFor(100000, 50000), fixtureExpected: {} }));
  assert.equal(aggregate(r), 'INCONCLUSIVE');
});

test('không có assertion bắt buộc (thiếu oracle) => INCONCLUSIVE', () => {
  assert.equal(aggregate([]), 'INCONCLUSIVE');
  assert.equal(aggregate([{ verdict: 'PASS', required: false }]), 'INCONCLUSIVE');
});

test('SKIPPED bắt buộc không thành PASS', () => {
  assert.equal(aggregate([{ verdict: 'PASS', required: true }, { verdict: 'SKIPPED', required: true }]), 'INCONCLUSIVE');
});
