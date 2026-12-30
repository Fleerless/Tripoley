/// <reference types="vite/client" />

interface ImportMetaEnv {
  readonly VITE_GOOGLE_CLIENT_ID?: string;
  readonly VITE_APPLE_CLIENT_ID?: string;
  readonly VITE_APPLE_REDIRECT_URI?: string;
  readonly VITE_GOOGLE_WEB_CLIENT_ID?: string;
  readonly VITE_GOOGLE_IOS_CLIENT_ID?: string;
  readonly VITE_APPLE_NATIVE_CLIENT_ID?: string;
  readonly VITE_IAP_ENABLED?: string;
  readonly VITE_ADSENSE_CLIENT?: string;
  readonly VITE_ADSENSE_SLOT_LANDING?: string;
  readonly VITE_ADSENSE_SLOT_LOBBY?: string;
  readonly VITE_ADSENSE_TEST_MODE?: string;
}
