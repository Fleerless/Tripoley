import type { PassivePlacement } from "./types";

export interface FrequencyLimits {
  minIntervalMs: number;
  maxPerPageLoad: number;
}

export interface FrequencyPolicy {
  tryAcquire(placement: PassivePlacement): boolean;
}

export const DEFAULT_FREQUENCY_LIMITS: FrequencyLimits = {
  minIntervalMs: 60_000,
  maxPerPageLoad: 10,
};

export function createFrequencyPolicy(limits: FrequencyLimits, now: () => number): FrequencyPolicy {
  const lastShownAt = new Map<PassivePlacement, number>();
  let shownCount = 0;

  return {
    tryAcquire(placement) {
      if (shownCount >= limits.maxPerPageLoad) return false;

      const currentTime = now();
      const lastTime = lastShownAt.get(placement);
      if (lastTime !== undefined && currentTime - lastTime < limits.minIntervalMs) return false;

      lastShownAt.set(placement, currentTime);
      shownCount += 1;
      return true;
    },
  };
}
