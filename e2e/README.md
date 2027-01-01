# e2e

Playwright browser tests that drive the real app. Two specs live here:

- **`game.spec.ts`** is the end-to-end suite (issue #17): it opens **three independent guest
  clients**, has them join one room from the lobby, and drives a **full hand** across all three
  (Ante -> Hearts -> Poker select/bet/showdown -> Michigan Rummy -> round over), asserting the
  hand completes and the clients stay in sync. Shared driving logic lives in `helpers.ts`.
- **`capture.spec.ts`** captures the README screenshots by driving a single guest plus bots. It
  writes `docs/screenshots/{welcome,lobby,table,profile,how-to-play}.jpg`.

- **welcome / lobby / table** come from the guest flow (sign in, create room, add bots, ready up, start, deal).
- **how-to-play** is the static `/how-to-play.html` page.
- **profile** signs in as a seeded account via the API's Development-only `POST /auth/dev-login`
  (so the shot shows realistic stats and achievements). The API must be running in Development.

Every user-facing page/screen/modal should have a capture here; add new ones as pages are added.
The canonical screen list lives in `screens.ts`. Add a screen by adding an entry there and a
capture step in `capture.spec.ts`.

## Run locally

Start the full stack first (Postgres, the API on :5106, and the web app on :5173), then:

```bash
cd e2e
npm install
npx playwright install chromium   # first time only; browsers cache globally
npm run capture                   # headless
npm run capture:headed            # watch it drive a visible browser
```

Point it at a different origin with `BASE_URL`, for example production:

```bash
BASE_URL=https://tripoley.jeffreyfleer.com npm run capture
```

Guest play needs no Google or Stripe keys and no reachable database, so the capture runs
against a bare stack.

## Run the end-to-end game test

The same bare stack works: the API on :5106 (Development) and the web app on :5173. No database
is required, because all three clients play as guests.

```bash
cd e2e
npm install
npx playwright install chromium   # first time only
npx playwright test game.spec.ts              # headless
npx playwright test game.spec.ts --headed     # watch three browsers play a full hand
```

Heads-up for local runs: `tripoley-web/.env.local` (gitignored) may point `VITE_HUB_URL` at a
LAN host, and Vite bakes that into `vite build`. When serving a local web build for this test,
force the local API:

```bash
cd tripoley-web
VITE_HUB_URL=http://localhost:5106/hubs/gamehub npm run dev   # or the same env before `vite build`
```

CI runs this spec as a blocking job (see `.github/workflows/ci.yml`): it boots the API, builds
and serves the web app, then runs `game.spec.ts` with Playwright's `retries: 2`.
