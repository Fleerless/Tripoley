import { describe, expect, it } from "vitest";
import { createFrequencyPolicy } from "./adPolicy";

const limits = { minIntervalMs: 1000, maxPerPageLoad: 3 };

describe("createFrequencyPolicy", () => {
  it("allows the first showing of a placement", () => {
    const policy = createFrequencyPolicy(limits, () => 0);

    expect(policy.tryAcquire("landing")).toBe(true);
  });

  it("denies the same placement inside the minimum interval and allows it at the boundary", () => {
    let time = 0;
    const policy = createFrequencyPolicy(limits, () => time);
    policy.tryAcquire("landing");

    time = 999;
    expect(policy.tryAcquire("landing")).toBe(false);

    time = 1000;
    expect(policy.tryAcquire("landing")).toBe(true);
  });

  it("tracks each placement's interval independently", () => {
    const policy = createFrequencyPolicy(limits, () => 0);
    policy.tryAcquire("landing");

    expect(policy.tryAcquire("lobby")).toBe(true);
  });

  it("stops allowing ads once the page-load maximum is reached", () => {
    let time = 0;
    const policy = createFrequencyPolicy(limits, () => time);
    for (let i = 0; i < 3; i++) {
      expect(policy.tryAcquire("landing")).toBe(true);
      time += 1000;
    }

    expect(policy.tryAcquire("lobby")).toBe(false);
  });

  it("does not count denied attempts toward the maximum", () => {
    let time = 0;
    const policy = createFrequencyPolicy(limits, () => time);
    policy.tryAcquire("landing");
    policy.tryAcquire("landing");
    policy.tryAcquire("landing");

    time = 1000;
    expect(policy.tryAcquire("landing")).toBe(true);
  });
});
