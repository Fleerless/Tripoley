import { afterEach, describe, expect, it } from "vitest";
import { injectAdSenseScript } from "./googleScript";

describe("injectAdSenseScript", () => {
  afterEach(() => {
    document.head.querySelectorAll("script").forEach((script) => script.remove());
    delete window.adsbygoogle;
    delete window.adBreak;
    delete window.adConfig;
  });

  it("adds the script with the client id and test flag, and resolves when it loads", async () => {
    const loaded = injectAdSenseScript({ client: "ca-pub-1", slots: {}, testMode: true });
    const script = document.head.querySelector("script")!;

    expect(script.src).toContain("adsbygoogle.js?client=ca-pub-1");
    expect(script.dataset.adbreakTest).toBe("on");
    script.dispatchEvent(new Event("load"));

    await expect(loaded).resolves.toBeUndefined();
  });

  it("omits the test flag outside test mode and rejects when the script fails", async () => {
    const loaded = injectAdSenseScript({ client: "ca-pub-1", slots: {}, testMode: false });
    const script = document.head.querySelector("script")!;

    expect(script.dataset.adbreakTest).toBeUndefined();
    script.dispatchEvent(new Event("error"));

    await expect(loaded).rejects.toThrow("ad script failed to load");
  });

  it("queues ad breaks until the real script takes over", () => {
    void injectAdSenseScript({ client: "ca-pub-1", slots: {}, testMode: false }).catch(() => {});

    window.adBreak?.({ type: "reward", name: "refill" } as never);

    expect(window.adsbygoogle).toHaveLength(1);
  });
});
