import { describe, expect, it } from "vitest";
import { readAdConfig } from "./adConfig";

describe("readAdConfig", () => {
  it("returns null when no client is configured so ads stay off", () => {
    expect(readAdConfig({})).toBeNull();
  });

  it("returns null for the empty string an unset CI variable produces", () => {
    expect(readAdConfig({ VITE_ADSENSE_CLIENT: "" })).toBeNull();
  });

  it("rejects a client id that is not a ca-pub id", () => {
    expect(readAdConfig({ VITE_ADSENSE_CLIENT: 'x" onerror="alert(1)' })).toBeNull();
  });

  it("reads the client, slots and test flag", () => {
    const config = readAdConfig({
      VITE_ADSENSE_CLIENT: "ca-pub-1234567890",
      VITE_ADSENSE_SLOT_LANDING: "111",
      VITE_ADSENSE_SLOT_LOBBY: "222",
      VITE_ADSENSE_TEST_MODE: "true",
    });

    expect(config).toEqual({
      client: "ca-pub-1234567890",
      slots: { landing: "111", lobby: "222" },
      testMode: true,
    });
  });

  it("leaves a slot undefined when its id is missing or malformed and defaults test mode off", () => {
    const config = readAdConfig({
      VITE_ADSENSE_CLIENT: "ca-pub-1234567890",
      VITE_ADSENSE_SLOT_LANDING: "abc",
      VITE_ADSENSE_TEST_MODE: "yes",
    });

    expect(config?.slots.landing).toBeUndefined();
    expect(config?.slots.lobby).toBeUndefined();
    expect(config?.testMode).toBe(false);
  });
});
