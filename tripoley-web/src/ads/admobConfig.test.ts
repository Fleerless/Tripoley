import { describe, expect, it } from "vitest";
import { readAdMobConfig } from "./admobConfig";

describe("readAdMobConfig", () => {
  it("returns null when the platform has no unit id so ads stay off", () => {
    expect(readAdMobConfig({}, "android")).toBeNull();
  });

  it("returns null for the empty string an unset CI variable produces", () => {
    expect(readAdMobConfig({ VITE_ADMOB_BANNER_ANDROID: "" }, "android")).toBeNull();
  });

  it("rejects a unit id that is not an AdMob ad unit", () => {
    expect(readAdMobConfig({ VITE_ADMOB_BANNER_ANDROID: "ca-pub-123" }, "android")).toBeNull();
  });

  it("reads the Android banner unit and test flag", () => {
    const config = readAdMobConfig(
      {
        VITE_ADMOB_BANNER_IOS: "ca-app-pub-111/222",
        VITE_ADMOB_BANNER_ANDROID: "ca-app-pub-333/444",
        VITE_ADMOB_TEST_MODE: "true",
      },
      "android",
    );

    expect(config).toEqual({ banner: "ca-app-pub-333/444", testMode: true });
  });

  it("reads the iOS banner unit and defaults test mode off", () => {
    const config = readAdMobConfig(
      {
        VITE_ADMOB_BANNER_IOS: "ca-app-pub-111/222",
        VITE_ADMOB_BANNER_ANDROID: "ca-app-pub-333/444",
      },
      "ios",
    );

    expect(config).toEqual({ banner: "ca-app-pub-111/222", testMode: false });
  });

  it("falls back to the Android unit for a web dev-override build", () => {
    const config = readAdMobConfig({ VITE_ADMOB_BANNER_ANDROID: "ca-app-pub-333/444" }, "web");

    expect(config?.banner).toBe("ca-app-pub-333/444");
  });
});
