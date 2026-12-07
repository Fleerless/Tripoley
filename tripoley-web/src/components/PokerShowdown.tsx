import type { CardDto, PlayerSeatView, PokerCategory, PokerShowdownView } from "../api/contracts";
import { Card, RANK_ORDER, cardKey } from "./Card";
import { seatName } from "../lib/seats";

const CATEGORY_LABEL: Record<PokerCategory, string> = {
  HighCard: "High Card",
  Pair: "Pair",
  TwoPair: "Two Pair",
  ThreeOfAKind: "Three of a Kind",
  Straight: "Straight",
  Flush: "Flush",
  FullHouse: "Full House",
  FourOfAKind: "Four of a Kind",
  StraightFlush: "Straight Flush",
};

function groupHand(cards: CardDto[]): CardDto[] {
  const countByRank = new Map<string, number>();
  for (const card of cards) countByRank.set(card.rank, (countByRank.get(card.rank) ?? 0) + 1);
  return [...cards].sort((a, b) => {
    const byCount = (countByRank.get(b.rank) ?? 0) - (countByRank.get(a.rank) ?? 0);
    return byCount !== 0 ? byCount : RANK_ORDER[b.rank] - RANK_ORDER[a.rank];
  });
}

interface PokerShowdownProps {
  showdown: PokerShowdownView;
  tableSeats: PlayerSeatView[];
  confirmed: boolean;
  onContinue: () => void;
}

export function PokerShowdown({ showdown, tableSeats, confirmed, onContinue }: PokerShowdownProps) {
  return (
    <div className="poker-panel poker-showdown">
      <div className="poker-title">Showdown</div>
      {showdown.awards.map((award) => (
        <div
          key={award.seatIndex}
          className={["poker-showdown-row", award.chips > 0 ? "winner" : ""].filter(Boolean).join(" ")}
        >
          <span className="poker-showdown-name">{seatName(tableSeats, award.seatIndex)}</span>
          <span className="poker-showdown-category">{CATEGORY_LABEL[award.category]}</span>
          <span className="poker-card-row">
            {groupHand(award.hand).map((card) => (
              <Card key={`${award.seatIndex}-${cardKey(card)}`} card={card} />
            ))}
          </span>
          {award.chips > 0 && <span className="poker-badge">+{award.chips}</span>}
        </div>
      ))}
      {showdown.carryover > 0 && (
        <div className="poker-carryover">Carried over: {showdown.carryover}</div>
      )}
      {confirmed ? (
        <div className="poker-wait">Waiting for others…</div>
      ) : (
        <button type="button" className="poker-btn" onClick={onContinue}>
          Continue
        </button>
      )}
    </div>
  );
}
