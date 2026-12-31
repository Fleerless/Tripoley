import type { PassivePlacement } from "./types";

export interface AdConfig {
  client: string;
  slots: Partial<Record<PassivePlacement, string>>;
  testMode: boolean;
}

export interface AdEnv {
  VITE_ADSENSE_CLIENT?: string;
  VITE_ADSENSE_SLOT_LANDING?: string;
  VITE_ADSENSE_SLOT_LOBBY?: string;
  VITE_ADSENSE_TEST_MODE?: string;
}

const CLIENT_PATTERN = /^ca-pub-\d+$/;
const SLOT_PATTERN = /^\d+$/;

function validSlot(value: string | undefined): string | undefined {
  return value !== undefined && SLOT_PATTERN.test(value) ? value : undefined;
}

export function readAdConfig(env: AdEnv): AdConfig | null {
  const client = env.VITE_ADSENSE_CLIENT;
  if (client === undefined || !CLIENT_PATTERN.test(client)) return null;

  return {
    client,
    slots: {
      landing: validSlot(env.VITE_ADSENSE_SLOT_LANDING),
      lobby: validSlot(env.VITE_ADSENSE_SLOT_LOBBY),
    },
    testMode: env.VITE_ADSENSE_TEST_MODE === "true",
  };
}
