import { useEffect, useRef, useState } from "react";
import { useAds } from "./adContext";
import { HouseAd } from "./HouseAd";
import type { PassivePlacement } from "./types";
import { AD_SLOT_HEIGHT, useRoomForAd } from "./useRoomForAd";

type SlotState = "pending" | "filled" | "house";

interface AdSlotProps {
  placement: PassivePlacement;
  roomCode?: string;
}

function AdUnit({ placement, roomCode }: AdSlotProps) {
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
    <div className="ad-unit" data-state={state}>
      <div ref={containerRef} className="ad-slot-display" hidden={state === "house"} />
      {state === "house" && <HouseAd placement={placement} roomCode={roomCode} />}
    </div>
  );
}

export function AdSlot(props: AdSlotProps) {
  const slotRef = useRef<HTMLDivElement>(null);
  const hasRoom = useRoomForAd(slotRef);

  return (
    <div ref={slotRef} className="ad-slot" hidden={!hasRoom} style={{ height: AD_SLOT_HEIGHT }}>
      {hasRoom && <AdUnit {...props} />}
    </div>
  );
}
