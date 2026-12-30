import { iapEnabled } from "./iapConfig";
import { isNative } from "./platform";

export type Platform = "web" | "native";

const OVERRIDE_KEY = "tripoley.platform";

function overriddenPlatform(): Platform | null {
  if (!import.meta.env.DEV) return null;

  const requested = new URLSearchParams(window.location.search).get("platform");
  if (requested === "web" || requested === "native") {
    localStorage.setItem(OVERRIDE_KEY, requested);
    return requested;
  }
  if (requested === "auto") {
    localStorage.removeItem(OVERRIDE_KEY);
    return null;
  }

  const stored = localStorage.getItem(OVERRIDE_KEY);
  return stored === "web" || stored === "native" ? stored : null;
}

export function activePlatform(): Platform {
  return overriddenPlatform() ?? (isNative() ? "native" : "web");
}

export interface FeatureFlags {
  socialAuth: boolean;
  buyChips: boolean;
  ads: boolean;
}

export function features(): FeatureFlags {
  const native = activePlatform() === "native";
  return {
    socialAuth: true,
    buyChips: native ? iapEnabled() : true,
    ads: !native,
  };
}
