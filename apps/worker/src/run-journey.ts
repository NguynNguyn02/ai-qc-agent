// Chạy một JourneyVersion đã duyệt bằng Playwright, qua Policy Executor,
// rồi chấm bằng Oracle Engine. Không có model trong vòng lặp ở v0.1 (deterministic replay).
import { createHash } from 'node:crypto';
import { chromium, type Locator, type Page } from 'playwright';
import type { BindingSpec, Bundle } from './assets.js';
import { aggregate, evaluateAssertion, type AssertionResult, type ObservationIssue, type Observations, type Verdict } from './oracle-engine.js';
import { PolicyDenied, PolicyExecutor, type Action } from './policy.js';

export interface EvidenceItem {
  name: string;
  caseId: string;
  contentType: string;
  sha256: string;
  bytes: number;
  body: Buffer;
}

export interface StepLog {
  caseId: string;
  index: number;
  action: string;
  status: 'ok' | 'denied' | 'error';
  ms: number;
  error?: string;
}

export interface JourneyResult {
  verdict: Verdict;
  cases: { caseId: string; verdict: Verdict; error?: string }[];
  assertions: AssertionResult[];
  steps: StepLog[];
  evidence: EvidenceItem[];
  blockedRequests: string[];
}

function locate(page: Page, target: any): Locator {
  if (target.testid) return page.getByTestId(target.testid);
  return page.getByRole(target.role, { name: target.name, exact: true });
}

function convert(raw: string | null, type: string | undefined): unknown {
  if (raw === null) return null;
  const s = raw.trim();
  if (type === 'int' || type === 'money_minor') {
    // Không dùng float: chỉ nhận chuỗi số nguyên (đơn vị tiền nhỏ nhất).
    if (!/^-?\d{1,15}$/.test(s)) throw new Error(`Giá trị '${s}' không phải số nguyên`);
    return Number(s);
  }
  return s;
}

async function readOne(loc: Locator, read: 'text' | 'attr' | undefined, attr?: string): Promise<string | null> {
  return read === 'attr' ? loc.getAttribute(attr!, { timeout: 2000 }) : loc.innerText({ timeout: 2000 });
}

async function captureBinding(page: Page, spec: BindingSpec): Promise<unknown> {
  const loc = page.getByTestId(spec.testid);
  const count = await loc.count();
  if (!spec.list) {
    if (count === 0) return null; // đã quan sát, không có phần tử
    if (count > 1) throw new Error(`testid '${spec.testid}' khớp ${count} phần tử, không đoán`);
    return convert(await readOne(loc, spec.read, spec.attr), spec.type);
  }
  const items: unknown[] = [];
  for (let i = 0; i < count; i++) {
    const el = loc.nth(i);
    if (spec.fields) {
      const obj: Record<string, unknown> = {};
      for (const [k, f] of Object.entries(spec.fields)) obj[k] = convert(await readOne(el, f.read, f.attr), f.type);
      items.push(obj);
    } else {
      items.push(convert(await readOne(el, spec.read, spec.attr), spec.type));
    }
  }
  if (spec.sort_by) items.sort((a: any, b: any) => String(a[spec.sort_by!]).localeCompare(String(b[spec.sort_by!])));
  return items;
}

