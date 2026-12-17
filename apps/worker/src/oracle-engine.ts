// Oracle Engine xác định (Mục 6.3, 7.1 của đề xuất v6.5).
// - Expected lấy từ nguồn đã duyệt (fixture), actual từ binding quan sát trên UI.
// - Không eval code, không truy cập mạng, giới hạn độ sâu/số phần tử/regex.
// - Thiếu binding hoặc thiếu oracle => INCONCLUSIVE, không bao giờ tự PASS.
// - Gộp verdict: FAIL > BLOCKED > INCONCLUSIVE > PASS; SKIPPED bắt buộc -> INCONCLUSIVE.

export type Verdict = 'PASS' | 'FAIL' | 'BLOCKED' | 'INCONCLUSIVE' | 'SKIPPED';

export type Expr = { ref: string } | { op: string; args: Expr[] } | { value: unknown };

export interface Assertion {
  id: string;
  requirement: string;
  required?: boolean;
  critical?: boolean;
  note?: string;
  expression: Expr;
}

/** Giá trị quan sát được. `undefined` = chưa quan sát; `null` = đã quan sát nhưng không có. */
export type Observations = Record<string, unknown>;

/** Lý do một binding không có giá trị (lỗi nguồn quan sát, bị policy chặn...). */
export interface ObservationIssue {
  kind: 'BLOCKED' | 'INCONCLUSIVE';
  reason: string;
}

export interface AssertionResult {
  assertionId: string;
  requirement: string;
  required: boolean;
  critical: boolean;
  verdict: Verdict;
  expected?: unknown;
  actual?: unknown;
  reason?: string;
}

const MAX_DEPTH = 8;
const MAX_ITEMS = 1000;
const MAX_REGEX_LEN = 200;
const COMPARATORS = new Set(['equals', 'not_equals', 'greater_than', 'exists', 'contains', 'matches']);

class Unresolved extends Error {
  constructor(public verdict: 'INCONCLUSIVE' | 'BLOCKED', message: string) {
    super(message);
  }
}

export interface EvalContext {
  observations: Observations;
  fixtureExpected: Record<string, unknown>;
  issues?: Record<string, ObservationIssue>;
}

function resolveRef(ref: string, ctx: EvalContext): unknown {
  if (ref.startsWith('fixture.')) {
    const key = ref.slice('fixture.'.length);
    if (!(key in ctx.fixtureExpected)) throw new Unresolved('INCONCLUSIVE', `Fixture không khai báo expected '${key}'`);
    return ctx.fixtureExpected[key];
  }
  const issue = ctx.issues?.[ref];
  if (issue) throw new Unresolved(issue.kind, `Binding '${ref}': ${issue.reason}`);
  const v = ctx.observations[ref];
  if (v === undefined) throw new Unresolved('INCONCLUSIVE', `Chưa quan sát được binding '${ref}'`);
  return v;
}

function evalExpr(e: Expr, ctx: EvalContext, depth = 0): unknown {
  if (depth > MAX_DEPTH) throw new Unresolved('INCONCLUSIVE', 'Biểu thức vượt độ sâu cho phép');
  if ('ref' in e) return resolveRef(e.ref, ctx);
  if ('value' in e) return e.value;
  const args = e.args ?? [];
  switch (e.op) {
    case 'sum': {
      const list = evalExpr(args[0], ctx, depth + 1);
      if (!Array.isArray(list)) throw new Unresolved('INCONCLUSIVE', 'sum cần danh sách');
      if (list.length > MAX_ITEMS) throw new Unresolved('INCONCLUSIVE', 'Danh sách quá lớn');
      let total = 0;
      for (const x of list) {
        if (!Number.isSafeInteger(x)) throw new Unresolved('INCONCLUSIVE', 'sum chỉ nhận số nguyên (đơn vị tiền nhỏ nhất)');
        total += x as number;
      }
      return total;
    }
    case 'count': {
      const list = evalExpr(args[0], ctx, depth + 1);
      if (!Array.isArray(list)) throw new Unresolved('INCONCLUSIVE', 'count cần danh sách');
      return list.length;
    }
    default:
      throw new Unresolved('INCONCLUSIVE', `Toán tử '${e.op}' không được hỗ trợ ở vị trí này`);
  }
}

