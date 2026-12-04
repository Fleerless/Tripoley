import { useState } from "react";
import type { CardDto, PlayerSeatView, PokerSeatView } from "../api/contracts";
import { Card, cardKey, sortHand } from "./Card";
import { seatName } from "../lib/seats";

const sameCard = (a: CardDto, b: CardDto) => a.suit === b.suit && a.rank === b.rank;

interface PokerSelectionProps {
  hand: CardDto[];
  selection: CardDto[] | null;
  seats: PokerSeatView[];
  tableSeats: PlayerSeatView[];
  onConfirm: (cards: CardDto[]) => void;
}

export function PokerSelection({ hand, selection, seats, tableSeats, onConfirm }: PokerSelectionProps) {
  const [picked, setPicked] = useState<CardDto[]>([]);

  if (selection) {
    const waiting = seats
      .filter((s) => !s.hasSelected)
      .map((s) => seatName(tableSeats, s.seatIndex));
    return (
      <div className="poker-panel poker-selection">
        <div className="poker-title">Your five cards are set</div>
        <div className="poker-card-row">
          {selection.map((card) => (
            <Card key={cardKey(card)} card={card} />
          ))}
        </div>
        <div className="poker-wait">
          {waiting.length > 0 ? `Waiting for ${waiting.join(", ")}` : "Starting betting…"}
        </div>
      </div>
    );
  }

  const toggle = (card: CardDto) =>
    setPicked((prev) =>
      prev.some((c) => sameCard(c, card))
        ? prev.filter((c) => !sameCard(c, card))
        : prev.length < 5
          ? [...prev, card]
          : prev,
    );

  return (
    <div className="poker-panel poker-selection">
      <div className="poker-title">Pick five cards for poker ({picked.length}/5)</div>
      <div className="poker-card-row">
        {sortHand(hand).map((card) => (
          <Card
            key={cardKey(card)}
            card={card}
            highlighted={picked.some((c) => sameCard(c, card))}
            onClick={() => toggle(card)}
          />
        ))}
      </div>
      <button
        type="button"
        className="poker-btn"
        disabled={picked.length !== 5}
        onClick={() => onConfirm(picked)}
      >
        Confirm
      </button>
    </div>
  );
}
