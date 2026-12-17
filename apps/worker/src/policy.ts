// Policy Executor (Mục 5.1, 6.1, 12): mọi action, kể cả do AI đề xuất, phải qua đây.
// Prompt không phải ranh giới bảo mật; kiểm tra được thực hiện độc lập với model.
import { Ajv } from 'ajv';
import { readFileSync } from 'node:fs';

export interface EnvironmentPolicy {
  baseUrl: string;
  allowedHosts: string[];
  allowWrite: boolean;
  stepBudget: number;
}

export type Action = { action: string; [k: string]: unknown };

export class PolicyDenied extends Error {}

export class PolicyExecutor {
  private validate;
  private stepsUsed = 0;

  constructor(schemaPath: string, public readonly policy: EnvironmentPolicy) {
    const ajv = new Ajv({ allErrors: true, strict: false });
    this.validate = ajv.compile(JSON.parse(readFileSync(schemaPath, 'utf8')));
  }

  isHostAllowed(url: string): boolean {
    try {
      const u = new URL(url);
      if (!['http:', 'https:'].includes(u.protocol)) return u.protocol === 'data:' || u.protocol === 'about:';
      return this.policy.allowedHosts.includes(u.host);
    } catch {
      return false;
    }
  }

  /** Ném PolicyDenied nếu action sai schema, vượt ngân sách, ra ngoài allowlist hoặc ghi khi không được phép. */
  check(action: unknown): Action {
    if (!this.validate(action)) {
      throw new PolicyDenied(`Action sai schema: ${JSON.stringify(this.validate.errors?.slice(0, 3))}`);
    }
    const a = action as Action;
    if (++this.stepsUsed > this.policy.stepBudget) throw new PolicyDenied(`Vượt ngân sách ${this.policy.stepBudget} bước`);
    if (a.action === 'navigate') {
      const target = new URL(String(a.path), this.policy.baseUrl).toString();
      if (!this.isHostAllowed(target)) throw new PolicyDenied(`Host ngoài allowlist: ${target}`);
    }
    if (a.risk === 'write' && !this.policy.allowWrite) {
      throw new PolicyDenied('Môi trường không cho phép thao tác ghi');
    }
    return a;
  }
}
