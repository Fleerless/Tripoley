# Native app research (App Store + Play Store)

Research for issue #159. Captures what it takes to ship Tripoley as a native
app on the Apple App Store and Google Play, given that it is already a deployed
React/TypeScript web app talking to an ASP.NET Core + SignalR backend.

This is a decision-support document, not a commitment to build. Nothing here
changes the current web-only deployment. Store policies move fast, so treat the
dated facts as "true as of December 2026" and re-verify before you actually
submit.

## TL;DR recommendation

- **Framework: Capacitor.** Wrap the existing React app in a native shell. One
  codebase for web + iOS + Android, no second UI layer to maintain. React Native
  would mean rebuilding the entire view layer for a game whose whole value is the
  custom 80's mat. Not worth it for a solo portfolio project.
- **The real risk is not technology, it is two App Review policies:**
  1. Apple **Guideline 4.2 (minimum functionality)** rejects "a website in a
     container." A Capacitor app passes only when it bundles its web assets
     locally and uses real native features, and does not just load
     `tripoley.jeffreyfleer.com` in a WebView.
  2. **Simulated gambling.** Poker + virtual chips = a mandatory high age rating
     (**18+ on Apple** under its 2025-2026 tiers, where frequent/intense simulated
     gambling now lands at 18+ and infrequent at 13+; the old 17+ band was retired;
     Teen+ on Google) and a hard requirement that chips are play-money only, never
     cashable. Our chips already have no cash value, which is the compliant side of
     the line.
- **Monetization splits by platform.** Stripe Buy Chips is a web-only path. In a
  native iOS app, selling chips (a digital good consumed in-app) triggers
  **Guideline 3.1.1** and must go through Apple In-App Purchase (Apple takes a
  cut). Same story on Google Play Billing. Ads also split: web uses AdSense,
  native uses the AdMob SDK. See section 6.
- **Prerequisite before any store launch: real accounts + persistence.** The
  anonymous-GUID identity does not survive a reinstall, and both stores require
  in-app account deletion if you offer account creation. This is issue #4
  (database) territory and should land first.

---

## 1. What each store requires

### Accounts, fees, verification

| | Apple App Store | Google Play |
| --- | --- | --- |
| Developer account | Apple Developer Program, **$99/year** | Play Developer account, **$25 one-time** |
| Identity verification | Required (D-U-N-S for orgs; individual works for a solo dev) | **Mandatory developer verification**, phased: opened for all developers Mar 2026; first enforced in Brazil, Indonesia, Singapore, Thailand on Sep 30 2026; global rollout begins Jan 2027. Any app on a certified Android device must be tied to a verified developer. New accounts already submit a trader-status declaration + identity verification at creation (since 2023). |
| New-account testing gate | none | Personal accounts created recently must run a **14-day closed test with at least 12 opted-in testers** before production review |
| Build toolchain (Dec 2026) | Xcode 26+ / SDK 26+; min deployment target iOS 13 | Must target **Android 16 / API 36+** for new apps from Aug 31 2026 |
| Binary format | `.ipa` | **Android App Bundle (.aab)**, not a bare APK; native code needs a 64-bit slice |
| Review | Human + automated review, days of latency, can reject | Mostly automated, faster, still enforces policy |

The Google 14-day/12-tester gate is the sneaky one: it adds two weeks of lead
time before you can even request production. Plan for it.

### Legal / privacy (both stores, non-negotiable)

- **Privacy policy at a public URL.** We already owe this for AdSense (see
  `MANUAL_SETUP.md` section 2); it is also a store gate. One policy can cover web
  + native if written to.
- **Apple Privacy Nutrition Labels** (App Store Connect) and **Google Data
  Safety form** (Play Console): declare every data type collected, why, and
  whether it is linked to identity or used for tracking. Ads + analytics SDKs
  collect data, so these will not be empty.
- **In-app account deletion.** Apple Guideline 5.1.1(v) and Google's equivalent:
  if users can create an account, the app must let them delete it (and the
  associated data) from inside the app. Ties directly to the accounts/persistence
  prerequisite.
- **Apple privacy manifest** (`PrivacyInfo.xcprivacy`): declares data use and any
  "required-reason" APIs. Ad SDKs ship their own manifests you must not strip.

### Store listing assets (both)

Screenshots in required sizes (Apple has per-device sizes; Google wants 2-8 plus
a **1024x500 feature graphic**), app icon, description, category, content rating
questionnaire. The 80's mat is a genuine asset advantage here.

---

## 2. Can one framework serve both stores?

Yes. Both Capacitor and React Native produce real native binaries for iOS and
Android from one JS/TS codebase. The question is not "can one codebase target
both stores" (both can) but "how much of our existing code survives."

