import { afterEach, beforeEach, describe, expect, it, vi } from "vitest";
import type { AdConfig } from "./adConfig";
import type { AdBreakRequest } from "./googleAdApi";
import { createWebAdService } from "./webAdService";

const config: AdConfig = { client: "ca-pub-1", slots: { landing: "111" }, testMode: false };

function setup(loadScript: () => Promise<void> = () => Promise.resolve()) {
  const load = vi.fn(loadScript);
  const service = createWebAdService(config, { loadScript: load, displayTimeoutMs: 1000, offerTimeoutMs: 500 });
  return { service, load };
}

function fakeAdBreak() {
  const requests: AdBreakRequest[] = [];
  window.adBreak = (request) => {
    requests.push(request);
  };
  return requests;
}

describe("web ad service display", () => {
  beforeEach(() => {
    window.adsbygoogle = [];
  });

  afterEach(() => {
    vi.useRealTimers();
    delete window.adsbygoogle;
    delete window.adBreak;
  });

  it("reports unavailable without loading the script when the placement has no slot", () => {
    const { service, load } = setup();
    const onStatus = vi.fn();

    service.mountDisplay("lobby", document.createElement("div"), onStatus);

    expect(onStatus).toHaveBeenCalledWith("unavailable");
    expect(load).not.toHaveBeenCalled();
  });

  it("reports filled when the ad unit gets a filled status", async () => {
    const { service } = setup();
    const element = document.createElement("div");
    const onStatus = vi.fn();

    service.mountDisplay("landing", element, onStatus);
    await vi.waitFor(() => expect(element.querySelector("ins")).not.toBeNull());
    element.querySelector("ins")!.setAttribute("data-ad-status", "filled");

    await vi.waitFor(() => expect(onStatus).toHaveBeenCalledWith("filled"));
    expect(window.adsbygoogle).toHaveLength(1);
  });

  it("reports unavailable when the ad unit is unfilled", async () => {
    const { service } = setup();
    const element = document.createElement("div");
    const onStatus = vi.fn();

    service.mountDisplay("landing", element, onStatus);
    await vi.waitFor(() => expect(element.querySelector("ins")).not.toBeNull());
    element.querySelector("ins")!.setAttribute("data-ad-status", "unfilled");

    await vi.waitFor(() => expect(onStatus).toHaveBeenCalledWith("unavailable"));
  });

  it("reports unavailable when the script is blocked", async () => {
    const { service } = setup(() => Promise.reject(new Error("blocked")));
    const onStatus = vi.fn();

    service.mountDisplay("landing", document.createElement("div"), onStatus);

    await vi.waitFor(() => expect(onStatus).toHaveBeenCalledWith("unavailable"));
  });

  it("reports unavailable when no status arrives before the timeout", async () => {
    vi.useFakeTimers();
    const { service } = setup();
    const onStatus = vi.fn();

    service.mountDisplay("landing", document.createElement("div"), onStatus);
    await vi.advanceTimersByTimeAsync(1000);

    expect(onStatus).toHaveBeenCalledWith("unavailable");
  });

  it("removes the ad node and stays silent after cleanup", async () => {
    const { service } = setup();
    const element = document.createElement("div");
    const onStatus = vi.fn();

    const cleanup = service.mountDisplay("landing", element, onStatus);
    await vi.waitFor(() => expect(element.querySelector("ins")).not.toBeNull());
    cleanup();

    expect(element.querySelector("ins")).toBeNull();
    expect(onStatus).not.toHaveBeenCalled();
  });

  it("never mounts a node when cleaned up before the script loads", async () => {
    let finishLoading: () => void = () => {};
    const { service } = setup(() => new Promise((resolve) => (finishLoading = resolve)));
    const element = document.createElement("div");

    const cleanup = service.mountDisplay("landing", element, vi.fn());
    cleanup();
    finishLoading();
    await Promise.resolve();

    expect(element.querySelector("ins")).toBeNull();
    expect(window.adsbygoogle).toHaveLength(0);
  });

  it("marks the ad unit as a test ad in test mode", async () => {
    const service = createWebAdService(
      { ...config, testMode: true },
      { loadScript: () => Promise.resolve(), displayTimeoutMs: 1000, offerTimeoutMs: 500 },
    );
    const element = document.createElement("div");

    service.mountDisplay("landing", element, vi.fn());

    await vi.waitFor(() => expect(element.querySelector("ins")?.getAttribute("data-adtest")).toBe("on"));
  });
});

