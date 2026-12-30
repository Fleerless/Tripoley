import { afterEach, describe, expect, it, vi } from "vitest";
import type { AdMobConfig } from "./admobConfig";
import type { AdMobGateway } from "./admobGateway";
import { createNativeAdService } from "./nativeAdService";

const config: AdMobConfig = { banner: "ca-app-pub-1/2", testMode: true };

function fakeGateway() {
  let loaded = (): void => {};
  let failed = (): void => {};
  const offLoaded = vi.fn();
  const offFailed = vi.fn();

  const gateway: AdMobGateway = {
    requestConsentInfo: vi.fn(() => Promise.resolve({ status: "NOT_REQUIRED" })),
    showConsentForm: vi.fn(),
    trackingStatus: vi.fn(() => Promise.resolve({ status: "authorized" })),
    requestTracking: vi.fn(),
    initialize: vi.fn(),
    showBanner: vi.fn(() => Promise.resolve()),
    removeBanner: vi.fn(() => Promise.resolve()),
    onBannerLoaded: vi.fn((listener: () => void) => {
      loaded = listener;
      return offLoaded;
    }),
    onBannerFailed: vi.fn((listener: () => void) => {
      failed = listener;
      return offFailed;
    }),
  };

  return {
    gateway,
    offLoaded,
    offFailed,
    fireLoaded: () => loaded(),
    fireFailed: () => failed(),
  };
}

const flush = () => new Promise((resolve) => setTimeout(resolve, 0));

afterEach(() => {
  vi.useRealTimers();
});

describe("createNativeAdService", () => {
  it("shows a banner once ready and reports filled when it loads", async () => {
    const { gateway, fireLoaded } = fakeGateway();
    const service = createNativeAdService(config, gateway, { ready: Promise.resolve(), displayTimeoutMs: 8000 });
    const onStatus = vi.fn();

    service.mountDisplay("lobby", document.createElement("div"), onStatus);
    await flush();

    expect(gateway.showBanner).toHaveBeenCalledWith({ adId: "ca-app-pub-1/2", isTesting: true });
    fireLoaded();
    expect(onStatus).toHaveBeenCalledWith("filled");
  });

  it("reports unavailable when the banner fails to load", async () => {
    const { gateway, fireFailed } = fakeGateway();
    const service = createNativeAdService(config, gateway, { ready: Promise.resolve(), displayTimeoutMs: 8000 });
    const onStatus = vi.fn();

    service.mountDisplay("lobby", document.createElement("div"), onStatus);
    await flush();
    fireFailed();

    expect(onStatus).toHaveBeenCalledWith("unavailable");
  });

  it("reports unavailable when showing the banner rejects", async () => {
    const { gateway } = fakeGateway();
    gateway.showBanner = vi.fn(() => Promise.reject(new Error("no fill")));
    const service = createNativeAdService(config, gateway, { ready: Promise.resolve(), displayTimeoutMs: 8000 });
    const onStatus = vi.fn();

    service.mountDisplay("lobby", document.createElement("div"), onStatus);
    await flush();

    expect(onStatus).toHaveBeenCalledWith("unavailable");
  });

  it("reports unavailable when the banner never settles before the timeout", async () => {
    vi.useFakeTimers();
    const { gateway } = fakeGateway();
    const service = createNativeAdService(config, gateway, { ready: Promise.resolve(), displayTimeoutMs: 8000 });
    const onStatus = vi.fn();

    service.mountDisplay("lobby", document.createElement("div"), onStatus);
    vi.advanceTimersByTime(8000);

    expect(onStatus).toHaveBeenCalledWith("unavailable");
  });

  it("cleans up by unsubscribing and removing the banner", async () => {
    const { gateway, offLoaded, offFailed } = fakeGateway();
    const service = createNativeAdService(config, gateway, { ready: Promise.resolve(), displayTimeoutMs: 8000 });

    const cleanup = service.mountDisplay("lobby", document.createElement("div"), vi.fn());
    await flush();
    cleanup();

    expect(offLoaded).toHaveBeenCalled();
    expect(offFailed).toHaveBeenCalled();
    expect(gateway.removeBanner).toHaveBeenCalled();
  });

  it("does not show the banner when unmounted before it is ready", async () => {
    let release = (): void => {};
    const ready = new Promise<void>((resolve) => {
      release = resolve;
    });
    const { gateway } = fakeGateway();
    const service = createNativeAdService(config, gateway, { ready, displayTimeoutMs: 8000 });

    const cleanup = service.mountDisplay("lobby", document.createElement("div"), vi.fn());
    cleanup();
    release();
    await flush();

    expect(gateway.showBanner).not.toHaveBeenCalled();
  });

  it("refuses a second banner while one is active, then allows one after cleanup", async () => {
    const { gateway } = fakeGateway();
    const service = createNativeAdService(config, gateway, { ready: Promise.resolve(), displayTimeoutMs: 8000 });

    const cleanup = service.mountDisplay("landing", document.createElement("div"), vi.fn());
    await flush();
    expect(gateway.showBanner).toHaveBeenCalledTimes(1);

    const second = vi.fn();
    service.mountDisplay("lobby", document.createElement("div"), second);
    expect(second).toHaveBeenCalledWith("unavailable");

    cleanup();
    service.mountDisplay("lobby", document.createElement("div"), vi.fn());
    await flush();
    expect(gateway.showBanner).toHaveBeenCalledTimes(2);
  });

  it("offers no rewarded ad until a native rewarded flow exists", async () => {
    const { gateway } = fakeGateway();
    const service = createNativeAdService(config, gateway, { ready: Promise.resolve(), displayTimeoutMs: 8000 });

    await expect(service.prepareRewarded("refill")).resolves.toBeNull();
  });
});
