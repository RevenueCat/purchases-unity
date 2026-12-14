## Checkpoints public beta

The Unity SDK now supports the public beta of Targeting by Checkpoint on iOS 15+ and Android. Use `RevenueCatUI.Checkpoints.Checkpoint` to mark a moment in your game, such as `tutorial_completed`.

From the RevenueCat dashboard, set rules for what each audience sees at that moment. You can show a RevenueCat Flow or paywall, return an Offering for a custom paywall, or let the player continue. You can change these rules without shipping a game update.

See the [Targeting by Checkpoint documentation](https://www.revenuecat.com/docs/tools/targeting/checkpoints) to get started.

## RevenueCat SDK
### 🐞 Bugfixes
* fix(checkpoints): follow experimental API convention ([`7c8fc97`](https://github.com/RevenueCat/purchases-unity/commit/7c8fc9740c955dad0a21a573389cf4c17bb217fb)) via Cesar de la Vega (@vegaro) ([RevenueCat/purchases-unity_internal#105](https://github.com/RevenueCat/purchases-unity_internal/pull/105))
### 📦 Dependency Updates
* \[AUTOMATIC BUMP\] Updates purchases-hybrid-common to 21.9.0 ([`6e46872`](https://github.com/RevenueCat/purchases-unity/commit/6e468724300fb428b9e7b5f43e2b7c12a5d81469)) via RevenueCat Git Bot (@RCGitBot) ([RevenueCat/purchases#96](https://github.com/RevenueCat/purchases/pull/96))
  * [Android 11.10.0](https://github.com/RevenueCat/purchases-android/releases/tag/11.10.0)
  * [Android 11.9.0](https://github.com/RevenueCat/purchases-android/releases/tag/11.9.0)
  * [Android 11.8.0](https://github.com/RevenueCat/purchases-android/releases/tag/11.8.0)
  * [iOS 5.110.0](https://github.com/RevenueCat/purchases-ios/releases/tag/5.110.0)
  * [iOS 5.109.0](https://github.com/RevenueCat/purchases-ios/releases/tag/5.109.0)
  * [iOS 5.108.1](https://github.com/RevenueCat/purchases-ios/releases/tag/5.108.1)
  * [iOS 5.108.0](https://github.com/RevenueCat/purchases-ios/releases/tag/5.108.0)
* \[RENOVATE\] Update dependency fastlane-plugin-revenuecat_internal to v0.7.0 ([`ce3b00d`](https://github.com/RevenueCat/purchases-unity/commit/ce3b00daff99ddcb70be307bbb4f05e1a0a657f6)) via RevenueCat Git Bot (@RCGitBot) ([RevenueCat/purchases-unity_internal#110](https://github.com/RevenueCat/purchases-unity_internal/pull/110))
* \[RENOVATE\] Update dependency revenuecat to v6.6.0 ([`5ff014e`](https://github.com/RevenueCat/purchases-unity/commit/5ff014e0654b18d39a2184c47c09e631dbba659f)) via RevenueCat Git Bot (@RCGitBot) ([RevenueCat/purchases-unity_internal#98](https://github.com/RevenueCat/purchases-unity_internal/pull/98))
* \[AUTOMATIC BUMP\] Updates purchases-hybrid-common to 21.7.1 ([`25e5406`](https://github.com/RevenueCat/purchases-unity/commit/25e54064d85d5bd777b1b8acf03690379ff0d576)) via RevenueCat Git Bot (@RCGitBot) ([RevenueCat/purchases-unity_internal#107](https://github.com/RevenueCat/purchases-unity_internal/pull/107))

### 🔄 Other Changes
* ci(unity): increase Android Maestro build CPU ([`d309609`](https://github.com/RevenueCat/purchases-unity/commit/d309609e2d47095242e62deab34f80fcab62e5e2)) via Cesar de la Vega (@vegaro) ([RevenueCat/purchases#100](https://github.com/RevenueCat/purchases/pull/100))
* ci(unity): develop, export and release unity from the monorepo ([`fccfd39`](https://github.com/RevenueCat/purchases-unity/commit/fccfd39a82e8174a1d4a50f084e85b087f589067)) via Álvaro Brey (@AlvaroBrey) ([RevenueCat/purchases#90](https://github.com/RevenueCat/purchases/pull/90))
* ci: link public commits and internal PRs in release notes ([`7ea2f0a`](https://github.com/RevenueCat/purchases-unity/commit/7ea2f0acda94cd2ac7dc5c05f3dc84216f3c38f1)) via Antonio Pallares (@ajpallares) ([RevenueCat/purchases-unity_internal#106](https://github.com/RevenueCat/purchases-unity_internal/pull/106))
