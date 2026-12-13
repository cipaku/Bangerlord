using System;
using System.Collections.Generic;
using Bangerlord.Diagnostics;
using Bangerlord.Settings;
using HarmonyLib;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.Actions;
using TaleWorlds.CampaignSystem.BarterSystem.Barterables;
using TaleWorlds.Library;

namespace Bangerlord.Patches;

/// <summary>
/// Once per in-game year (first daily clan tick of a new year) every unmarried
/// male NPC of the player clan looks for a bride: candidates pass vanilla
/// marriage suitability plus the active MCM bride rules (player culture,
/// childbearing age limit), and are tried youngest first. Each proposal is a
/// paid arrangement: the bride's clan quotes its vanilla price for the match
/// (deterministic per hero) and the player clan's leader pays it as a gold
/// dowry; if the dowry is unaffordable the proposal is "rejected" and the
/// next-youngest candidate is tried.
/// </summary>
internal static class AutoBrideSearchPatch
{
    private const float MinChildbearingAge = 18f;

    private static readonly Color MessageColor = Color.ConvertStringToColor("#FF69B4FF");

    private static int _lastRunYear;
    private static bool _yearInitialized;
    private static Campaign _lastCampaign;

    public static void Apply(Harmony harmony)
    {
        // Do not register on CampaignEvents.DailyTickClanEvent here: at submodule
        // load Campaign.Current is still null and the event getter dereferences
        // it (NullReferenceException). Patch the event raiser instead - it runs
        // once per clan per day tick, by which time a campaign always exists.
        harmony.Patch(
            AccessTools.Method(typeof(CampaignEvents), "DailyTickClan", new[] { typeof(Clan) }),
            postfix: new HarmonyMethod(AccessTools.Method(typeof(AutoBrideSearchPatch), nameof(OnDailyTickClan))));
        Debug.Print("[Bangerlord] AutoBrideSearchPatch applied");
    }

    private static void OnDailyTickClan(Clan clan)
    {
        try
        {
            if (clan != Clan.PlayerClan)
            {
                return;
            }

            // Statics survive campaign changes within one process; loading a
            // different save must re-baseline the year instead of comparing
            // against the previous campaign's year.
            if (_lastCampaign != Campaign.Current)
            {
                _lastCampaign = Campaign.Current;
                _yearInitialized = false;
            }

            int year = CampaignTime.Now.GetYear;
            if (!_yearInitialized)
            {
                // First tick after load: only record the current year so a
                // mid-year load does not trigger a search; the search runs on
                // the first daily tick of every NEW in-game year.
                _yearInitialized = true;
                _lastRunYear = year;
                // Loaded exactly on the first day of a year: don't skip this
                // year's search just because no year boundary was crossed here.
                if (CampaignTime.Now.GetDayOfYear == 0 && McmBridge.TryGetAutoBrideSearch())
                {
                    RunBrideSearch();
                }
                return;
            }

            if (year == _lastRunYear)
            {
                return;
            }

            _lastRunYear = year;
            if (!McmBridge.TryGetAutoBrideSearch())
            {
                return;
            }

            RunBrideSearch();
        }
        catch (Exception e)
        {
            Debug.Print("[Bangerlord] Auto bride search error: " + e);
        }
    }

    private static void RunBrideSearch()
    {
        Clan playerClan = Clan.PlayerClan;
        Hero payer = playerClan?.Leader;
        if (payer == null)
        {
            return;
        }

        List<Hero> grooms = new List<Hero>();
        foreach (Hero hero in playerClan.Heroes)
        {
            if (hero != null && !hero.IsFemale && hero != Hero.MainHero && hero.CanMarry())
            {
                grooms.Add(hero);
            }
        }

        if (grooms.Count == 0)
        {
            return;
        }

        // One shared pool, sorted youngest first; per-groom filters are applied later.
        List<Hero> brides = new List<Hero>();
        foreach (Hero hero in Hero.AllAliveHeroes)
        {
            if (hero != null && hero.IsFemale && hero.CanMarry() && hero.Clan != null && hero.Clan != playerClan)
            {
                brides.Add(hero);
            }
        }

        brides.Sort((a, b) => a.Age.CompareTo(b.Age));

        int married = 0;
        foreach (Hero groom in grooms)
        {
            foreach (Hero bride in brides)
            {
                // A proposal can marry the groom and then throw afterwards;
                // never keep proposing for a groom who is no longer unmarried.
                if (groom.Spouse != null || !groom.CanMarry())
                {
                    break;
                }

                if (!IsBrideAllowed(groom, bride))
                {
                    continue;
                }

                // Capture before proposing: marriage moves the bride into the
                // groom's clan, so bride.Clan afterwards is the player's clan.
                string brideOriginClanName = bride.Clan?.Name?.ToString() ?? "unknown";

                if (ProposeMarriage(groom, bride, payer, out int dowry))
                {
                    married++;
                    string line = "Auto bride search: " + groom.Name + " of your clan married "
                        + bride.Name + " of clan " + brideOriginClanName
                        + " (youngest suitable bride; dowry paid: " + dowry + " denars).";
                    InformationManager.DisplayMessage(new InformationMessage(line, MessageColor));
                    ModLog.Info("[Bangerlord] " + line);
                    break;
                }
            }
        }

        string summary = "Auto bride search (year " + CampaignTime.Now.GetYear + "): "
            + married + " of " + grooms.Count + " unmarried male clan member(s) got married.";
        InformationManager.DisplayMessage(new InformationMessage(summary, MessageColor));
        ModLog.Info("[Bangerlord] " + summary);
    }

