// Đọc journey/oracle/fixture đã duyệt từ thư mục qc-assets (mount read-only).
// Control Plane pin hash lúc tạo run; worker tính lại và từ chối nếu lệch.
import { createHash } from 'node:crypto';
import { readFileSync } from 'node:fs';
import path from 'node:path';
import YAML from 'yaml';
import type { Assertion } from './oracle-engine.js';

export interface BindingSpec {
  source: 'ui';
  testid: string;
  read?: 'text' | 'attr';
  attr?: string;
  type?: 'string' | 'int' | 'money_minor';
  list?: boolean;
  sort_by?: string;
  fields?: Record<string, { read: 'text' | 'attr'; attr?: string; type?: 'string' | 'int' | 'money_minor' }>;
}

export interface Journey {
  journey_id: string;
  version: number;
  status: string;
  oracle_ref: string;
  fixture_ref: string;
  step_budget: number;
  cases: { case_id: string; steps: Record<string, unknown>[] }[];
}

export interface Oracle {
  oracle_id: string;
  version: number;
  status: string;
  bindings: Record<string, BindingSpec>;
  assertions: Assertion[];
}

export interface Fixture {
  fixture_id: string;
  version: number;
  status: string;
  expected: Record<string, unknown>;
}

export interface Loaded<T> { data: T; sha256: string; file: string }

function load<T>(file: string): Loaded<T> {
  const raw = readFileSync(file);
  return { data: YAML.parse(raw.toString('utf8')) as T, sha256: createHash('sha256').update(raw).digest('hex'), file };
}

export function loadBundle(assetsDir: string, journeyId: string) {
  const journey = load<Journey>(path.join(assetsDir, 'journeys', `${journeyId}.journey.yaml`));
  const oracleName = journey.data.oracle_ref.split('@')[0];
  const fixtureName = journey.data.fixture_ref.split('@')[0];
  const oracle = load<Oracle>(path.join(assetsDir, 'oracles', `${oracleName}.yaml`));
  const fixture = load<Fixture>(path.join(assetsDir, 'fixtures', `${fixtureName}.yaml`));
  return { journey, oracle, fixture };
}

export type Bundle = ReturnType<typeof loadBundle>;

/** Fail-closed theo purpose (Mục 11): DevPreview nhận Provisional; Shadow trở đi chỉ Approved. */
export function checkStatuses(bundle: Bundle, purpose: string): string | null {
  const allowed = purpose === 'DevPreview' ? ['Approved', 'Provisional'] : ['Approved'];
  for (const [kind, item] of [['journey', bundle.journey], ['oracle', bundle.oracle], ['fixture', bundle.fixture]] as const) {
    if (!allowed.includes(item.data.status)) return `${kind} có trạng thái ${item.data.status}, không được chạy với purpose ${purpose}`;
  }
  return null;
}
