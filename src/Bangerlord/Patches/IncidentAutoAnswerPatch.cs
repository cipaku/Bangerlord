using System;
using System.Collections.Generic;
using Bangerlord.Diagnostics;
using Bangerlord.Settings;
using HarmonyLib;
using Helpers;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.CharacterDevelopment;
using TaleWorlds.CampaignSystem.GameState;
using TaleWorlds.CampaignSystem.Incidents;
using TaleWorlds.Core;
using TaleWorlds.Library;
using TaleWorlds.Localization;

namespace Bangerlord.Patches;

/// <summary>
/// Auto-answers incident popups (the events that pause the game and ask the player
/// to pick one of 2-4 options). When enabled, the popup window and the game pause
/// never happen: the patch intercepts MapState.StartIncident, picks an option per
/// the MCM preset, runs its effects directly and writes the event, choice and
/// outcome to the message log instead.
/// </summary>
internal static class IncidentAutoAnswerPatch
{
    // Localization string ids of the known effect hint texts (language independent).
    private const string NothingHintId = "lobJVVWT";

    private static readonly HashSet<string> GoldHintIds = new HashSet<string> { "YGgPUH3r", "Lo1o8fqp" };
    private static readonly HashSet<string> RenownHintIds = new HashSet<string> { "noOOudW8", "6a8nEuqX" };
    private static readonly HashSet<string> InfluenceHintIds = new HashSet<string> { "3a3D6aAt", "3K85XqUs" };
    private static readonly HashSet<string> RelationHintIds = new HashSet<string>
    {
        "PaKstm1Q", "8yruI4lJ", "T8GYg3tv", "6tnegb19", "SwEQJC4s", "bSMXHl3A"
    };
    private static readonly HashSet<string> TraitHintIds = new HashSet<string> { "fnkkMRl0", "9mGtDERC" };
    private static readonly HashSet<string> TroopsHintIds = new HashSet<string> { "AlgTsbSu", "eQv4dYQz" };
    private static readonly HashSet<string> PrisonersHintIds = new HashSet<string> { "X3nxRojo", "EgivK0mt" };

    // Wound / kill / demote / disorganize / infest / ship loss / prisoner loss hints.
    private static readonly HashSet<string> BadHintIds = new HashSet<string>
    {
        "UOEOCf69", "AaiqI22d", "hXentcdy", "Zl6LASZq", "UufjeVy5", "Owc4NdbL", "2DID1Cju",
        "3SDefWu5", "5opu0SNu", "Q4j44aOp", "oXtob6vV", "R170aDUL", "9Mjatr99", "n5lPsPKq",
        "v679SFPt", "Y6s7AxWu", "PMgz8Dah", "wFtO2y5R", "Cep8OD72", "211WkLlN", "64YgbSH8",
        "CC1tYZMa", "47MFRfCt", "fMCKvvCa", "ni1m6VDh", "UWH1KUIO", "kHooobeJ", "zXmhbszd",
        "ylqcMuBF", "02DbEPC1", "aXXF3aJE", "VIMgmfp8", "5HYYbGDe", "90DaUas5", "6xm2DTyL",
        "3DbDGh31", "bhJuClWn", "co9YLn5v", "6XW3fKhU", "F3AEpszA"
    };

    // Distinct light-orchid shade so auto-answered events stand out in the log.
    private static readonly Color MessageColor = Color.ConvertStringToColor("#C77DFFFF");

    private sealed class OptionInfo
    {
        public int Index;
        public int LeafCount;
        public int BadLeafCount;
        public bool Nothing;
        public bool GoldEarn;
        public bool RenownGain;
        public bool InfluenceGain;
        public bool RelationGain;
        public bool TroopsJoin;
        public bool PrisonersTake;
        public bool Bad;
        public readonly List<TraitObject> TraitPositives = new List<TraitObject>();
        public readonly List<TraitObject> TraitNegatives = new List<TraitObject>();

