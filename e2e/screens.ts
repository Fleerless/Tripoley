export interface Screen {
  name: string;
  alt: string;
}

export const SCREENS = {
  welcome: {
    name: "welcome",
    alt: "Welcome card with Google sign-in and guest play",
  },
  lobby: {
    name: "lobby",
    alt: "In-room lobby with bot opponents and ready-up",
  },
  table: {
    name: "table",
    alt: "The neon Tripoley mat mid-deal: the pools, player seats with chip stacks, and poker card selection",
  },
} satisfies Record<string, Screen>;
