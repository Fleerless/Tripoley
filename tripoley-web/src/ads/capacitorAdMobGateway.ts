import type { PluginListenerHandle } from "@capacitor/core";
import { AdMob, BannerAdPluginEvents, BannerAdPosition, BannerAdSize } from "@capacitor-community/admob";
import type { AdMobGateway, NativeBannerRequest } from "./admobGateway";

function unsubscribe(handle: Promise<PluginListenerHandle>): () => void {
  return () => void handle.then((h) => h.remove());
}

export function capacitorAdMobGateway(): AdMobGateway {
  return {
    requestConsentInfo: () => AdMob.requestConsentInfo(),
    showConsentForm: async () => void (await AdMob.showConsentForm()),
    trackingStatus: () => AdMob.trackingAuthorizationStatus(),
    requestTracking: () => AdMob.requestTrackingAuthorization(),
    initialize: () => AdMob.initialize(),
    showBanner: (request: NativeBannerRequest) =>
      AdMob.showBanner({
        adId: request.adId,
        isTesting: request.isTesting,
        adSize: BannerAdSize.ADAPTIVE_BANNER,
        position: BannerAdPosition.BOTTOM_CENTER,
        margin: 0,
      }),
    removeBanner: () => AdMob.removeBanner(),
    onBannerLoaded: (listener) => unsubscribe(AdMob.addListener(BannerAdPluginEvents.Loaded, listener)),
    onBannerFailed: (listener) => unsubscribe(AdMob.addListener(BannerAdPluginEvents.FailedToLoad, listener)),
  };
}