        public string Summarize()
        {
            var parts = new List<string>();
            if (Nothing) parts.Add("nothing");
            if (GoldEarn) parts.Add("gold+");
            if (RenownGain) parts.Add("renown+");
            if (InfluenceGain) parts.Add("influence+");
            if (RelationGain) parts.Add("relations+");
            if (TroopsJoin) parts.Add("troops+");
            if (PrisonersTake) parts.Add("prisoners+");
            if (Bad) parts.Add("bad");
            foreach (TraitObject t in TraitPositives) parts.Add("trait+ " + t.StringId);
            foreach (TraitObject t in TraitNegatives) parts.Add("trait- " + t.StringId);
            return "leaves=" + LeafCount + " badLeaves=" + BadLeafCount + (parts.Count > 0 ? "; " + string.Join(", ", parts) : "; other");
        }
    }

    public static void Apply(Harmony harmony)
    {
        harmony.Patch(
            AccessTools.Method(typeof(MapState), "StartIncident"),
            prefix: new HarmonyMethod(AccessTools.Method(typeof(IncidentAutoAnswerPatch), nameof(StartIncidentPrefix))));
        Debug.Print("[Bangerlord] IncidentAutoAnswerPatch applied");
    }

    private static bool StartIncidentPrefix(Incident incident)
    {
        string title;
        int chosen;
        try
        {
            if (incident == null || Hero.MainHero == null)
            {
                return true; // vanilla popup
            }
            if (!McmBridge.TryGetAutoAnswerEvents())
            {
                return true; // option off -> vanilla popup
            }

            int count = incident.NumOfOptions;
            if (count <= 0)
            {
                return true;
            }

            var options = new List<OptionInfo>(count);
            for (int i = 0; i < count; i++)
            {
                options.Add(DescribeOption(incident, i));
            }

            title = incident.Title?.ToString() ?? incident.StringId ?? "Event";
            if (McmBridge.TryGetVerboseDiagnostics())
            {
                foreach (OptionInfo o in options)
                {
                    ModLog.Info("[Bangerlord] Incident '" + title + "' option " + (o.Index + 1) + ": " + o.Summarize());
                }
            }

            chosen = ChooseOption(options);
            if (chosen < 0)
            {
                return true; // nothing matched -> vanilla popup
            }
        }
        catch (Exception e)
        {
            // Nothing has been applied yet -> the vanilla popup is a safe fallback.
            Debug.Print("[Bangerlord] Incident auto-answer error: " + e);
            ModLog.Info("[Bangerlord] Incident auto-answer error: " + e);
            return true;
        }

        List<TextObject> outcomes;
        try
        {
            outcomes = incident.InvokeOption(chosen);
        }
        catch (Exception e)
        {
            // Effects may already be partially applied -> never re-show the popup
            // (the player picking again would apply everything twice).
            Debug.Print("[Bangerlord] Incident effect error: " + e);
            ModLog.Info("[Bangerlord] Incident effect error: " + e);
            // Vanilla registers the cooldown only after all effects succeed; make
            // sure the incident still gets resolved so it cannot retrigger.
            try
            {
                Campaign.Current?.IncidentManager?.IncidentResolved(incident);
            }
            catch (Exception)
            {
            }
            return false;
        }

        try
        {
            string choice = incident.GetOptionText(chosen)?.ToString() ?? ("Option " + (chosen + 1));
            var lines = new List<string>
            {
                "[Bangerlord] Event: " + title,
                "[Bangerlord] Choice: " + choice
            };
            if (outcomes != null)
            {
                foreach (TextObject outcome in outcomes)
                {
                    string s = outcome?.ToString();
                    if (!string.IsNullOrWhiteSpace(s))
                    {
                        lines.Add("[Bangerlord] Outcome: " + s);
                    }
                }
            }
            foreach (string line in lines)
            {
                InformationManager.DisplayMessage(new InformationMessage(line, MessageColor));
                ModLog.Info(line);
            }
        }
        catch (Exception e)
        {
            Debug.Print("[Bangerlord] Incident message error: " + e);
        }
        return false; // suppress popup and pause entirely
    }

