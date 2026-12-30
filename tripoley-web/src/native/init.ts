import { App } from "@capacitor/app";
import { LocalNotifications } from "@capacitor/local-notifications";
import { SplashScreen } from "@capacitor/splash-screen";
import { StatusBar, Style } from "@capacitor/status-bar";
import { initNativeAuth } from "./nativeAuth";
import { isNative } from "./platform";

export async function initNative(): Promise<void> {
  if (!isNative()) return;

  await StatusBar.setStyle({ style: Style.Dark }).catch(() => {});
  await LocalNotifications.requestPermissions().catch(() => {});
  await initNativeAuth().catch(() => {});

  await App.addListener("backButton", ({ canGoBack }) => {
    if (canGoBack) window.history.back();
    else void App.exitApp();
  });

  await SplashScreen.hide().catch(() => {});
}
