using System;
using System.Collections.Generic;

namespace Area69
{
    /// <summary>
    /// Monetisation RULES (not SDK code – the store and ad adapters live in the Unity host layer and
    /// call into this). The promises encoded here:
    ///   • nothing random is sold: no purchase or advert touches mutation, breeding or capture rolls;
    ///   • purchases are cosmetic or remove adverts; none adds power;
    ///   • rewarded adverts are optional, capped per day, capped per timer, and mark the save "assisted";
    ///   • Hardcore runs accept no advert rewards at all, so their records are comparable;
    ///   • interstitials never appear in the first sessions, during the tutorial, mid-battle, or more
    ///     often than the cooldown and daily cap allow; the Supporter Edition removes them for good.
    /// </summary>
    public sealed partial class Game
    {
        public bool Owns(string entitlement) { return S.monet.owned.Contains(entitlement); }

        public bool NoAds { get { return Owns("noads"); } }

        /// <summary>Called by the store adapter once a purchase has been verified, and again on "restore purchases". Idempotent.</summary>
        public bool GrantProduct(string productId)
        {
            var p = MetaData.Product(productId);
            if (p == null) return false;
            bool added = false;
            for (int i = 0; i < p.grants.Length; i++)
                if (!S.monet.owned.Contains(p.grants[i])) { S.monet.owned.Add(p.grants[i]); added = true; }
            if (added)
            {
                AddLog("good", "Thank you for supporting AREA 69: " + p.name + ".");
                Dave("shop_thanks");
                Emit("save", "purchase");
            }
            return added;
        }

        /// <summary>Called if the store reports a refund or revocation.</summary>
        public void RevokeProduct(string productId)
        {
            var p = MetaData.Product(productId);
            if (p == null) return;
            for (int i = 0; i < p.grants.Length; i++) S.monet.owned.Remove(p.grants[i]);
            if (!ThemeOwned(S.monet.equippedTheme)) EquipTheme("default");
            if (S.monet.equippedCard == "gold" && !Owns("card:gold")) S.monet.equippedCard = "default";
            Emit("save", "purchase");
        }

        public bool ProductOwned(string productId)
        {
            var p = MetaData.Product(productId);
            if (p == null || p.grants.Length == 0) return false;
            for (int i = 0; i < p.grants.Length; i++) if (!Owns(p.grants[i])) return false;
            return true;
        }

        // ------------------------------------------------------------------ themes

        public bool ThemeOwned(string themeId)
        {
            var t = MetaData.Theme(themeId);
            return t.product == "" || Owns("theme:" + t.id);
        }

        public bool EquipTheme(string themeId)
        {
            var t = MetaData.Theme(themeId);
            if (!ThemeOwned(t.id)) return false;
            S.monet.equippedTheme = t.id;
            S.facility.theme = t.id;
            Emit("theme", t.id);
            return true;
        }

        // ------------------------------------------------------------------ sessions & interstitials

        /// <summary>Called by the host when the app is opened (or resumed after a long pause).</summary>
        public void BeginSession()
        {
            S.monet.sessions++;
            AddStat("sessions");
        }

        /// <summary>
        /// Asked by the UI at natural break points only (closing an expedition report, finishing a
        /// battle summary). Returns true when an interstitial is allowed right now.
        /// </summary>
        public bool CanShowInterstitial()
        {
            if (NoAds || !TutorialDone || S.battle != null || S.runOver) return false;
            if (S.monet.sessions < B.interstitialMinSessions) return false;
            if (S.monet.interstitialsToday >= B.interstitialDailyCap) return false;
            if (S.monet.lastInterstitialAt > 0 && S.clock - S.monet.lastInterstitialAt < (long)(B.interstitialCooldownMin * 60000)) return false;
            if (S.playedMs < 10 * 60000L) return false;
            return true;
        }

        public void NoteInterstitialShown()
        {
            S.monet.lastInterstitialAt = S.clock;
            S.monet.interstitialsToday++;
            AddStat("ads.interstitial");
        }

        // ------------------------------------------------------------------ rewarded adverts

        /// <summary>Chooses the share-card style. False when <see cref="CardBlocker"/> objects.</summary>
        public bool EquipCard(string cardId)
        {
            if (CardBlocker(cardId) != null) return false;
            S.monet.equippedCard = cardId;
            Touch();
            Emit("save", "card");
            return true;
        }

