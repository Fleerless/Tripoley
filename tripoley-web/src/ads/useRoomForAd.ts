import { useLayoutEffect, useState, type RefObject } from "react";
import { useIsMobile } from "../useIsMobile";

export const AD_SLOT_HEIGHT = 110;

function pixels(value: string): number {
  return Number.parseFloat(value) || 0;
}

export function useRoomForAd(slotRef: RefObject<HTMLElement | null>): boolean {
  const isMobile = useIsMobile();
  const [hasRoom, setHasRoom] = useState(false);

  useLayoutEffect(() => {
    const slot = slotRef.current;
    const screen = slot?.parentElement;
    const content = slot?.previousElementSibling;
    const page = screen?.parentElement;
    if (!slot || !screen || !content || !page) return;

    const measure = () => {
      const gap = pixels(getComputedStyle(screen).rowGap);
      const pageBottomPadding = pixels(getComputedStyle(page).paddingBottom);
      const contentBottom = content.getBoundingClientRect().bottom + window.scrollY;
      setHasRoom(contentBottom + gap + AD_SLOT_HEIGHT + pageBottomPadding <= window.innerHeight);
    };

    measure();
    const observer = new ResizeObserver(measure);
    observer.observe(screen);
    window.addEventListener("resize", measure);
    return () => {
      observer.disconnect();
      window.removeEventListener("resize", measure);
    };
  }, [slotRef]);

  return isMobile || hasRoom;
}