- **Capacitor:** keeps the existing React app as-is and runs it in a native
  WebView, bridging to native APIs via plugins. Web, iOS, Android share the same
  UI code. This is the "wrap what we have" path.
- **React Native:** shares language and logic but **not** the view layer. Every
  component renders to native views, so the entire mat/table/hand UI would be
  rebuilt in RN primitives. Shared code is limited to non-visual logic.

So "same framework for both stores" is a solved problem either way. The real
fork is section 3.

---

## 3. The "enterprise" way to translate a web app to native

There are three recognized approaches. For an existing React web app whose
centerpiece is a bespoke UI, they rank clearly:

1. **Capacitor (recommended).** Industry-standard successor to Cordova, from the
   Ionic team. Bundles the web build locally into a native shell, exposes native
   capabilities (push, storage, in-app purchase, ATT prompt, etc.) through
   plugins. Fastest path to both stores for a team that already ships web. The
   backend does not change at all: the app still talks to the same SignalR hub
   with the same JWT. **This matches the CLAUDE.md section 9 lean already.**
2. **React Native (parallel client).** Native feel and performance, but a second
   view layer to build and maintain forever. Justified only if WebView
   performance or native polish becomes a real product problem. For a turn-based
   card game (tiny message rate, no heavy animation budget) the WebView is fine.
   If ever pursued, keep `contracts.ts` / `session.ts` / `gameConnection.ts` /
   `useGame.ts` in a shared package so only token storage differs per platform.
3. **PWA (not a store option).** Installable from the browser, but **Apple does
   not list PWAs in the App Store** and Google's PWA listing path (via Bubblewrap
   / Trusted Web Activity) is Android-only and still essentially a wrapper. A PWA
   is a fine web enhancement but does not satisfy "get into both stores."

### What Capacitor adoption actually involves for this repo

- Add Capacitor to `tripoley-web`, point it at the existing Vite build output.
- Add the iOS (Xcode) and Android (Android Studio) native projects it generates.
- Bundle assets locally; do **not** just load the remote URL (that is the 4.2
  trap, section 4).
- Add plugins only as needed: In-App Purchase / billing, AdMob, push
  notifications, ATT.
- Build on a Mac for iOS (we have the Mac mini). Android can build anywhere.

---

## 4. Concerns and gotchas (the part worth reading twice)

### 4.1 Apple Guideline 4.2 - minimum functionality (highest rejection risk)

Apple rejects apps that are "a website with an app icon." Capacitor is **not**
auto-rejected for being a WebView; it is rejected when the experience adds
nothing over the browser. To stay on the safe side:

- Bundle the web assets **inside** the binary (offline-capable shell), do not
  remote-load the site.
