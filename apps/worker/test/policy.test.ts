import assert from 'node:assert/strict';
import { test } from 'node:test';
import path from 'node:path';
import { fileURLToPath } from 'node:url';
import { PolicyDenied, PolicyExecutor } from '../src/policy.js';

const schema = path.resolve(path.dirname(fileURLToPath(import.meta.url)), '../../../schemas/action.schema.json');
const mk = (allowWrite = true, stepBudget = 10) =>
  new PolicyExecutor(schema, { baseUrl: 'http://mock-shop:3000', allowedHosts: ['mock-shop:3000'], allowWrite, stepBudget });

test('action hợp lệ được chấp nhận', () => {
  assert.equal(mk().check({ action: 'click', target: { testid: 'submit-order' }, risk: 'write' }).action, 'click');
});

test('action lạ / field ngoài schema bị chặn', () => {
  assert.throws(() => mk().check({ action: 'eval', code: 'alert(1)' }), PolicyDenied);
  assert.throws(() => mk().check({ action: 'click', target: { testid: 'x' }, js: '1' }), PolicyDenied);
  assert.throws(() => mk().check({ action: 'click', target: { css: '#x' } }), PolicyDenied);
});

test('navigate ra host ngoài allowlist bị chặn', () => {
  assert.throws(() => mk().check({ action: 'navigate', path: '//evil.example/x' }), PolicyDenied);
  assert.throws(() => mk().check({ action: 'navigate', path: 'http://169.254.169.254/' }), PolicyDenied);
  assert.equal(mk().check({ action: 'navigate', path: '/orders/new' }).action, 'navigate');
});

test('ghi bị chặn khi môi trường read-only', () => {
  assert.throws(() => mk(false).check({ action: 'click', target: { testid: 'submit-order' }, risk: 'write' }), PolicyDenied);
});

test('vượt ngân sách bước bị chặn', () => {
  const p = mk(true, 1);
  p.check({ action: 'reload' });
  assert.throws(() => p.check({ action: 'reload' }), PolicyDenied);
});
