import type { AdConfig } from "./adConfig";
import type { AdService } from "./adService";
import { injectAdSenseScript } from "./googleScript";
import { unavailableAdService } from "./unavailableAdService";
import { createWebAdService } from "./webAdService";

const DISPLAY_TIMEOUT_MS = 8_000;
const OFFER_TIMEOUT_MS = 5_000;

export function createAdService(config: AdConfig | null): AdService {
  if (config === null) return unavailableAdService;

  return createWebAdService(config, {
    loadScript: injectAdSenseScript,
    displayTimeoutMs: DISPLAY_TIMEOUT_MS,
    offerTimeoutMs: OFFER_TIMEOUT_MS,
  });
}
