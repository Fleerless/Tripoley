import { useEffect, useRef, useState } from "react";
import { useAds } from "./adContext";
import { HouseAd } from "./HouseAd";
import type { PassivePlacement } from "./types";

type SlotState = "pending" | "filled" | "house";

export function AdSlot({ placement, roomCode }: { placement: PassivePlacement; roomCode?: string }) {
  const { service, policy } = useAds();
  const containerRef = useRef<HTMLDivElement>(null);
  const allowedRef = useRef<boolean | null>(null);
  const [state, setState] = useState<SlotState>("pending");

  useEffect(() => {
    allowedRef.current ??= policy.tryAcquire(placement);
    if (!allowedRef.current || containerRef.current === null) {
      setState("house");
      return;
    }

    return service.mountDisplay(placement, containerRef.current, (status) =>
      setState(status === "filled" ? "filled" : "house"),
    );
  }, [service, policy, placement]);

  return (
    <div className="ad-slot" data-state={state}>
      <div ref={containerRef} className="ad-slot-display" hidden={state === "house"} />
      {state === "house" && <HouseAd placement={placement} roomCode={roomCode} />}
    </div>
  );
}
