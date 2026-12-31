import { Capacitor } from "@capacitor/core";
import type { NativeOs } from "../ads/admobConfig";

export function isNative(): boolean {
  return Capacitor.isNativePlatform();
}

export function nativeOs(): NativeOs {
  return Capacitor.getPlatform() as NativeOs;
}
