using System;
using Bangerlord.Diagnostics;
using Bangerlord.Settings;
using HarmonyLib;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.CampaignBehaviors;
using TaleWorlds.Library;

namespace Bangerlord.Patches;

/// <summary>
/// Filters AI-initiated marriage offers for the player clan's men with two
/// independent rules: brides of the player character's culture only, and brides
/// of childbearing age (at least 18, at most a configurable maximum - vanilla
/// has no upper limit). Offers for the player clan's women and the player's own
/// marriage are unaffected.
/// </summary>
internal static class MarriageOfferRestrictionPatch
{
    private const float MinChildbearingAge = 18f;

    public static void Apply(Harmony harmony)
    {
        harmony.Patch(
            AccessTools.Method(typeof(MarriageOfferCampaignBehavior), "CreateMarriageOffer"),
            prefix: new HarmonyMethod(AccessTools.Method(typeof(MarriageOfferRestrictionPatch), nameof(CreateMarriageOfferPrefix))));
        Debug.Print("[Bangerlord] MarriageOfferRestrictionPatch applied");
    }

    private static bool CreateMarriageOfferPrefix(Hero currentOfferedPlayerClanHero, Hero currentOfferedOtherClanHero)
    {
        try
        {
            if (!McmBridge.TryGetBrideSameCulture() && !McmBridge.TryGetBrideAgeLimit())
            {
                return true; // option off -> vanilla offers
            }
            if (currentOfferedPlayerClanHero == null || currentOfferedOtherClanHero == null)
            {
                return true;
            }
            // Only offers for male members of the player clan are restricted.
            if (currentOfferedPlayerClanHero == Hero.MainHero
                || currentOfferedPlayerClanHero.IsFemale
                || currentOfferedPlayerClanHero.Clan != Clan.PlayerClan)
            {
                return true;
            }
            Hero bride = currentOfferedOtherClanHero;
            if (McmBridge.TryGetBrideSameCulture() && bride.Culture != Hero.MainHero.Culture)
            {
                Debug.Print("[Bangerlord] Marriage offer for " + currentOfferedPlayerClanHero.Name
                            + " blocked: bride is of a different culture");
                if (McmBridge.TryGetVerboseDiagnostics())
                {
                    ModLog.Info("[Bangerlord] Marriage offer for " + currentOfferedPlayerClanHero.Name
                                + " blocked: bride is of a different culture");
                }

                return false;
            }
            if (McmBridge.TryGetBrideAgeLimit()
                && (bride.Age < MinChildbearingAge || bride.Age > McmBridge.TryGetBrideMaxAge()))
            {
                Debug.Print("[Bangerlord] Marriage offer for " + currentOfferedPlayerClanHero.Name
                            + " blocked: bride is outside the childbearing age limit");
                if (McmBridge.TryGetVerboseDiagnostics())
                {
                    ModLog.Info("[Bangerlord] Marriage offer for " + currentOfferedPlayerClanHero.Name
                                + " blocked: bride is outside the childbearing age limit");
                }

                return false;
            }
            return true; // suitable bride -> vanilla offer
        }
        catch (Exception e)
        {
            Debug.Print("[Bangerlord] Marriage offer filter error: " + e);
            return true; // fail safe: vanilla offers
        }
    }
}
