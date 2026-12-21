import type { AchievementType } from "../api/contracts";

export const ACHIEVEMENT_INFO: Record<AchievementType, { title: string; description: string }> = {
  PokerPot25: { title: "Small Stakes", description: "Win a poker pot of 25 chips or more" },
  PokerPot50: { title: "High Roller", description: "Win a poker pot of 50 chips or more" },
  PokerPot100: { title: "Whale", description: "Win a poker pot of 100 chips or more" },
  PokerPot200: { title: "Jackpot", description: "Win a poker pot of 200 chips or more" },
  MichiganRoundWin: { title: "Out First", description: "Win a Michigan Rummy round" },
  HeartsFaceCardSweep: { title: "Hearts Sweep", description: "Collect every face card pool in Hearts" },
  PokerFullHouse: { title: "Full House", description: "Win a poker round with a full house" },
  PokerStraightFlush: { title: "Straight Flush", description: "Win a poker round with a straight flush" },
  PokerFourOfAKind: { title: "Quads", description: "Win a poker round with four of a kind" },
  PokerBeatFour: { title: "Table Cleaner", description: "Win a showdown against four or more players" },
};