        /// <summary>Why a rewarded offer is unavailable, or null. kinds: trim (job id) | double (expedition id) | crate | treat (unit ref).</summary>
        public string RewardedBlocker(string kind, string arg)
        {
            if (Hardcore) return "Hardcore runs don't accept advert rewards.";
            if (!TutorialDone) return "Not yet.";
            if (S.monet.rewardedToday >= B.rewardedDailyCap) return "That's enough adverts for one day. Even DAVE thinks so.";
            switch (kind)
            {
                case "trim":
                {
                    var j = JobById(ParseInt(arg));
                    if (j == null || j.done) return "Nothing to speed up.";
                    if (j.adBoosted) return "Already sped up once.";
                    if (j.end - S.clock < 60000) return "It's nearly done anyway.";
                    return null;
                }
                case "double":
                {
                    var e = ExpeditionById(ParseInt(arg));
                    if (e == null || e.state != "back" || e.report == null || e.report.claimed) return "Nothing to double.";
                    if (e.doubled) return "Already doubled.";
                    return null;
                }
                case "crate": return OnCooldown("adcrate") ? "The next supply drop is in " + Fmt.Time(CooldownLeft("adcrate")) + "." : null;
                case "treat":
                    if (!UnitExists(arg) || UnitInjuredUntil(arg) <= S.clock) return "Nobody needs patching up.";
                    return null;
                default: return "Unknown offer.";
            }
        }

        /// <summary>What the offer would give, for the confirmation button.</summary>
        public string RewardedDescription(string kind, string arg)
        {
            switch (kind)
            {
                case "trim":
                {
                    var j = JobById(ParseInt(arg));
                    if (j == null) return "";
                    double remaining = (j.end - S.clock) / 1000.0;
                    double cut = Math.Min(Math.Min(remaining * B.adSkipFraction + 30, B.adSkipMaxMin * 60), remaining);
                    return "Watch an advert to knock " + Fmt.Time(cut) + " off this timer.";
                }
                case "double": return "Watch an advert to double the basic resources from this expedition. Specimens, DNA and items are unaffected.";
                case "crate": return "Watch an advert for a supply drop of food, water and building materials.";
                case "treat": return "Watch an advert to halve this recovery time.";
                default: return "";
            }
        }

        /// <summary>
        /// Called by the advert adapter when a rewarded view has genuinely completed. The token makes the
        /// grant idempotent, so a duplicated callback can never pay out twice.
        /// </summary>
        public bool GrantRewarded(string token, string kind, string arg)
        {
            if (string.IsNullOrEmpty(token) || S.monet.grantedTokens.Contains(token)) return false;
            if (RewardedBlocker(kind, arg) != null) return false;
            S.monet.grantedTokens.Add(token);
            if (S.monet.grantedTokens.Count > 60) S.monet.grantedTokens.RemoveAt(0);
            S.monet.rewardedToday++;
            S.records.assisted = true;
            AddStat("ads.rewarded");
            switch (kind)
            {
                case "trim":
                {
                    double cut = TrimJob(JobById(ParseInt(arg)));
                    Toast("Timer reduced by " + Fmt.Time(cut) + ".", "good");
                    break;
                }
                case "double":
                {
                    var e = ExpeditionById(ParseInt(arg));
                    string[] basics = { "food", "water", "scrap", "materials", "vouchers", "ammo", "medicine" };
                    for (int i = 0; i < basics.Length; i++) { double v; if (e.report.loot.TryGetValue(basics[i], out v)) e.report.loot[basics[i]] = v * 2; }
                    e.doubled = true;
                    Toast("Basic resources doubled.", "good");
                    break;
                }
                case "crate":
                {
                    double scale = 1.0 + 0.05 * Math.Min(60, S.day.survivalDay);
                    Gain("food", Math.Round(80 * scale), true); Gain("water", Math.Round(80 * scale), true);
                    Gain("scrap", Math.Round(60 * scale), true); Gain("materials", Math.Round(40 * scale), true);
                    S.cooldowns["adcrate"] = S.clock + 4 * 3600000L;
                    Toast("Supply drop received.", "good");
                    break;
                }
                case "treat":
                {
                    long until = UnitInjuredUntil(arg);
                    long half = S.clock + (until - S.clock) / 2;
                    var h = HumanRef(arg); var a = AlienRef(arg); var r = RobotRef(arg);
                    if (h != null) h.injuredUntil = half; else if (a != null) a.injuredUntil = half; else if (r != null) r.injuredUntil = half;
                    Toast("Recovery time halved.", "good");
                    break;
                }
            }
            Dave("ad_thanks");
            Sfx("collect_big");
            Emit("save", "rewarded");
            return true;
        }

        public int RewardedLeftToday() { return Hardcore ? 0 : Math.Max(0, B.rewardedDailyCap - S.monet.rewardedToday); }
    }
}
