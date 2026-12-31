export interface Screen {
  name: string;
  alt: string;
}

export const SCREENS = {
  welcome: {
    name: "welcome",
    alt: "Welcome card with Google sign-in and guest play",
  },
  createGame: {
    name: "create-game",
    alt: "Create-game screen with ante and max-raise stake sliders, create room, join by code, and the open-rooms list",
  },
  lobby: {
    name: "lobby",
    alt: "In-room lobby with bot opponents and ready-up",
  },
  table: {
    name: "table",
    alt: "The neon Tripoley mat mid-deal: the pools, player seats with chip stacks, and poker card selection",
  },
  profile: {
    name: "profile",
    alt: "Player profile page: bank, games played, poker win rate, and achievements",
  },
  howToPlay: {
    name: "how-to-play",
    alt: "Public how-to-play page explaining the Hearts, Poker, and Michigan Rummy phases",
  },
  privacyPolicy: {
    name: "privacy-policy",
    alt: "Public privacy policy page covering account, analytics, advertising, and error-tracking data",
  },
} satisfies Record<string, Screen>;
