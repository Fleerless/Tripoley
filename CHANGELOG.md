# Changelog

## [0.2.0](https://github.com/Fleerless/Tripoley/compare/v0.3.0...v0.2.0) (2026-12-25)


### Features

* add a leave room button to the lobby ([feedb14](https://github.com/Fleerless/Tripoley/commit/feedb145757786e7e04acd6619c2130109c54c3d))
* add a simple bot opponent ([5e2be65](https://github.com/Fleerless/Tripoley/commit/5e2be656352584d28836315f3599c3fa968a22d2))
* add an ante button before each deal ([#91](https://github.com/Fleerless/Tripoley/issues/91)) ([a540ca3](https://github.com/Fleerless/Tripoley/commit/a540ca3c9a3fb98f5109078d863228088be1e593)), closes [#88](https://github.com/Fleerless/Tripoley/issues/88)
* add CI and engine test validation ([c5eb0cb](https://github.com/Fleerless/Tripoley/commit/c5eb0cb573027783ebfab21c3bdcbc32fde6cb15))
* add Hearts pay-card phase (engine, API, reveal UI) ([1d7a889](https://github.com/Fleerless/Tripoley/commit/1d7a889774e63fd3d50dc568b84cefd3fa0e465c))
* add Hearts phase ([0c7c091](https://github.com/Fleerless/Tripoley/commit/0c7c091f020707de8a6b2e324fbcebdb6d4ddf02))
* add leave game button with server-authoritative abandon ([feb1361](https://github.com/Fleerless/Tripoley/commit/feb13615507785060ea4c6156b3daaad18c1ca36))
* add leave game button with server-authoritative abandon ([765a5bb](https://github.com/Fleerless/Tripoley/commit/765a5bb372df75f80eb19477b2120c8281fa3cd5)), closes [#43](https://github.com/Fleerless/Tripoley/issues/43)
* add link-preview thumbnail and card favicon ([#85](https://github.com/Fleerless/Tripoley/issues/85)) ([76c4c93](https://github.com/Fleerless/Tripoley/commit/76c4c93943a95eb7b136a2e1911d717a53470af4)), closes [#81](https://github.com/Fleerless/Tripoley/issues/81)
* add persistent accounts, Google sign-in, and chip wallet ([#78](https://github.com/Fleerless/Tripoley/issues/78)) ([944b5ec](https://github.com/Fleerless/Tripoley/commit/944b5ec26f1c7ee2f23bb83b2cea04b3541c804c))
* add player profile page with stats and achievements ([#105](https://github.com/Fleerless/Tripoley/issues/105)) ([66f3f97](https://github.com/Fleerless/Tripoley/commit/66f3f975ff88f8e883bf0f9216f8f14bb9124819)), closes [#89](https://github.com/Fleerless/Tripoley/issues/89)
* add Poker phase (engine, API, SignalR, React UI) ([511c7f4](https://github.com/Fleerless/Tripoley/commit/511c7f4aeeeed3b48c23c24cc0de5a016fc3aa41))
* add Poker phase (engine, API, SignalR, React UI) ([cd2d999](https://github.com/Fleerless/Tripoley/commit/cd2d9997dac4a1fdcdbcfe0b39ce38e297f3cf4b))
* **api,web:** reconnect player sessions ([#42](https://github.com/Fleerless/Tripoley/issues/42)) ([4a4925c](https://github.com/Fleerless/Tripoley/commit/4a4925cf81405556c271814b825240c601d9ca44))
* **api,web:** reconnect player sessions ([#42](https://github.com/Fleerless/Tripoley/issues/42)) ([bdf173c](https://github.com/Fleerless/Tripoley/commit/bdf173cb8a5b89b96a3b9991734e12b9662b5998))
* **api:** complete SignalR gameplay hub, room play, and hidden-hand projection ([7f51775](https://github.com/Fleerless/Tripoley/commit/7f517752f0566cb07e3231da17a5873b2b832c35))
* **api:** report deployed version at /version ([5e4f868](https://github.com/Fleerless/Tripoley/commit/5e4f8684b3b7ab6723fb01319b310ccd78a3bf09))
* **api:** room registry and room lifecycle/gameplay ([4a5bedd](https://github.com/Fleerless/Tripoley/commit/4a5bedd3e66e984c0503af2afd8c71106a438081))
* **api:** scaffold room-based SignalR game API ([6b195e8](https://github.com/Fleerless/Tripoley/commit/6b195e877cf9ab4a6488fb627342764a3b66b963))
* **api:** SignalR GameHub for lobby and play ([84e8bd6](https://github.com/Fleerless/Tripoley/commit/84e8bd671a0203108d05bc8e4e7ac3519caa10e2))
* **api:** wire contracts and hidden-hand projection ([520b11b](https://github.com/Fleerless/Tripoley/commit/520b11b5b5e34d72b5e24fc33507608d95dbbb68))
* bring-all-chips buy-in and per-room stakes ([#92](https://github.com/Fleerless/Tripoley/issues/92)) ([c2a6a26](https://github.com/Fleerless/Tripoley/commit/c2a6a26a1f45488c5c9528c8e4fed36783320801))
* **Deal:** refactored Deal.cs to factory pattern ([79980ca](https://github.com/Fleerless/Tripoley/commit/79980cabbadd2b988e43ab17c28b407e5cd0160d))
* disable the add-bot button at the player cap ([aab1b96](https://github.com/Fleerless/Tripoley/commit/aab1b96ca3da11440b2f1edc61c62809307b3653))
* **Game, ChipPools:** settle Michigan rounds and rotate the dealer ([7aaaf30](https://github.com/Fleerless/Tripoley/commit/7aaaf30bf006c1631c0fbb7ad61b0171453d3c73))
* **Game, Player:** add Player and Game with ante flow, deal cards to Seats ([246af63](https://github.com/Fleerless/Tripoley/commit/246af63923e4235ee9d835cf2bf4bd102561aa18))
* label and group the poker showdown hands ([145259f](https://github.com/Fleerless/Tripoley/commit/145259fb313a2fb4800386eb336c68de183c5252))
* **Lobby:** lobby is now mobile friendly with connection status ([977d9f8](https://github.com/Fleerless/Tripoley/commit/977d9f82a21240df5fd00c2c06429ab3f00a2023))
* **Lobby:** lobby is now mobile friendly with connection status ([e88cb5d](https://github.com/Fleerless/Tripoley/commit/e88cb5d187e66521e70dc1ebf0021ca29a2ee448))
* make bot poker betting strength-aware and tunable ([50e4dae](https://github.com/Fleerless/Tripoley/commit/50e4dae4ba97dfd5c707480179a47b2e04f9423b))
* **MichiganRound:** added game state logic and tests ([5ce5c9a](https://github.com/Fleerless/Tripoley/commit/5ce5c9adebd049ce61f534846b22643efd061541))
* **MichiganRound:** code improvements and refactoring for SOLID principles ([babee95](https://github.com/Fleerless/Tripoley/commit/babee953e4a30b64c63429f1be0873bbd6888778))
* notify and highlight the player whose turn it is ([#76](https://github.com/Fleerless/Tripoley/issues/76)) ([4963104](https://github.com/Fleerless/Tripoley/commit/4963104d1ab278405dda9c1da6c7f8bea4de3a16))
* rework bot poker betting around a skill-scaled commitment budget ([6228ece](https://github.com/Fleerless/Tripoley/commit/6228ecef680ead50130dccf98e8496f26bc7feb1))
* rework bot poker betting around a skill-scaled commitment budget ([3934c91](https://github.com/Fleerless/Tripoley/commit/3934c916972add1991e19673b323227335faad88))
* **RunEngine:** added RunEngine methods, improved test coverage, added coverage GH action ([04bb6cf](https://github.com/Fleerless/Tripoley/commit/04bb6cfecb13fb3c871ab2cf6e3ae858fe663604))
* **RunEngine:** changed game rules to full conventional Tripoley and improved GH actions ([e8b9584](https://github.com/Fleerless/Tripoley/commit/e8b958432961c342dae25a7256d9c315db010e9e))
* server-paced deal transition with animation and shuffle sound ([cf8dbea](https://github.com/Fleerless/Tripoley/commit/cf8dbead664c50c63f59cbac8aa94fc4e2bf9824))
* server-paced deal transition with animation and shuffle sound ([57ebf97](https://github.com/Fleerless/Tripoley/commit/57ebf9774bb66d2ff9bda0683ca6df5ea55c9cd3))
* strength-aware, tunable bot poker betting ([e35a915](https://github.com/Fleerless/Tripoley/commit/e35a915b1d5117a9def5380d304fd440807f6182))
* **web:** ad slots with house fallback behind an ad service adapter ([#102](https://github.com/Fleerless/Tripoley/issues/102)) ([f0efffc](https://github.com/Fleerless/Tripoley/commit/f0efffcefac15362a79c4fcf0981559f93819a17))
* **web:** add public how-to-play page ([#103](https://github.com/Fleerless/Tripoley/issues/103)) ([b6d0443](https://github.com/Fleerless/Tripoley/commit/b6d0443d2fb67b513a790c18e8a1a1cc037bb08b))
* **web:** add React + Vite SignalR client ([34ee9e3](https://github.com/Fleerless/Tripoley/commit/34ee9e397a34bcaaff2cead190b05c4d5f0437f7))
* **web:** add responsive mobile layout for the game table ([f85d34e](https://github.com/Fleerless/Tripoley/commit/f85d34ea1926199dc23616d98a431463f61e922b))
* **web:** rework how selected cards are displayed ([#112](https://github.com/Fleerless/Tripoley/issues/112)) ([#115](https://github.com/Fleerless/Tripoley/issues/115)) ([318934a](https://github.com/Fleerless/Tripoley/commit/318934abc416095a026977fd8b717590bf365d6f))
* **web:** show app version in the status bar ([75e9fb4](https://github.com/Fleerless/Tripoley/commit/75e9fb4d61434c4ee03b320d31fc577ae3b57d5f))


### Bug Fixes

* **ci:** strip em dashes from the README draft instead of failing ([#123](https://github.com/Fleerless/Tripoley/issues/123)) ([5f066b3](https://github.com/Fleerless/Tripoley/commit/5f066b3a5616c2c919dfc0abb89e3757b5d9aacc)), closes [#9](https://github.com/Fleerless/Tripoley/issues/9)
* **ci:** use Anthropic's required OIDC audience and protect the screenshot commit ([#122](https://github.com/Fleerless/Tripoley/issues/122)) ([a19769b](https://github.com/Fleerless/Tripoley/commit/a19769bc88f6f00261ef2ec100dc785223c0e06f)), closes [#9](https://github.com/Fleerless/Tripoley/issues/9)
* fit the mobile game screen to the viewport ([#83](https://github.com/Fleerless/Tripoley/issues/83)) ([934550a](https://github.com/Fleerless/Tripoley/commit/934550a71a18a3dd41e85bc595419a45affd9b34)), closes [#80](https://github.com/Fleerless/Tripoley/issues/80)
* reject non-finite bot aggression and clarify call branch ([7261e1f](https://github.com/Fleerless/Tripoley/commit/7261e1f02f9e79f8dc1e02612d764b3f213b63e6))
* show the turn banner only during the Michigan round ([#84](https://github.com/Fleerless/Tripoley/issues/84)) ([d825c9e](https://github.com/Fleerless/Tripoley/commit/d825c9e653f76136bb20fadb2f8f8a145b5fad28)), closes [#79](https://github.com/Fleerless/Tripoley/issues/79)
* stop the turn banner from covering the top opponent's card ([#82](https://github.com/Fleerless/Tripoley/issues/82)) ([5bc599c](https://github.com/Fleerless/Tripoley/commit/5bc599c00b0064f7c6a5fddcb1bd053432b0c8af)), closes [#79](https://github.com/Fleerless/Tripoley/issues/79)
* **web:** add top spacing so the top seat clears the Tripoley title ([2082d85](https://github.com/Fleerless/Tripoley/commit/2082d85011dd2e1bc3108ad763329e6e77ac11a7))
* **web:** center the Michigan round summary popup ([#126](https://github.com/Fleerless/Tripoley/issues/126)) ([abf65f3](https://github.com/Fleerless/Tripoley/commit/abf65f35cbd2b80d95cb53abceb17bae50c62312)), closes [#125](https://github.com/Fleerless/Tripoley/issues/125)
* **web:** mobile logo overlap and iOS input zoom ([#114](https://github.com/Fleerless/Tripoley/issues/114)) ([6299d6b](https://github.com/Fleerless/Tripoley/commit/6299d6b7621cf831668a92e59ea2c06af940fbbd))


### Miscellaneous Chores

* release 0.2.0 ([97dd8c0](https://github.com/Fleerless/Tripoley/commit/97dd8c07f8ae7956dd57242b411671ed3f9e05f1))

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
