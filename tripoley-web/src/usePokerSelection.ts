import { useCallback, useEffect, useState } from "react";
import type { CardDto } from "./api/contracts";

const sameCard = (a: CardDto, b: CardDto) => a.suit === b.suit && a.rank === b.rank;

const MAX_PICKS = 5;

export function usePokerSelection(active: boolean) {
  const [picked, setPicked] = useState<CardDto[]>([]);

  useEffect(() => {
    if (!active) setPicked([]);
  }, [active]);

  const toggle = useCallback((card: CardDto) => {
    setPicked((prev) =>
      prev.some((c) => sameCard(c, card))
        ? prev.filter((c) => !sameCard(c, card))
        : prev.length < MAX_PICKS
          ? [...prev, card]
          : prev,
    );
  }, []);

  const clear = useCallback(() => setPicked([]), []);

  return { picked, toggle, clear };
}
