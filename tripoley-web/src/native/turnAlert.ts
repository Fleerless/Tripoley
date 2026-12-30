import { Haptics, NotificationType } from "@capacitor/haptics";
import { LocalNotifications } from "@capacitor/local-notifications";
import { useEffect, useRef } from "react";
import { isNative } from "./platform";

export function roseToMyTurn(previous: boolean, current: boolean): boolean {
  return current && !previous;
}

export function useTurnNative(isMyTurn: boolean): void {
  const previous = useRef(false);
  useEffect(() => {
    const rose = roseToMyTurn(previous.current, isMyTurn);
    previous.current = isMyTurn;
    if (!rose || !isNative()) return;
    void Haptics.notification({ type: NotificationType.Success }).catch(() => {});
    void notifyTurn();
  }, [isMyTurn]);
}

async function notifyTurn(): Promise<void> {
  const status = await LocalNotifications.checkPermissions().catch(() => null);
  if (status?.display !== "granted") return;
  await LocalNotifications.schedule({
    notifications: [{ id: Date.now() % 100_000, title: "Tripoley", body: "It's your turn." }],
  }).catch(() => {});
}
