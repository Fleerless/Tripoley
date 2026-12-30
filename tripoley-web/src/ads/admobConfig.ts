export type NativeOs = "ios" | "android" | "web";

export interface AdMobConfig {
  banner: string;
  testMode: boolean;
}

export interface AdMobEnv {
  VITE_ADMOB_BANNER_IOS?: string;
  VITE_ADMOB_BANNER_ANDROID?: string;
  VITE_ADMOB_TEST_MODE?: string;
}

const UNIT_PATTERN = /^ca-app-pub-\d+\/\d+$/;

export function readAdMobConfig(env: AdMobEnv, os: NativeOs): AdMobConfig | null {
  const banner = os === "ios" ? env.VITE_ADMOB_BANNER_IOS : env.VITE_ADMOB_BANNER_ANDROID;
  if (banner === undefined || !UNIT_PATTERN.test(banner)) return null;

  return {
    banner,
    testMode: env.VITE_ADMOB_TEST_MODE === "true",
  };
}
