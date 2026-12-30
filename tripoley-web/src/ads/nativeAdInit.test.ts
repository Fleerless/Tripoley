import { describe, expect, it, vi } from "vitest";
import type { AdMobGateway, ConsentState, TrackingState } from "./admobGateway";
import { initNativeAds } from "./nativeAdInit";

function fakeGateway(
  overrides: Partial<{ consent: ConsentState; tracking: TrackingState }> = {},
): { gateway: AdMobGateway; calls: string[] } {
  const calls: string[] = [];
  const record =
    (name: string, result?: unknown) =>
    (): Promise<unknown> => {
      calls.push(name);
      return Promise.resolve(result);
    };

  const gateway: AdMobGateway = {
    requestConsentInfo: record(
      "requestConsentInfo",
      overrides.consent ?? { status: "NOT_REQUIRED", isConsentFormAvailable: false },
    ) as () => Promise<ConsentState>,
    showConsentForm: record("showConsentForm") as () => Promise<void>,
    trackingStatus: record("trackingStatus", overrides.tracking ?? { status: "authorized" }) as () => Promise<TrackingState>,
    requestTracking: record("requestTracking") as () => Promise<void>,
    initialize: record("initialize") as () => Promise<void>,
    showBanner: vi.fn(),
    removeBanner: vi.fn(),
    onBannerLoaded: vi.fn(() => () => {}),
    onBannerFailed: vi.fn(() => () => {}),
  };

  return { gateway, calls };
}

describe("initNativeAds", () => {
  it("shows the consent form, then the tracking prompt, then initializes in that order", async () => {
    const { gateway, calls } = fakeGateway({
      consent: { status: "REQUIRED", isConsentFormAvailable: true },
      tracking: { status: "notDetermined" },
    });

    await initNativeAds(gateway);

    expect(calls).toEqual([
      "requestConsentInfo",
      "showConsentForm",
      "trackingStatus",
      "requestTracking",
      "initialize",
    ]);
  });

  it("skips the consent form when consent is not required", async () => {
    const { gateway, calls } = fakeGateway({
      consent: { status: "NOT_REQUIRED", isConsentFormAvailable: true },
    });

    await initNativeAds(gateway);

    expect(calls).not.toContain("showConsentForm");
    expect(calls.at(-1)).toBe("initialize");
  });

  it("skips the tracking prompt when authorization is already decided", async () => {
    const { gateway, calls } = fakeGateway({ tracking: { status: "denied" } });

    await initNativeAds(gateway);

    expect(calls).not.toContain("requestTracking");
  });

  it("still initializes when consent gathering throws", async () => {
    const { gateway, calls } = fakeGateway();
    gateway.requestConsentInfo = vi.fn(() => Promise.reject(new Error("no network")));

    await initNativeAds(gateway);

    expect(calls).toContain("initialize");
  });
});