    private static int ChooseOption(List<OptionInfo> options)
    {
        switch (McmBridge.TryGetAutoAnswerPresetIndex())
        {
            case 0:
                return First(options, o => o.Nothing) ?? Fallback(options);
            case 2:
                return First(options, HasUnminedNegativeTrait)
                    ?? WorstOption(options)
                    ?? First(options, o => o.Nothing)
                    ?? Fallback(options);
            default:
                return ChooseBangerlord(options);
        }
    }

    private static int ChooseBangerlord(List<OptionInfo> options)
    {
        Hero main = Hero.MainHero;
        if (main != null && main.Gold < McmBridge.TryGetGoldThreshold())
        {
            int? gold = First(options, o => !o.Bad && o.GoldEarn);
            if (gold.HasValue)
            {
                return gold.Value;
            }
        }
        return First(options, o => !o.Bad && o.RenownGain)
            ?? First(options, o => !o.Bad && o.InfluenceGain)
            ?? First(options, o => !o.Bad && o.RelationGain)
            ?? First(options, o => !o.Bad && HasUnmaxedPositiveTrait(o))
            ?? First(options, o => !o.Bad && o.TroopsJoin)
            ?? First(options, o => !o.Bad && o.PrisonersTake)
            ?? First(options, o => o.Nothing)
            ?? Fallback(options);
    }

    private static bool HasUnmaxedPositiveTrait(OptionInfo o)
    {
        foreach (TraitObject trait in o.TraitPositives)
        {
            try
            {
                if (Hero.MainHero.GetTraitLevel(trait) < trait.MaxValue)
                {
                    return true;
                }
            }
            catch (Exception)
            {
                return true; // cannot check -> treat as available
            }
        }
        return false;
    }

    private static bool HasUnminedNegativeTrait(OptionInfo o)
    {
        foreach (TraitObject trait in o.TraitNegatives)
        {
            try
            {
                if (Hero.MainHero.GetTraitLevel(trait) > trait.MinValue)
                {
                    return true;
                }
            }
            catch (Exception)
            {
                return true;
            }
        }
        return false;
    }

    /// <summary>
    /// Bangertoad's "worst outcome" pick: among options with harmful effects, the
    /// one with the most harmful effects (most harm happening at once), ties broken
    /// by lowest index.
    /// </summary>
    private static int? WorstOption(List<OptionInfo> options)
    {
        OptionInfo worst = null;
        foreach (OptionInfo o in options)
        {
            if (!o.Bad)
            {
                continue;
            }
            if (worst == null || o.BadLeafCount > worst.BadLeafCount)
            {
                worst = o;
            }
        }
        return worst?.Index;
    }

    /// <summary>
    /// No reshow fallback (deferred by design): avoid options with harmful effects,
    /// then pick the one with the fewest effect leaves (least impact), ties broken
    /// by lowest index. If every option is harmful, the fewest leaves win.
    /// </summary>
    private static int Fallback(List<OptionInfo> options)
    {
        OptionInfo best = null;
        foreach (OptionInfo o in options)
        {
            if (o.Bad)
            {
                continue;
            }
            if (best == null || o.LeafCount < best.LeafCount)
            {
                best = o;
            }
        }
        if (best != null)
        {
            return best.Index;
        }
        foreach (OptionInfo o in options)
        {
            if (best == null || o.LeafCount < best.LeafCount)
            {
                best = o;
            }
        }
        return best?.Index ?? -1;
    }

    private static int? First(List<OptionInfo> options, Func<OptionInfo, bool> predicate)
    {
        foreach (OptionInfo o in options)
        {
            if (predicate(o))
            {
                return o.Index;
            }
        }
        return null;
    }

    private static OptionInfo DescribeOption(Incident incident, int index)
    {
        var info = new OptionInfo { Index = index };
        try
        {
            WalkHints(incident.GetOptionHint(index), info);
        }
        catch (Exception e)
        {
            Debug.Print("[Bangerlord] Incident hint classification error: " + e);
        }
        return info;
    }

