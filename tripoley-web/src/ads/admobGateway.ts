export interface ConsentState {
  status: string;
  isConsentFormAvailable?: boolean;
}

export interface TrackingState {
  status: string;
}

export interface NativeBannerRequest {
  adId: string;
  isTesting: boolean;
}

export interface AdMobGateway {
  requestConsentInfo(): Promise<ConsentState>;
  showConsentForm(): Promise<void>;
  trackingStatus(): Promise<TrackingState>;
  requestTracking(): Promise<void>;
  initialize(): Promise<void>;
  showBanner(request: NativeBannerRequest): Promise<void>;
  removeBanner(): Promise<void>;
  onBannerLoaded(listener: () => void): () => void;
  onBannerFailed(listener: () => void): () => void;
}
