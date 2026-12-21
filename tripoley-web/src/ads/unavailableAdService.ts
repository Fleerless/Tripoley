import type { AdService } from "./adService";

export const unavailableAdService: AdService = {
  mountDisplay(_placement, _element, onStatus) {
    onStatus("unavailable");
    return () => {};
  },
  prepareRewarded() {
    return Promise.resolve(null);
  },
};