    private static void WalkHints(IncidentHint hint, OptionInfo info)
    {
        if (hint == null)
        {
            return;
        }
        if (hint.Text != null && (hint.Children == null || hint.Children.Length == 0))
        {
            info.LeafCount++;
            ClassifyLeaf(hint.Text, info);
        }
        if (hint.Children != null)
        {
            foreach (IncidentHint child in hint.Children)
            {
                WalkHints(child, info);
            }
        }
    }

    private static void ClassifyLeaf(TextObject text, OptionInfo info)
    {
        string id = null;
        try
        {
            id = text.GetID();
        }
        catch (Exception)
        {
        }
        if (string.IsNullOrEmpty(id))
        {
            return;
        }
        string rendered = text.ToString() ?? string.Empty;
        if (id == NothingHintId)
        {
            info.Nothing = true;
        }
        else if (GoldHintIds.Contains(id))
        {
            if (IsPositiveAmount(text) == true)
            {
                info.GoldEarn = true;
            }
        }
        else if (RenownHintIds.Contains(id))
        {
            info.RenownGain = true;
        }
        else if (InfluenceHintIds.Contains(id))
        {
            if (IsPositiveAmount(text) == true)
            {
                info.InfluenceGain = true;
            }
        }
        else if (RelationHintIds.Contains(id))
        {
            if (IsPositiveAmount(text) == true)
            {
                info.RelationGain = true;
            }
        }
        else if (TraitHintIds.Contains(id))
        {
            ClassifyTrait(rendered, info);
        }
        else if (TroopsHintIds.Contains(id))
        {
            if (IsPositiveAmount(text) == true)
            {
                info.TroopsJoin = true;
            }
        }
        else if (PrisonersHintIds.Contains(id))
        {
            if (IsPositiveAmount(text) == true)
            {
                info.PrisonersTake = true;
            }
        }
        else if (BadHintIds.Contains(id))
        {
            info.Bad = true;
            info.BadLeafCount++;
        }
        // Everything else (heal, XP, upgrades, figureheads, ship repair, settlement
        // stats, ...) stays unclassified and is only reachable via the fallback.
    }

    /// <summary>
    /// Every conditional effect hint ({?AMOUNT > 0}Earn{?}Lose{\?}, ...Gain/Lose,
    /// ...Increase/Decrease, ...join/leave, ...Take/Release) carries its sign in the
    /// integer AMOUNT variable stored on the text — fully language independent.
    /// Returns null when the sign cannot be determined.
    /// </summary>
    private static bool? IsPositiveAmount(TextObject text)
    {
        try
        {
            if (text.Attributes != null
                && text.Attributes.TryGetValue("AMOUNT", out object value)
                && value is int amount)
            {
                return amount > 0;
            }
        }
        catch (Exception)
        {
        }
        return null;
    }

    private static void ClassifyTrait(string rendered, OptionInfo info)
    {
        try
        {
            // Longest matching trait level name wins, so a name that happens to be
            // a substring of another cannot shadow the more specific match.
            TraitObject bestTrait = null;
            bool bestPositive = false;
            int bestLength = 0;
            foreach (TraitObject trait in DefaultTraits.Personality)
            {
                if (trait == null)
                {
                    continue;
                }
                foreach (bool positive in new[] { true, false })
                {
                    string name = HeroHelper.GetPersonalityTraitChangeName(trait, Hero.MainHero, positive)?.ToString();
                    if (string.IsNullOrEmpty(name))
                    {
                        continue;
                    }
                    string trimmed = name.Trim();
                    if (trimmed.Length > bestLength && rendered.IndexOf(trimmed, StringComparison.OrdinalIgnoreCase) >= 0)
                    {
                        bestTrait = trait;
                        bestPositive = positive;
                        bestLength = trimmed.Length;
                    }
                }
            }
            if (bestTrait != null)
            {
                var target = bestPositive ? info.TraitPositives : info.TraitNegatives;
                if (!target.Contains(bestTrait))
                {
                    target.Add(bestTrait);
                }
            }
        }
        catch (Exception)
        {
            // Unknown trait wording -> leaf counts as "other".
        }
    }

}
