import type { DisplayStatus, PassivePlacement, RewardedOutcome, RewardedPlacement } from "./types";

export interface RewardedOffer {
  show(): Promise<RewardedOutcome>;
}

export interface AdService {
  mountDisplay(
    placement: PassivePlacement,
    element: HTMLElement,
    onStatus: (status: DisplayStatus) => void,
  ): () => void;

  prepareRewarded(placement: RewardedPlacement): Promise<RewardedOffer | null>;
}