describe("web ad service rewarded", () => {
  afterEach(() => {
    vi.useRealTimers();
    delete window.adBreak;
  });

  it("retries loading the script after a failed load", async () => {
    const requests = fakeAdBreak();
    const load = vi.fn().mockRejectedValueOnce(new Error("blocked")).mockResolvedValue(undefined);
    const service = createWebAdService(config, { loadScript: load, displayTimeoutMs: 1000, offerTimeoutMs: 500 });

    await expect(service.prepareRewarded("refill")).resolves.toBeNull();
    const retry = service.prepareRewarded("refill");
    await vi.waitFor(() => expect(requests).toHaveLength(1));
    requests[0].adBreakDone({ breakStatus: "noAdPreloaded" });
    await retry;

    expect(load).toHaveBeenCalledTimes(2);
  });

  it("returns no offer when the script is blocked", async () => {
    const { service } = setup(() => Promise.reject(new Error("blocked")));

    await expect(service.prepareRewarded("refill")).resolves.toBeNull();
  });

  it("returns no offer when the ad break is done without an ad", async () => {
    const requests = fakeAdBreak();
    const { service } = setup();

    const offer = service.prepareRewarded("refill");
    await vi.waitFor(() => expect(requests).toHaveLength(1));
    requests[0].adBreakDone({ breakStatus: "noAdPreloaded" });

    await expect(offer).resolves.toBeNull();
  });

  it("returns no offer when Google never answers", async () => {
    vi.useFakeTimers();
    fakeAdBreak();
    const { service } = setup();

    const offer = service.prepareRewarded("refill");
    await vi.advanceTimersByTimeAsync(500);

    await expect(offer).resolves.toBeNull();
  });

  it("offers an ad that reports viewed after the reward", async () => {
    const requests = fakeAdBreak();
    const showAd = vi.fn();
    const { service } = setup();

    const offerPromise = service.prepareRewarded("refill");
    await vi.waitFor(() => expect(requests).toHaveLength(1));
    requests[0].beforeReward(showAd);
    const offer = await offerPromise;
    const outcome = offer!.show();
    requests[0].adViewed();
    requests[0].adBreakDone({ breakStatus: "viewed" });

    expect(showAd).toHaveBeenCalledTimes(1);
    await expect(outcome).resolves.toBe("viewed");
  });

  it("reports dismissed when the player closes the ad early", async () => {
    const requests = fakeAdBreak();
    const { service } = setup();

    const offerPromise = service.prepareRewarded("refill");
    await vi.waitFor(() => expect(requests).toHaveLength(1));
    requests[0].beforeReward(vi.fn());
    const outcome = (await offerPromise)!.show();
    requests[0].adDismissed();

    await expect(outcome).resolves.toBe("dismissed");
  });

  it("does not hang show when the break finishes without a verdict", async () => {
    const requests = fakeAdBreak();
    const { service } = setup();

    const offerPromise = service.prepareRewarded("refill");
    await vi.waitFor(() => expect(requests).toHaveLength(1));
    requests[0].beforeReward(vi.fn());
    const outcome = (await offerPromise)!.show();
    requests[0].adBreakDone({ breakStatus: "error" });

    await expect(outcome).resolves.toBe("dismissed");
  });

  it("refuses a second request while one is in flight and allows one afterwards", async () => {
    const requests = fakeAdBreak();
    const { service } = setup();

    const first = service.prepareRewarded("refill");
    await vi.waitFor(() => expect(requests).toHaveLength(1));
    await expect(service.prepareRewarded("refill")).resolves.toBeNull();

    requests[0].adBreakDone({ breakStatus: "noAdPreloaded" });
    await first;
    const third = service.prepareRewarded("refill");
    await vi.waitFor(() => expect(requests).toHaveLength(2));
    requests[1].adBreakDone({ breakStatus: "noAdPreloaded" });

    await expect(third).resolves.toBeNull();
  });
});
