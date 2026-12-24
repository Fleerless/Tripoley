# e2e

A Playwright harness that captures the README screenshots by driving the real app through
the guest flow (sign in, create room, add bots, ready up, start, deal). It writes
`docs/screenshots/{welcome,lobby,table}.jpg`. It is also the seed of the end-to-end suite
tracked by issue #17.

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
