using System;
using HarmonyLib;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.GameState;
using TaleWorlds.Core;
using TaleWorlds.InputSystem;
using TaleWorlds.Library;
using TaleWorlds.MountAndBlade;

namespace Bangerlord;

public class SubModule : MBSubModuleBase
{
    public const string HarmonyId = "com.bangerlord.core";

    private bool _companionHotkeyWasDown;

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

    protected override void OnApplicationTick(float dt)
    {
        base.OnApplicationTick(dt);
        try
        {
            // Companion creator hotkey: Ctrl+Alt+C on the campaign map.
            // Safety nets: the MCM master toggle must be on (checked inside
            // CreateFromSettings), edge-triggered so holding the combo cannot
            // multi-fire, and map-state only so it never fires in missions or
            // menus (e.g. while typing in MCM text fields).
            bool down = Input.IsKeyDown(InputKey.LeftControl)
                && (Input.IsKeyDown(InputKey.LeftAlt) || Input.IsKeyDown(InputKey.RightAlt))
                && Input.IsKeyDown(InputKey.C);
            if (down && !_companionHotkeyWasDown
                && Campaign.Current != null
                && Hero.MainHero != null
                && Game.Current?.GameStateManager?.ActiveState is MapState)
            {
                Patches.CompanionCreator.CreateFromSettings();
            }
            _companionHotkeyWasDown = down;
        }
        catch (Exception)
        {
        }
    }
}