export function deepEqual(a: unknown, b: unknown): boolean {
  if (a === b) return true;
  if (typeof a !== typeof b || a === null || b === null) return false;
  if (Array.isArray(a)) {
    if (!Array.isArray(b) || a.length !== b.length) return false;
    return a.every((x, i) => deepEqual(x, b[i]));
  }
  if (typeof a === 'object') {
    const ka = Object.keys(a as object).sort();
    const kb = Object.keys(b as object).sort();
    if (!deepEqual(ka, kb)) return false;
    return ka.every((k) => deepEqual((a as any)[k], (b as any)[k]));
  }
  return false;
}

export function evaluateAssertion(a: Assertion, ctx: EvalContext): AssertionResult {
  const base = {
    assertionId: a.id,
    requirement: a.requirement,
    required: a.required !== false,
    critical: a.critical === true,
  };
  const e = a.expression;
  if (!('op' in e) || !COMPARATORS.has(e.op)) {
    return { ...base, verdict: 'INCONCLUSIVE', reason: 'Assertion phải bắt đầu bằng toán tử so sánh' };
  }
  try {
    switch (e.op) {
      case 'exists': {
        // exists: chưa quan sát -> INCONCLUSIVE; đã quan sát mà không có (null/rỗng) -> FAIL.
        const v = evalExpr(e.args[0], ctx);
        const ok = v !== null && v !== '' && !(Array.isArray(v) && v.length === 0);
        return { ...base, verdict: ok ? 'PASS' : 'FAIL', expected: 'tồn tại', actual: v };
      }
      case 'matches': {
        const v = evalExpr(e.args[0], ctx);
        const pattern = evalExpr(e.args[1], ctx);
        if (typeof v !== 'string' || typeof pattern !== 'string' || pattern.length > MAX_REGEX_LEN) {
          throw new Unresolved('INCONCLUSIVE', 'matches cần chuỗi và pattern ngắn');
        }
        const ok = new RegExp(pattern).test(v.slice(0, 10_000));
        return { ...base, verdict: ok ? 'PASS' : 'FAIL', expected: `/${pattern}/`, actual: v };
      }
      default: {
        const actual = evalExpr(e.args[0], ctx);
        const expected = evalExpr(e.args[1], ctx);
        let ok: boolean;
        if (e.op === 'equals') ok = deepEqual(actual, expected);
        else if (e.op === 'not_equals') ok = !deepEqual(actual, expected);
        else if (e.op === 'greater_than') {
          if (typeof actual !== 'number' || typeof expected !== 'number') throw new Unresolved('INCONCLUSIVE', 'greater_than cần số');
          ok = actual > expected;
        } else {
          // contains
          ok = Array.isArray(actual) ? actual.some((x) => deepEqual(x, expected)) : typeof actual === 'string' && typeof expected === 'string' && actual.includes(expected);
        }
        return { ...base, verdict: ok ? 'PASS' : 'FAIL', expected, actual };
      }
    }
  } catch (err) {
    if (err instanceof Unresolved) return { ...base, verdict: err.verdict, reason: err.message };
    return { ...base, verdict: 'INCONCLUSIVE', reason: `Lỗi engine: ${(err as Error).message}` };
  }
}

const RANK: Record<Verdict, number> = { FAIL: 4, BLOCKED: 3, INCONCLUSIVE: 2, SKIPPED: 2, PASS: 1 };

/** Gộp verdict các assertion bắt buộc. Không có assertion bắt buộc nào => INCONCLUSIVE (thiếu oracle). */
export function aggregate(results: Pick<AssertionResult, 'verdict' | 'required'>[]): Verdict {
  const required = results.filter((r) => r.required);
  if (required.length === 0) return 'INCONCLUSIVE';
  let worst: Verdict = 'PASS';
  for (const r of required) {
    const v: Verdict = r.verdict === 'SKIPPED' ? 'INCONCLUSIVE' : r.verdict;
    if (RANK[v] > RANK[worst]) worst = v;
  }
  return worst;
}
