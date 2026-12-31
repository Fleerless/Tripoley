import { createContext, useContext } from "react";
import type { AdService } from "./adService";
import type { FrequencyPolicy } from "./adPolicy";
import { unavailableAdService } from "./unavailableAdService";

export interface Ads {
  service: AdService;
  policy: FrequencyPolicy;
}

const defaultAds: Ads = {
  service: unavailableAdService,
  policy: { tryAcquire: () => true },
};

export const AdContext = createContext<Ads>(defaultAds);

export function useAds(): Ads {
  return useContext(AdContext);
}
