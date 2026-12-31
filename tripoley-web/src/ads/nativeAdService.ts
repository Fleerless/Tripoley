import type { AdMobConfig } from "./admobConfig";
import type { AdMobGateway } from "./admobGateway";
import type { AdService } from "./adService";
import type { DisplayStatus, PassivePlacement } from "./types";

export interface NativeAdServiceDeps {
  ready: Promise<void>;
  displayTimeoutMs: number;
}

export function createNativeAdService(
  config: AdMobConfig,
  gateway: AdMobGateway,
  deps: NativeAdServiceDeps,
): AdService {
  let bannerActive = false;

  function mountDisplay(
    _placement: PassivePlacement,
    _element: HTMLElement,
    onStatus: (status: DisplayStatus) => void,
  ): () => void {
    if (bannerActive) {
      onStatus("unavailable");
      return () => {};
    }
    bannerActive = true;

    let cancelled = false;
    let settled = false;
    let offLoaded = (): void => {};
    let offFailed = (): void => {};

    const report = (status: DisplayStatus) => {
      if (cancelled || settled) return;
      settled = true;
      clearTimeout(timer);
      offLoaded();
      offFailed();
      onStatus(status);
    };

    offLoaded = gateway.onBannerLoaded(() => report("filled"));
    offFailed = gateway.onBannerFailed(() => report("unavailable"));
    const timer = setTimeout(() => report("unavailable"), deps.displayTimeoutMs);

    deps.ready
      .then(() => {
        if (cancelled) return;
        return gateway.showBanner({ adId: config.banner, isTesting: config.testMode });
      })
      .catch(() => report("unavailable"));

    return () => {
      cancelled = true;
      clearTimeout(timer);
      offLoaded();
      offFailed();
      bannerActive = false;
      void gateway.removeBanner().catch(() => {});
    };
  }

  function prepareRewarded(): Promise<null> {
    return Promise.resolve(null);
  }

  return { mountDisplay, prepareRewarded };
}