- Lean on genuine native features (push notifications for "your turn", native
  share, haptics, home-screen presence, offline handling). Turn notifications are
  already a roadmap item (#15) and are exactly the kind of native value 4.2 wants
  to see.
- A multiplayer real-time game with its own UI is far from a thin wrapper, so our
  odds are good, but the submission must look like an app, not a bookmark.

### 4.2 Simulated gambling (rating + content policy)

Poker with chips is "simulated gambling" to both stores even though no real money
is won:

- **Age rating jumps.** Apple moved to a 4+/9+/13+/16+/18+ system in 2025-2026
  (the old 12+ and 17+ bands are gone). Simulated gambling maps to **18+ when
  frequent/intense, 13+ when infrequent**, so a poker-with-chips core will almost
  certainly land at **18+ on Apple**. Google uses the **IARC** questionnaire,
  which maps "simulated gambling" to region-specific boards: for our US audience
  that is **ESRB Teen** (PEGI 12 in Europe, IARC generic 12+). Pure play-money
  poker lands in that Teen/12 band; only real-money realism or a casino framing
  pushes it toward 18+. So expect roughly **Teen on Google, 18+ on Apple** for
  the same app. Answer each content-rating questionnaire accurately; a wrong
  answer is a takedown risk.
- **Chips must be play-money.** The compliant pattern every peer app states
  explicitly: "virtual chips, no cash value, cannot be exchanged for money." Our
  chips already behave this way. **Do not** add any cash-out, trading, or
  real-prize mechanic, or it crosses into real-money gambling (licensing,
  geo-restrictions, a different universe of compliance).
- Keep store copy honest: describe it as a social/casual card game with virtual
  chips, not "win big."

### 4.3 In-app purchase vs Stripe (Buy Chips)

This is the one that costs money and rework:

- Chips are a **digital good consumed in the app**, so **Apple Guideline 3.1.1**
  requires Apple In-App Purchase for the purchase inside an iOS app, and **Google
  Play Billing** for Android. The platform cut is **15% in practice for us, not
  30%**: Apple's **Small Business Program** charges 15% to any developer under
  $1M USD in annual proceeds, and developers new to the App Store qualify
  automatically; Google Play likewise charges **15% on the first $1M of earnings
  each calendar year** (Google's 2026 fee changes lower this further, to as little
  as 10% on new-install transactions under some programs). The standard 30% only
  kicks in above $1M/year, which this app will not reach. That 15% still stacks on
  top of the Stripe-level economics already noted (the $0.99 pack is already
  roughly a third fees), so an IAP pack nets less than the web pack.
- **Stripe stays the web path.** Our current Stripe Buy Chips flow is fine on the
  web build. In the native apps it generally cannot be the in-app purchase path
  for chips.
- **US storefront nuance (post-Epic).** This carve-out is in the live text of
  Apple's own Guideline 3.1.1: entitlements "are not required for developers to
  include buttons, external links, or other calls to action in their United
  States storefront apps," while "in all other storefronts, except for the United
  States storefront, where this prohibition does not apply," those external
  calls-to-action are banned without an entitlement. So a US app may today link
  out to Stripe for chips. But this exists only because a court ordered it and
  Apple is appealing, so it is litigation-driven and could be withdrawn; other
  regions already differ (the EU has its own separate terms). Do not build the
  monetization around it: treat IAP as the default and any external-link
  allowance as a bonus that may vanish.
- Practical implication: budget for implementing StoreKit / Play Billing chip
  SKUs if the native app is to sell chips at all. Server-side fulfillment needs an
  IAP receipt-validation path alongside the existing Stripe webhook.

### 4.4 Identity and account deletion

The anonymous-GUID identity (CLAUDE.md section 9) does not survive reinstalls and
cannot satisfy the in-app account-deletion requirement meaningfully. Real
accounts + persistence (issue #4) is a **prerequisite**, plus Sign in with Apple
if any third-party login is offered on iOS.

### 4.5 Operational gotchas

- **Two-week Google closed-test gate** (section 1) front-loads schedule.
- **Annual Apple $99** recurring cost; the app is pulled if it lapses.
- **Forced toolchain upgrades**: Apple/Google raise minimum SDK/target every year
  (iOS 13 min + Xcode 26, Android 16/API 36). A native app is a standing
  maintenance commitment the web build does not have.
- **Review latency and rejections** add real calendar time; first submission
  often bounces. Budget iterations.
- **App review needs a working demo account** / path to see gameplay without a
  live opponent; a multiplayer-only game can stump a reviewer who sees an empty
  lobby. Bots (#14) double as a reviewer-friendliness feature, not just a
  liquidity fix.

---

## 5. How you actually submit to each store

### Apple App Store (needs the Mac mini)

1. Enroll in the Apple Developer Program ($99/yr), complete identity.
2. In **App Store Connect**, create the app record: bundle id, name, category,
   age rating questionnaire (declare simulated gambling), privacy nutrition
   labels, privacy policy + support URLs, screenshots.
3. Build the Capacitor iOS project in **Xcode 26+**, sign with your
   distribution certificate + provisioning profile.
4. Upload the build (Xcode Organizer or `altool`/Transporter) to App Store
   Connect; it also goes to **TestFlight** for beta testing.
5. Attach the build to the app record, submit for **App Review**. Respond to any
   rejection (4.2 and simulated gambling are the likely ones).
6. On approval, release (manual or automatic).

### Google Play

1. Create the Play Developer account ($25 once), complete **developer
   verification**.
2. In **Play Console**, create the app, fill the **Data Safety** form, content
   rating questionnaire (simulated gambling), privacy policy URL, store listing +
   **1024x500 feature graphic** and screenshots.
3. Build the Capacitor Android project as a signed **.aab** (Play App Signing
   recommended).
4. Upload to a **closed testing** track and run the **14-day / 12-tester** gate
   if the account requires it.
5. Promote to production, submit for review.
6. On approval, staged or full rollout.

A native CI path (extending the existing GitHub Actions) can automate the build
and upload steps later (e.g. Fastlane), but the account setup, questionnaires,
and first submission are manual by nature.

---

## 6. Ads and monetization tracking (per issue request)

Current state (web, already in `MANUAL_SETUP.md`): **AdSense** display ads are
live-capable and safe-by-default (publisher `pub-6630928305554520`, `ads.txt`
served), H5/rewarded deferred, Stripe Buy Chips wired. Keep that intact. The
native app does **not** reuse AdSense; here is how each piece maps when native
lands:

| Concern | Web (today) | Native app (future) |
| --- | --- | --- |
| Display / rewarded ads | **AdSense** (`ads.txt`, PR #102, live) | **AdMob SDK** (native only); `app-ads.txt` (PR #104, parked) authorizes it |
| Verification file | `/ads.txt` (served, live) | `/app-ads.txt` (served from same web host; PR #104 unparks when native ships) |
| Buy chips | **Stripe** (PR #106) | **Apple IAP / Google Play Billing** (new work, section 4.3) |
| Ad consent | AdSense EEA/UK consent message | **UMP SDK** consent form, then **ATT** prompt, then AdMob init (that exact order), iOS |
| Attribution | web cookies | **SKAdNetwork** (iOS) via AdMob; add Google's SKAdNetwork id to Info.plist |

Key reminders carried forward:

- **`app-ads.txt` (PR #104) stays parked until a native app is actually heading
  for submission** (decided 2026-12-20). The trigger to unpark: create the AdMob
  account, get the real `pub-...` id, replace the placeholder, merge #104, verify
  it serves at `tripoley.jeffreyfleer.com/app-ads.txt`. AdMob is native-SDK only,
  so there is nothing to merge before then.
- **AdMob is separate from AdSense** even on the same Google account: `ads.txt`
  is web (AdSense), `app-ads.txt` is native (AdMob). Confirm the AdMob `pub-` id
  in AdMob Settings; it may or may not equal the AdSense one.
- **iOS ad consent order is fixed:** UMP consent form, then App Tracking
  Transparency prompt, then initialize the Google Mobile Ads SDK. Declare tracking
  in the privacy manifest (`NSPrivacyTracking`) and add the SKAdNetwork items, or
  attribution and personalized ads silently break.
- **Revenue reality (unchanged):** niche, unmarketed, likely low DAU; ad revenue
  is pennies per DAU. Platform IAP cuts stack on Stripe-level fees. The native
  app is a portfolio/distribution play, not a revenue bet.

---

## 7. Suggested sequencing (if/when this is greenlit)

1. **Accounts + persistence (issue #4)** - prerequisite for account deletion and
   durable identity across reinstalls.
2. **Bots (issue #14)** - reviewer-friendliness and launch liquidity.
3. **Privacy policy page** - needed for AdSense already, and a store gate.
4. **Capacitor wrap of `tripoley-web`** - local-bundled shell, native turn
   notifications (#15) to clear the 4.2 bar.
5. **Native monetization** - StoreKit / Play Billing chip SKUs + receipt
   validation; unpark AdMob (#104) + UMP/ATT/SKAdNetwork wiring.
6. **Store setup + submission** - developer accounts, questionnaires (declare
   simulated gambling), assets, closed test (Google), App Review (Apple).

None of this blocks the current web MVP. It is the post-web-launch distribution
track.

---

## Sources

- [Apple App Store Review 2026: requirements and gates](https://lexogrine.com/blog/apple-app-store-review-requirements-2026)
- [iOS App Store submission checklist 2026](https://constantconcepts.ai/playbooks/mobile-app-development/ios-app-store-submission-checklist/)
- [App Store & Google Play requirements 2026](https://apptechies.com/blog/app-store-google-play-requirements)
- [App privacy policy requirements 2026 (Apple + Google)](https://dev.to/neemii-dev/app-privacy-policy-requirements-in-2026-apple-and-google-play-2kgd)
- [Google Play submission requirements / launch checklist](https://www.bombaysoftwares.com/blog/app-store-google-play-submission-requirements)
- [Publish an app to Google Play & App Store 2026](https://www.dotsquares.com/press-and-events/tech/how-to-publish-app-to-google-play-and-app-store)
- [Capacitor vs React Native 2026](https://capgo.app/blog/comparing-react-native-vs-capacitor/)
- [Convert a React app to a native app 2026](https://catdoes.com/blog/convert-react-app-to-native-app)
- [App Store Review Guidelines: webview wrappers](https://www.mobiloud.com/blog/app-store-review-guidelines-webview-wrapper/)
- [Guideline 4.2 minimum functionality (how to pass review 2026)](https://capgo.app/blog/how-to-pass-app-store-review-2026/)
- [Guideline 3.1.1 in-app purchase (2026)](https://autocto.dev/blog/fix-guideline-3-1-1-in-app-purchase)
- [Stripe vs in-app purchases in 2026](https://snappai.co/blog/stripe-vs-in-app-purchases-2026)
- [Example simulated-gambling app ratings (App Store)](https://apps.apple.com/us/app/virtual-deck-poker/id1527887997)
- [AdMob iOS privacy strategies (UMP + ATT + SKAdNetwork)](https://developers.google.com/admob/ios/privacy/strategies)
