// Chạy nhanh một journey không cần queue/DB, để DEV thử cục bộ (DEV Preview).
//   npm run local -- --journey ORDER-001 --base-url http://localhost:3000
import { mkdirSync, writeFileSync } from 'node:fs';
import path from 'node:path';
import { checkStatuses, loadBundle } from './assets.js';
import { config } from './config.js';
import { PolicyExecutor } from './policy.js';
import { runJourney } from './run-journey.js';

const args = Object.fromEntries(
  process.argv.slice(2).reduce<string[][]>((acc, cur, i, arr) => (cur.startsWith('--') ? [...acc, [cur.slice(2), arr[i + 1]]] : acc), []),
);
const journeyId = args.journey ?? 'ORDER-001';
const baseUrl = args['base-url'] ?? 'http://localhost:3000';
const purpose = args.purpose ?? 'DevPreview';
const outDir = path.resolve(args.out ?? 'out');

const bundle = loadBundle(config.assetsDir, journeyId);
const statusErr = checkStatuses(bundle, purpose);
if (statusErr) {
  console.error(`BLOCKED: ${statusErr}`);
  process.exit(2);
}
const policy = new PolicyExecutor(config.actionSchema, {
  baseUrl,
  allowedHosts: [new URL(baseUrl).host],
  allowWrite: true,
  stepBudget: bundle.journey.data.step_budget,
});

const result = await runJourney(bundle, policy);
mkdirSync(outDir, { recursive: true });
for (const e of result.evidence) writeFileSync(path.join(outDir, e.name), e.body);
const { evidence, ...rest } = result;
writeFileSync(path.join(outDir, 'result.json'), JSON.stringify({ ...rest, evidence: evidence.map(({ body, ...m }) => m) }, null, 2));

for (const a of result.assertions) {
  const detail = a.verdict === 'PASS' ? '' : ` expected=${JSON.stringify(a.expected)} actual=${JSON.stringify(a.actual)}${a.reason ? ' reason=' + a.reason : ''}`;
  console.log(`${a.verdict.padEnd(12)} ${a.assertionId}${detail}`);
}
console.log(`\nVERDICT: ${result.verdict}  (evidence: ${outDir})`);
process.exit(result.verdict === 'PASS' ? 0 : 1);
