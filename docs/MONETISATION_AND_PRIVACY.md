# AREA 69 – Monetisation and Privacy

Status on 9 December 2026: **no live products are activated and nothing is published.** The repository contains the monetisation *rules* (simulation side) and the interface the host must implement. It contains no store SDK, no advert SDK, no consent SDK, no product configuration, no package id and no network code of any kind.

Code: `Assets/Area69/Core/Systems/Game.Monet.cs` (rules), `Core/Data/Meta.cs` (`MetaData.Products`, `MetaData.Themes`), `Core/Data/Balance.cs` (caps), `Assets/Area69/UI/Platform.cs` (`IPlatform`, the contract for store, adverts, consent, notifications and analytics; no implementation exists).

## 1. What is implemented

### Products (`MetaData.Products`)

Ten definitions. `priceHint` is display text only; real prices come from the store through `IPlatform.PriceOf`.

| id | Store id (placeholder) | Hint | Grants (entitlement ids) |
|---|---|---|---|
| `supporter` | `area69_supporter` | £5.99 | `noads`, `theme:executive`, `card:gold`, `slots:2`, `badge:supporter` |
| `theme_retro`, `theme_disco`, `theme_military`, `theme_nuclear`, `theme_corporate`, `theme_circus`, `theme_cyber` | `area69_theme_<name>` | £1.99 each | `theme:<name>` |
| `cos_labcoats` | `area69_cos_labcoats` | £0.99 | `outfits:labcoats` |
| `cos_specimen` | `area69_cos_specimen` | £0.99 | `accessories:specimen` |

All are one-off, non-consumable purchases. There are no consumables, currencies, subscriptions or bundles of resources.

What each entitlement does in code today:

| Entitlement | Effect in `Core` |
|---|---|
| `noads` | `NoAds` is true; `CanShowInterstitial()` always returns false |
| `theme:<id>` | `ThemeOwned` / `EquipTheme` allow the facility theme (nine themes; `default` is free) |
| `card:gold` | Only checked on revocation. Drawing the gold share card is presentation work |
| `slots:2`, `badge:supporter`, `outfits:labcoats`, `accessories:specimen` | Stored only. Nothing in `Core` reads them; the extra save slots, lanyard, outfits and accessories must be honoured by the UI |

### Purchase flow and idempotency

- `GrantProduct(productId)` is called by the host after the store confirms a purchase, and again for each owned product on "restore purchases". It adds only entitlements not already owned, so repeated calls change nothing. It returns true when something was added, logs a thank-you, plays DAVE's `shop_thanks` line and emits `save`.
- `RevokeProduct(productId)` handles refunds: removes the entitlements, re-equips the default theme if the current one is no longer owned, resets a gold card, emits `save`.
- `ProductOwned(productId)` is true when every grant is owned.
- Entitlements are mirrored in the save (`MonetState.owned`). The store remains the authority; see `SAVE_SYSTEM.md` on why the mirror is not secure.

### Rewarded adverts

Optional, player-initiated. `RewardedBlocker(kind, arg)` says why an offer is unavailable (or returns null); `RewardedDescription` gives the button text; `GrantRewarded(token, kind, arg)` pays out after the advert adapter reports a completed view.

| Kind | `arg` | Grants exactly | Extra limits |
|---|---|---|---|
| `trim` | job id | Cuts the job's remaining time by 25% plus 30 s, never more than 30 minutes | Once per job; not offered with under 60 s left |
| `double` | expedition id | Doubles food, water, scrap, materials, vouchers, ammo and medicine in an unclaimed expedition report. DNA, data, biomass, circuits, stock finds, specimens and items are untouched | Once per expedition |
| `crate` | none | Food 80, water 80, scrap 60, materials 40, each × (1 + 0.05 × survival day, day capped at 60) | Four-hour cooldown |
| `treat` | unit reference | Halves one unit's remaining recovery time | Unit must be injured |

Shared rules:

- At most `rewardedDailyCap` (8) per calendar day; `RewardedLeftToday()` reports the remainder.
- Not available during the tutorial.
- **Hardcore runs refuse every rewarded advert.**
- Idempotent: each grant carries a token from the adapter; a token already seen (the last 60 are kept) pays nothing, so a duplicated callback cannot pay twice.
- The first grant sets `records.assisted` on the save.
- No rewarded advert touches mutation, breeding, capture or loot rolls.

### Interstitial adverts

The UI may ask `CanShowInterstitial()` at natural breaks (after an expedition report or a battle summary) and must call `NoteInterstitialShown()` when one is displayed. It returns false when any of these holds:

