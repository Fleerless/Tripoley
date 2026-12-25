export interface AdBreakDoneInfo {
  breakStatus: string;
}

export interface AdBreakRequest {
  type: "reward";
  name: string;
  beforeReward: (showAd: () => void) => void;
  adViewed: () => void;
  adDismissed: () => void;
  adBreakDone: (info: AdBreakDoneInfo) => void;
}

declare global {
  interface Window {
    adsbygoogle?: unknown[];
    adBreak?: (request: AdBreakRequest) => void;
    adConfig?: (config: object) => void;
  }
}
