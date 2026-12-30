import { describe, expect, it } from "vitest";
import { nativeAppleConfigured, nativeGoogleConfigured, readNativeAuthConfig } from "./nativeAuthConfig";

describe("readNativeAuthConfig", () => {
  it("reads and trims the native client ids", () => {
    expect(
      readNativeAuthConfig({
        VITE_GOOGLE_WEB_CLIENT_ID: " web-id ",
        VITE_GOOGLE_IOS_CLIENT_ID: "ios-id",
        VITE_APPLE_NATIVE_CLIENT_ID: "com.app",
      }),
    ).toEqual({ googleWebClientId: "web-id", googleIosClientId: "ios-id", appleNativeClientId: "com.app" });
  });

  it("treats missing or blank values as undefined", () => {
    expect(
      readNativeAuthConfig({ VITE_GOOGLE_WEB_CLIENT_ID: "   ", VITE_APPLE_NATIVE_CLIENT_ID: "" }),
    ).toEqual({ googleWebClientId: undefined, googleIosClientId: undefined, appleNativeClientId: undefined });
  });
});

describe("nativeGoogleConfigured", () => {
  it("is true when either the web or ios client id is present", () => {
    expect(nativeGoogleConfigured({ VITE_GOOGLE_WEB_CLIENT_ID: "web" })).toBe(true);
    expect(nativeGoogleConfigured({ VITE_GOOGLE_IOS_CLIENT_ID: "ios" })).toBe(true);
  });

  it("is false when neither is present", () => {
    expect(nativeGoogleConfigured({})).toBe(false);
    expect(nativeGoogleConfigured({ VITE_GOOGLE_WEB_CLIENT_ID: "  " })).toBe(false);
  });
});

describe("nativeAppleConfigured", () => {
  it("is true only when the apple native client id is present", () => {
    expect(nativeAppleConfigured({ VITE_APPLE_NATIVE_CLIENT_ID: "com.app" })).toBe(true);
    expect(nativeAppleConfigured({})).toBe(false);
  });
});
