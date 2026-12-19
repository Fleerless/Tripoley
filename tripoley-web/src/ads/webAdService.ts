import type { AdConfig } from "./adConfig";
import type { AdService, RewardedOffer } from "./adService";
import type { DisplayStatus, PassivePlacement, RewardedOutcome, RewardedPlacement } from "./types";

export interface WebAdServiceDeps {
  loadScript: (config: AdConfig) => Promise<void>;
  displayTimeoutMs: number;
  offerTimeoutMs: number;
}

export function createWebAdService(config: AdConfig, deps: WebAdServiceDeps): AdService {
  let scriptReady: Promise<void> | null = null;
  const ensureScript = () => {
    scriptReady ??= deps.loadScript(config).catch((error: unknown) => {
      scriptReady = null;
      throw error;
    });
    return scriptReady;
  };

  let rewardedInFlight = false;

  function mountDisplay(
    placement: PassivePlacement,
    element: HTMLElement,
    onStatus: (status: DisplayStatus) => void,
  ): () => void {
    const slot = config.slots[placement];
    if (slot === undefined) {
      onStatus("unavailable");
      return () => {};
    }

    let cancelled = false;
    let settled = false;
    let node: HTMLElement | null = null;
    let observer: MutationObserver | null = null;
    let timer: ReturnType<typeof setTimeout> | undefined;

    const report = (status: DisplayStatus) => {
      if (cancelled || settled) return;
      settled = true;
      clearTimeout(timer);
      onStatus(status);
    };

    ensureScript().then(
      () => {
        if (cancelled) return;
        const ins = document.createElement("ins");
        ins.className = "adsbygoogle";
        ins.style.display = "block";
        ins.dataset.adClient = config.client;
        ins.dataset.adSlot = slot;
        ins.dataset.adFormat = "auto";
        ins.dataset.fullWidthResponsive = "true";
        if (config.testMode) ins.dataset.adtest = "on";
        node = ins;

        observer = new MutationObserver(() => {
          const status = ins.dataset.adStatus;
          if (status === "filled") report("filled");
          else if (status === "unfilled") report("unavailable");
        });
        observer.observe(ins, { attributes: true, attributeFilter: ["data-ad-status"] });
        timer = setTimeout(() => report("unavailable"), deps.displayTimeoutMs);

        element.appendChild(ins);
        (window.adsbygoogle ??= []).push({});
      },
      () => report("unavailable"),
    );

    return () => {
      cancelled = true;
      clearTimeout(timer);
      observer?.disconnect();
      node?.remove();
    };
  }

  async function prepareRewarded(placement: RewardedPlacement): Promise<RewardedOffer | null> {
    if (rewardedInFlight) return null;
    rewardedInFlight = true;

    try {
      await ensureScript();
    } catch {
      rewardedInFlight = false;
      return null;
    }

    const adBreak = window.adBreak;
    if (adBreak === undefined) {
      rewardedInFlight = false;
      return null;
    }

    return new Promise<RewardedOffer | null>((resolveOffer) => {
      let resolveOutcome: (outcome: RewardedOutcome) => void = () => {};
      const outcome = new Promise<RewardedOutcome>((resolve) => {
        resolveOutcome = resolve;
      });

      let offerSettled = false;
      const settleOffer = (offer: RewardedOffer | null) => {
        if (offerSettled) return;
        offerSettled = true;
        clearTimeout(offerTimer);
        if (offer === null) rewardedInFlight = false;
        resolveOffer(offer);
      };
      const offerTimer = setTimeout(() => settleOffer(null), deps.offerTimeoutMs);

      adBreak({
        type: "reward",
        name: placement,
        beforeReward: (showAd) =>
          settleOffer({
            show: () => {
              showAd();
              return outcome;
            },
          }),
        adViewed: () => resolveOutcome("viewed"),
        adDismissed: () => resolveOutcome("dismissed"),
        adBreakDone: () => {
          settleOffer(null);
          resolveOutcome("dismissed");
          rewardedInFlight = false;
        },
      });
    });
  }

  return { mountDisplay, prepareRewarded };
}
