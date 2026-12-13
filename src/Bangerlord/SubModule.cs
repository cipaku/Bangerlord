using System;
using HarmonyLib;
using TaleWorlds.Library;
using TaleWorlds.MountAndBlade;

namespace Bangerlord;

public class SubModule : MBSubModuleBase
{
    public const string HarmonyId = "com.bangerlord.core";

    protected override void OnSubModuleLoad()
    {
        base.OnSubModuleLoad();
        try
        {
            Harmony harmony = new Harmony(HarmonyId);
            ApplyPatch(harmony, "NavalPartyNavigationModel", Patches.NavalPartyNavigationModelPatch.Apply);
            ApplyPatch(harmony, "CheckTransitionParallel", Patches.CheckTransitionParallelPatch.Apply);
            ApplyPatch(harmony, "PerkHelper", Patches.PerkHelperPatch.Apply);
            ApplyPatch(harmony, "ArmyCreation", Patches.ArmyCreationPatch.Apply);
            ApplyPatch(harmony, "PartyScreenTroopRouting", Patches.PartyScreenTroopRoutingPatch.Apply);
            ApplyPatch(harmony, "Pregnancy", Patches.PregnancyPatch.Apply);
            ApplyPatch(harmony, "MarriageOfferRestriction", Patches.MarriageOfferRestrictionPatch.Apply);
            ApplyPatch(harmony, "AutoBrideSearch", Patches.AutoBrideSearchPatch.Apply);
            ApplyPatch(harmony, "IncidentAutoAnswer", Patches.IncidentAutoAnswerPatch.Apply);
        }
        catch (Exception e)
        {
            Debug.Print("[Bangerlord] Failed to apply patches: " + e);
        }
    }

    private static void ApplyPatch(Harmony harmony, string name, Action<Harmony> apply)
    {
        try
        {
            apply(harmony);
        }
        catch (Exception e)
        {
            Debug.Print("[Bangerlord] Failed to apply patch " + name + ": " + e);
        }
    }
}