- the Supporter Edition is owned;
- the tutorial is not finished;
- a battle is pending;
- the run is over;
- fewer than 3 sessions have been started (`interstitialMinSessions`);
- 4 have been shown today (`interstitialDailyCap`);
- fewer than 12 minutes of game clock have passed since the last (`interstitialCooldownMin`);
- total play time is under 10 minutes.

Note: Hardcore mode is not excluded from interstitials, only from rewarded adverts. No screen calls `CanShowInterstitial()` yet.

## 2. Fairness rules

These are encoded in the header of `Game.Monet.cs` and hold in the code as written:

1. **No paid random outcomes.** Nothing that can be bought or watched alters a genetic, breeding, capture or loot roll. There are no loot boxes, gacha pulls or paid re-rolls.
2. **No pay-to-win.** Purchases are cosmetic or remove adverts. None adds resources, speed, power or capacity to the simulation.
3. **Fully playable without adverts or purchases.** Every `IPlatform` advert and store call may return "unavailable"; the bot play-throughs in `ECONOMY_AND_BALANCE.md` use neither.
4. **Rewarded adverts are bounded** per day and per timer, and assisted saves are flagged.
5. **Hardcore records are comparable**: no advert rewards at all.
6. **No pressure selling**: notification text (`notify_*` lines) reports finished work only; there are no purchase prompts in notifications.

Honest caveats: rewarded adverts do give standard-mode players a modest time and resource advantage (that is their purpose), and the `assisted` flag is a local field that a player can edit.

## 3. Data practices

| Topic | Position in the code today |
|---|---|
| Accounts | None. No sign-in, no user id |
| Network | The repository contains no networking code. The game needs no connection |
| Save data | Local files only; never transmitted |
| Analytics | `Settings.analytics` defaults to **off**. `Session.Track` in the UI drops events unless the player has opted in, then forwards to `IPlatform.Track`, which is documented as anonymous and local-first and has no implementation. Nothing is collected or sent today |
| Notifications | Local only, planned by `PlannedNotifications`; per-channel switches and quiet hours in `Settings` |
| Adverts and store | Not integrated. Once an advert or billing SDK is added, **that SDK** will collect data (for example an advertising id) under its own terms; the privacy policy and data-safety form must then describe it |
| Children | No age gate exists. The content-rating and target-audience decisions are open (see checklist) |

Do not ship the statement "collects no data" unless it remains true after the SDKs are added.

## 4. External configuration checklist

**None of this is done.** Each item is the owner's responsibility before any release.

| # | Item | Status |
|---|---|---|
| 1 | Choose the Android package id (application id) and set it in Unity Player Settings | Not done; `ProjectSettings/` contains only `ProjectVersion.txt` |
| 2 | Create and safely back up the upload keystore; enrol in Play App Signing | Not done (`*.keystore`, `*.jks` are git-ignored; never commit them) |
| 3 | Create the app in Google Play Console | Not done |
| 4 | Create the ten in-app products with ids matching `ProductDef.storeId` (or change the ids in `Meta.cs`), set real prices | Not done; the ids in code are placeholders |
| 5 | Add a billing integration and implement `IPlatform.Purchase`, `RestorePurchases`, `PriceOf`; call `GrantProduct` / `RevokeProduct` | Not done |
| 6 | Open an advert network account; create real rewarded and interstitial unit ids; implement `ShowRewarded`, `ShowInterstitial`; generate a unique token per completed rewarded view | Not done; no unit ids exist in the repository |
| 7 | Add a consent flow (Google UMP or the network's equivalent) and implement `ShowPrivacyOptions` | Not done |
| 8 | Write and host a privacy policy; put its URL in the store listing and in the game | Not done; no URL exists |
| 9 | Complete the Play data-safety form to match the SDKs actually shipped | Not done |
| 10 | Complete the content-rating questionnaire and the target-audience declaration | Not done |
| 11 | Declare adverts in the store listing if adverts ship | Not done |
| 12 | Implement notification permission and scheduling (`RequestNotifications`, `ScheduleNotifications`) | Not done |
| 13 | Decide whether analytics ships at all; if so implement `Track` and document it | Not done |
| 14 | Add the Unity scenes, host components and IL2CPP `link.xml` that `Json.cs` refers to | Not done; `link.xml` does not exist |

Until items 4–7 are complete the store and advert calls must stay in sandbox or return "unavailable", as the `IPlatform` comments require.