    private static bool IsBrideAllowed(Hero groom, Hero bride)
    {
        if (bride == groom || bride.Clan == groom.Clan)
        {
            return false;
        }

        if (groom.Clan != null && bride.Clan != null && groom.Clan.IsAtWarWith(bride.Clan))
        {
            return false;
        }

        if (!Campaign.Current.Models.MarriageModel.IsCoupleSuitableForMarriage(groom, bride))
        {
            return false;
        }

        if (McmBridge.TryGetBrideSameCulture() && bride.Culture != Hero.MainHero.Culture)
        {
            return false;
        }

        if (McmBridge.TryGetBrideAgeLimit()
            && (bride.Age < MinChildbearingAge || bride.Age > McmBridge.TryGetBrideMaxAge()))
        {
            return false;
        }

        return true;
    }

    /// <summary>
    /// Player-clan proposal semantics (mirrors the vanilla barter screen, where
    /// only the RECEIVING side must find the deal acceptable): the bride's clan
    /// quotes its vanilla price for the marriage and the player clan's leader
    /// pays it as a dowry. If the price is unaffordable the proposal is
    /// "rejected" and the search moves to the next-youngest candidate.
    /// </summary>
    private static bool ProposeMarriage(Hero groom, Hero bride, Hero payer, out int dowry)
    {
        dowry = 0;
        try
        {
            Clan brideClan = bride.Clan;
            Hero brideLeader = brideClan?.Leader;
            if (brideLeader == null || payer == null)
            {
                return false;
            }

            // Vanilla's own valuation of the match for the bride's clan
            // (MarriageBarterable.GetUnitValueForFaction, deterministic per
            // hero). Negative means they demand a gold dowry of that size.
            MarriageBarterable marriage = new MarriageBarterable(brideLeader, null, bride, groom);
            int price = Math.Max(0, -marriage.GetValueForFaction(brideClan));

            // Cap the dowry at the configured percentage of the clan's funds
            // (Clan.Gold is the clan leader's gold - the same pocket the dowry
            // is paid from).
            int dowryCap = (int)Math.Min(int.MaxValue, Math.Max(0L, (long)Clan.PlayerClan.Gold * McmBridge.TryGetBrideMaxDowryPercent() / 100));
            if (price > dowryCap)
            {
                // Dowry above the cap -> rejected, try the next bride.
                if (McmBridge.TryGetVerboseDiagnostics())
                {
                    ModLog.Info("[Bangerlord] Auto bride search: proposal for " + groom.Name + " to "
                        + bride.Name + " (clan " + brideClan.Name + ") was rejected: dowry "
                        + price + " exceeds the maximum of " + dowryCap
                        + " (" + McmBridge.TryGetBrideMaxDowryPercent() + "% of clan funds).");
                }

                return false;
            }

            MarriageAction.Apply(bride, groom, true);
            if (groom.Spouse != bride || bride.Spouse != groom)
            {
                return false;
            }

            if (price > 0)
            {
                GiveGoldAction.ApplyBetweenCharacters(payer, brideLeader, price);
            }

            dowry = price;
            return true;
        }
        catch (Exception e)
        {
            Debug.Print("[Bangerlord] Auto bride proposal error: " + e);
            ModLog.Info("[Bangerlord] Auto bride proposal error: " + e);
            return false;
        }
    }
}
