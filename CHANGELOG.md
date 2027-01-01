# Changelog

## [0.4.0](https://github.com/Fleerless/Tripoley/compare/v0.3.1...v0.4.0) (2027-01-01)


### Features

* add server-side product analytics via PostHog ([#98](https://github.com/Fleerless/Tripoley/issues/98)) ([c34fbe1](https://github.com/Fleerless/Tripoley/commit/c34fbe1cf41be89544c123dfe98e46df8221d5d5)), closes [#95](https://github.com/Fleerless/Tripoley/issues/95)
* chip rewards for achievements, credited on unlock ([#178](https://github.com/Fleerless/Tripoley/issues/178)) ([e209b66](https://github.com/Fleerless/Tripoley/commit/e209b66a54c9c77aca3c963521032e9bbffdad9c))
* Sign in with Apple and in-app account deletion ([#169](https://github.com/Fleerless/Tripoley/issues/169)) ([06f0788](https://github.com/Fleerless/Tripoley/commit/06f0788214f2a82dd42c20dc42cd29f104528476)), closes [#161](https://github.com/Fleerless/Tripoley/issues/161)
* **web:** add a public privacy policy page ([#180](https://github.com/Fleerless/Tripoley/issues/180)) ([b475a3c](https://github.com/Fleerless/Tripoley/commit/b475a3c131c2967847bf3728c55e89196aa9f4f1))
* **web:** wrap the web app as a native app with Capacitor ([#173](https://github.com/Fleerless/Tripoley/issues/173)) ([c475b6c](https://github.com/Fleerless/Tripoley/commit/c475b6cff040ac9665faeecddf6f565b954da278))


### Bug Fixes

* **api:** fan out per-room sweeper broadcasts ([#194](https://github.com/Fleerless/Tripoley/issues/194)) ([e5053a0](https://github.com/Fleerless/Tripoley/commit/e5053a05c2e5352b739f6f76f4036413c670aa76))
* **billing:** gate chip seat top-up on the idempotency insert ([#191](https://github.com/Fleerless/Tripoley/issues/191)) ([2a63114](https://github.com/Fleerless/Tripoley/commit/2a63114303c931e22f5dbee37c42a0b6abba4216))
* bot strength slider thumb reaches both ends (refs [#148](https://github.com/Fleerless/Tripoley/issues/148)) ([#149](https://github.com/Fleerless/Tripoley/issues/149)) ([d9d5229](https://github.com/Fleerless/Tripoley/commit/d9d5229a38887ee0aac8dbc2882548d1f138f794))
* **web:** drop out-of-order game-state broadcasts ([#193](https://github.com/Fleerless/Tripoley/issues/193)) ([59dbb22](https://github.com/Fleerless/Tripoley/commit/59dbb22f16c3ce1ccf153c01195374d37b938b15))
* **web:** make the poker raise amount usable on mobile ([#176](https://github.com/Fleerless/Tripoley/issues/176)) ([61805a1](https://github.com/Fleerless/Tripoley/commit/61805a1b068df7418c7fac04021dabd6107fcb2e))

## [0.3.1](https://github.com/Fleerless/Tripoley/compare/v0.3.0...v0.3.1) (2026-12-26)


### Features

* **web:** make the game tablet-compatible with an 8-seat mat ([#140](https://github.com/Fleerless/Tripoley/issues/140)) ([e7f67f3](https://github.com/Fleerless/Tripoley/commit/e7f67f341572994a8df58fc8370c7dbb408a4161))


### Bug Fixes

* refund chips on ante-gate timeout instead of forfeiting ([#136](https://github.com/Fleerless/Tripoley/issues/136)) ([8913208](https://github.com/Fleerless/Tripoley/commit/891320867ef5dc0726b425944071aa68fffc4ac2))
* **web:** tidy landing header layout for mobile and tablet ([#138](https://github.com/Fleerless/Tripoley/issues/138)) ([8467b73](https://github.com/Fleerless/Tripoley/commit/8467b73e4ea369b8b2bc0385ef1f255ba9e6bdf4)), closes [#135](https://github.com/Fleerless/Tripoley/issues/135)


### Miscellaneous Chores

* release 0.3.1 ([#146](https://github.com/Fleerless/Tripoley/issues/146)) ([d1635b2](https://github.com/Fleerless/Tripoley/commit/d1635b22bc381e4ccae45bc2442d27c84a71cc43)), closes [#143](https://github.com/Fleerless/Tripoley/issues/143)

## [0.3.0](https://github.com/Fleerless/Tripoley/compare/v0.2.0...v0.3.0) (2026-12-25)


### Features

* add an ante button before each deal ([#91](https://github.com/Fleerless/Tripoley/issues/91)) ([a540ca3](https://github.com/Fleerless/Tripoley/commit/a540ca3c9a3fb98f5109078d863228088be1e593)), closes [#88](https://github.com/Fleerless/Tripoley/issues/88)
* add player profile page with stats and achievements ([#105](https://github.com/Fleerless/Tripoley/issues/105)) ([66f3f97](https://github.com/Fleerless/Tripoley/commit/66f3f975ff88f8e883bf0f9216f8f14bb9124819)), closes [#89](https://github.com/Fleerless/Tripoley/issues/89)
* bring-all-chips buy-in and per-room stakes ([#92](https://github.com/Fleerless/Tripoley/issues/92)) ([c2a6a26](https://github.com/Fleerless/Tripoley/commit/c2a6a26a1f45488c5c9528c8e4fed36783320801))
* **web:** ad slots with house fallback behind an ad service adapter ([#102](https://github.com/Fleerless/Tripoley/issues/102)) ([f0efffc](https://github.com/Fleerless/Tripoley/commit/f0efffcefac15362a79c4fcf0981559f93819a17))
* **web:** add public how-to-play page ([#103](https://github.com/Fleerless/Tripoley/issues/103)) ([b6d0443](https://github.com/Fleerless/Tripoley/commit/b6d0443d2fb67b513a790c18e8a1a1cc037bb08b))
* **web:** rework how selected cards are displayed ([#112](https://github.com/Fleerless/Tripoley/issues/112)) ([#115](https://github.com/Fleerless/Tripoley/issues/115)) ([318934a](https://github.com/Fleerless/Tripoley/commit/318934abc416095a026977fd8b717590bf365d6f))


### Bug Fixes

* **ci:** strip em dashes from the README draft instead of failing ([#123](https://github.com/Fleerless/Tripoley/issues/123)) ([a5de66d](https://github.com/Fleerless/Tripoley/commit/a5de66d3409bc06e53e30da7abeae83d5ea0f537)), closes [#9](https://github.com/Fleerless/Tripoley/issues/9)
* **ci:** use Anthropic's required OIDC audience and protect the screenshot commit ([#122](https://github.com/Fleerless/Tripoley/issues/122)) ([05d587f](https://github.com/Fleerless/Tripoley/commit/05d587fa61c5965bfa601187d7db7080cdd94142)), closes [#9](https://github.com/Fleerless/Tripoley/issues/9)
* **web:** center the Michigan round summary popup ([#126](https://github.com/Fleerless/Tripoley/issues/126)) ([1156c1f](https://github.com/Fleerless/Tripoley/commit/1156c1f2aed5dd5a7d6d4e4761b8a387f2194cbe)), closes [#125](https://github.com/Fleerless/Tripoley/issues/125)
* **web:** mobile logo overlap and iOS input zoom ([#114](https://github.com/Fleerless/Tripoley/issues/114)) ([6299d6b](https://github.com/Fleerless/Tripoley/commit/6299d6b7621cf831668a92e59ea2c06af940fbbd))

## [0.2.0](https://github.com/Fleerless/Tripoley/compare/v0.1.6...v0.2.0) (2026-12-16)


### Features

* add link-preview thumbnail and card favicon ([#85](https://github.com/Fleerless/Tripoley/issues/85)) ([76c4c93](https://github.com/Fleerless/Tripoley/commit/76c4c93943a95eb7b136a2e1911d717a53470af4)), closes [#81](https://github.com/Fleerless/Tripoley/issues/81)
* add persistent accounts, Google sign-in, and chip wallet ([#78](https://github.com/Fleerless/Tripoley/issues/78)) ([944b5ec](https://github.com/Fleerless/Tripoley/commit/944b5ec26f1c7ee2f23bb83b2cea04b3541c804c))
* notify and highlight the player whose turn it is ([#76](https://github.com/Fleerless/Tripoley/issues/76)) ([4963104](https://github.com/Fleerless/Tripoley/commit/4963104d1ab278405dda9c1da6c7f8bea4de3a16))


### Bug Fixes

* fit the mobile game screen to the viewport ([#83](https://github.com/Fleerless/Tripoley/issues/83)) ([934550a](https://github.com/Fleerless/Tripoley/commit/934550a71a18a3dd41e85bc595419a45affd9b34)), closes [#80](https://github.com/Fleerless/Tripoley/issues/80)
* show the turn banner only during the Michigan round ([#84](https://github.com/Fleerless/Tripoley/issues/84)) ([d825c9e](https://github.com/Fleerless/Tripoley/commit/d825c9e653f76136bb20fadb2f8f8a145b5fad28)), closes [#79](https://github.com/Fleerless/Tripoley/issues/79)
* stop the turn banner from covering the top opponent's card ([#82](https://github.com/Fleerless/Tripoley/issues/82)) ([5bc599c](https://github.com/Fleerless/Tripoley/commit/5bc599c00b0064f7c6a5fddcb1bd053432b0c8af)), closes [#79](https://github.com/Fleerless/Tripoley/issues/79)


### Miscellaneous Chores

* release 0.2.0 ([97dd8c0](https://github.com/Fleerless/Tripoley/commit/97dd8c07f8ae7956dd57242b411671ed3f9e05f1))

## [0.1.6](https://github.com/Fleerless/Tripoley/compare/v0.1.5...v0.1.6) (2026-12-09)


### Features

* rework bot poker betting around a skill-scaled commitment budget ([6228ece](https://github.com/Fleerless/Tripoley/commit/6228ecef680ead50130dccf98e8496f26bc7feb1))
* rework bot poker betting around a skill-scaled commitment budget ([3934c91](https://github.com/Fleerless/Tripoley/commit/3934c916972add1991e19673b323227335faad88))

## [0.1.5](https://github.com/Fleerless/Tripoley/compare/v0.1.4...v0.1.5) (2026-12-07)


### Features

* add a leave room button to the lobby ([feedb14](https://github.com/Fleerless/Tripoley/commit/feedb145757786e7e04acd6619c2130109c54c3d))
* add a simple bot opponent ([5e2be65](https://github.com/Fleerless/Tripoley/commit/5e2be656352584d28836315f3599c3fa968a22d2))
* disable the add-bot button at the player cap ([aab1b96](https://github.com/Fleerless/Tripoley/commit/aab1b96ca3da11440b2f1edc61c62809307b3653))
* label and group the poker showdown hands ([145259f](https://github.com/Fleerless/Tripoley/commit/145259fb313a2fb4800386eb336c68de183c5252))
* make bot poker betting strength-aware and tunable ([50e4dae](https://github.com/Fleerless/Tripoley/commit/50e4dae4ba97dfd5c707480179a47b2e04f9423b))
* server-paced deal transition with animation and shuffle sound ([cf8dbea](https://github.com/Fleerless/Tripoley/commit/cf8dbead664c50c63f59cbac8aa94fc4e2bf9824))
* server-paced deal transition with animation and shuffle sound ([57ebf97](https://github.com/Fleerless/Tripoley/commit/57ebf9774bb66d2ff9bda0683ca6df5ea55c9cd3))
* strength-aware, tunable bot poker betting ([e35a915](https://github.com/Fleerless/Tripoley/commit/e35a915b1d5117a9def5380d304fd440807f6182))


### Bug Fixes

* reject non-finite bot aggression and clarify call branch ([7261e1f](https://github.com/Fleerless/Tripoley/commit/7261e1f02f9e79f8dc1e02612d764b3f213b63e6))

## [0.1.4](https://github.com/Fleerless/Tripoley/compare/v0.1.3...v0.1.4) (2026-12-04)


### Features

* add Hearts pay-card phase (engine, API, reveal UI) ([1d7a889](https://github.com/Fleerless/Tripoley/commit/1d7a889774e63fd3d50dc568b84cefd3fa0e465c))
* add Hearts phase ([0c7c091](https://github.com/Fleerless/Tripoley/commit/0c7c091f020707de8a6b2e324fbcebdb6d4ddf02))
* add leave game button with server-authoritative abandon ([feb1361](https://github.com/Fleerless/Tripoley/commit/feb13615507785060ea4c6156b3daaad18c1ca36))
* add leave game button with server-authoritative abandon ([765a5bb](https://github.com/Fleerless/Tripoley/commit/765a5bb372df75f80eb19477b2120c8281fa3cd5)), closes [#43](https://github.com/Fleerless/Tripoley/issues/43)
* add Poker phase (engine, API, SignalR, React UI) ([511c7f4](https://github.com/Fleerless/Tripoley/commit/511c7f4aeeeed3b48c23c24cc0de5a016fc3aa41))
* add Poker phase (engine, API, SignalR, React UI) ([cd2d999](https://github.com/Fleerless/Tripoley/commit/cd2d9997dac4a1fdcdbcfe0b39ce38e297f3cf4b))

## [0.1.3](https://github.com/Fleerless/Tripoley/compare/v0.1.2...v0.1.3) (2026-11-19)


### Features

* **api,web:** reconnect player sessions ([#44](https://github.com/Fleerless/Tripoley/pull/44)) ([bdf173c](https://github.com/Fleerless/Tripoley/commit/bdf173cb8a5b89b96a3b9991734e12b9662b5998))
* **Lobby:** lobby is now mobile friendly with connection status ([#40](https://github.com/Fleerless/Tripoley/pull/40)) ([e88cb5d](https://github.com/Fleerless/Tripoley/commit/e88cb5d187e66521e70dc1ebf0021ca29a2ee448))

## [0.1.2](https://github.com/Fleerless/Tripoley/compare/v0.1.1...v0.1.2) (2026-11-11)


### Features

* **web:** add responsive mobile layout for the game table ([f85d34e](https://github.com/Fleerless/Tripoley/commit/f85d34ea1926199dc23616d98a431463f61e922b))


### Bug Fixes

* **web:** add top spacing so the top seat clears the Tripoley title ([2082d85](https://github.com/Fleerless/Tripoley/commit/2082d85011dd2e1bc3108ad763329e6e77ac11a7))

## [0.1.1](https://github.com/Fleerless/Tripoley/compare/v0.1.0...v0.1.1) (2026-11-10)


### Features

* **api:** report deployed version at /version ([5e4f868](https://github.com/Fleerless/Tripoley/commit/5e4f8684b3b7ab6723fb01319b310ccd78a3bf09))
* **web:** show app version in the status bar ([75e9fb4](https://github.com/Fleerless/Tripoley/commit/75e9fb4d61434c4ee03b320d31fc577ae3b57d5f))