export async function runJourney(bundle: Bundle, policy: PolicyExecutor, headless = true): Promise<JourneyResult> {
  const { journey, oracle, fixture } = bundle;
  const steps: StepLog[] = [];
  const evidence: EvidenceItem[] = [];
  const blockedRequests: string[] = [];
  const allAssertions: AssertionResult[] = [];
  const cases: JourneyResult['cases'] = [];

  const browser = await chromium.launch({ headless });
  try {
    for (const c of journey.data.cases) {
      // Mỗi case một browser context riêng (Mục 5.2).
      const context = await browser.newContext({ locale: 'vi-VN' });
      // Egress control tối giản: chặn mọi request ra ngoài allowlist.
      await context.route('**/*', (route) => {
        const url = route.request().url();
        if (policy.isHostAllowed(url)) return route.continue();
        blockedRequests.push(url);
        return route.abort('blockedbyclient');
      });
      const page = await context.newPage();
      const observations: Observations = {};
      const issues: Record<string, ObservationIssue> = {};
      let caseError: string | undefined;

      for (let i = 0; i < c.steps.length; i++) {
        const started = Date.now();
        const raw = c.steps[i];
        let a: Action;
        try {
          a = policy.check(raw);
        } catch (err) {
          caseError = `Bước ${i + 1} bị policy chặn: ${(err as Error).message}`;
          steps.push({ caseId: c.case_id, index: i, action: String((raw as any).action), status: 'denied', ms: 0, error: caseError });
          break;
        }
        try {
          switch (a.action) {
            case 'navigate':
              await page.goto(new URL(String(a.path), policy.policy.baseUrl).toString(), { waitUntil: 'domcontentloaded' });
              break;
            case 'click':
              await locate(page, a.target).click({ timeout: 5000 });
              break;
            case 'fill':
              await locate(page, a.target).fill(String(a.value), { timeout: 5000 });
              break;
            case 'select':
              await locate(page, a.target).selectOption(String(a.value), { timeout: 5000 });
              break;
            case 'press':
              await locate(page, a.target).press(String(a.key), { timeout: 5000 });
              break;
            case 'wait_for':
              await locate(page, a.target).waitFor({ state: a.state as 'visible' | 'hidden', timeout: Number(a.timeout_ms ?? 10000) });
              break;
            case 'reload':
              await page.reload({ waitUntil: 'domcontentloaded' });
              break;
            case 'screenshot': {
              const body = await page.screenshot({ fullPage: true });
              evidence.push({
                name: `${c.case_id}-${a.name}.png`,
                caseId: c.case_id,
                contentType: 'image/png',
                sha256: createHash('sha256').update(body).digest('hex'),
                bytes: body.length,
                body,
              });
              break;
            }
            case 'observe': {
              const prefix = a.as_prefix ? `${a.as_prefix}.` : '';
              for (const name of a.capture as string[]) {
                const spec = oracle.data.bindings[name];
                if (!spec) {
                  issues[prefix + name] = { kind: 'INCONCLUSIVE', reason: 'Oracle không khai báo binding này' };
                  continue;
                }
                try {
                  observations[prefix + name] = await captureBinding(page, spec);
                } catch (err) {
                  issues[prefix + name] = { kind: 'INCONCLUSIVE', reason: `Lỗi quan sát: ${(err as Error).message}` };
                }
              }
              break;
            }
          }
          steps.push({ caseId: c.case_id, index: i, action: a.action, status: 'ok', ms: Date.now() - started });
        } catch (err) {
          caseError = `Bước ${i + 1} (${a.action}) lỗi: ${(err as Error).message.split('\n')[0]}`;
          steps.push({ caseId: c.case_id, index: i, action: a.action, status: 'error', ms: Date.now() - started, error: caseError });
          break;
        }
      }
      await context.close();

      // Chấm các assertion thuộc requirement của case này.
      const own = oracle.data.assertions.filter((x) => x.requirement === c.case_id);
      const results = own.map((x) => {
        const r = evaluateAssertion(x, { observations, issues, fixtureExpected: fixture.data.expected });
        if (caseError && r.verdict === 'INCONCLUSIVE') r.reason = `${r.reason}. ${caseError}`;
        if (caseError && caseError.includes('policy') && r.verdict === 'INCONCLUSIVE') r.verdict = 'BLOCKED';
        return r;
      });
      allAssertions.push(...results);
      cases.push({ caseId: c.case_id, verdict: own.length === 0 ? 'INCONCLUSIVE' : aggregate(results), error: caseError ?? (own.length === 0 ? 'Thiếu oracle cho requirement' : undefined) });
    }
  } finally {
    await browser.close();
  }

  const verdict = aggregate(cases.map((c) => ({ verdict: c.verdict, required: true })));
  return { verdict, cases, assertions: allAssertions, steps, evidence, blockedRequests };
}
