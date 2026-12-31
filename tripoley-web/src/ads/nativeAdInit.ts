import type { AdMobGateway } from "./admobGateway";

const ignore = (): void => {};

export async function initNativeAds(gateway: AdMobGateway): Promise<void> {
  await gateway
    .requestConsentInfo()
    .then(async (consent) => {
      if (consent.isConsentFormAvailable === true && consent.status === "REQUIRED") {
        await gateway.showConsentForm();
      }
    })
    .catch(ignore);

  await gateway
    .trackingStatus()
    .then(async (tracking) => {
      if (tracking.status === "notDetermined") {
        await gateway.requestTracking();
      }
    })
    .catch(ignore);

  await gateway.initialize();
}
