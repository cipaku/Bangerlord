using System;

namespace Bangerlord.Settings;

internal static class McmBridge
{
    public static bool TryGetCoastalEmbark()
    {
        try
        {
            return McmSettingReader.CoastalEmbark;
        }
        catch (Exception)
        {
            return true;
        }
    }

    public static bool TryGetPerksPlayerOnly()
    {
        try
        {
            return McmSettingReader.PerksPlayerOnly;
        }
        catch (Exception)
        {
            return false;
        }
    }

    public static bool TryGetClanPartiesFormArmies()
    {
        try
        {
            return McmSettingReader.ClanPartiesFormArmies;
        }
        catch (Exception)
        {
            return false;
        }
    }

    public static bool TryGetPerksWorkAtSea()
    {
        try
        {
            return McmSettingReader.PerksWorkAtSea;
        }
        catch (Exception)
        {
            return true;
        }
    }

    public static bool TryGetClanTroopRouting()
    {
        try
        {
            return McmSettingReader.ClanTroopRouting;
        }
        catch (Exception)
        {
            return false;
        }
    }

    public static bool TryGetGarrisonTroopRouting()
    {
        try
        {
            return McmSettingReader.GarrisonTroopRouting;
        }
        catch (Exception)
        {
            return false;
        }
    }

    public static bool TryGetDismissTroopRouting()
    {
        try
        {
            return McmSettingReader.DismissTroopRouting;
        }
        catch (Exception)
        {
            return false;
        }
    }

    public static bool TryGetVerboseDiagnostics()
    {
        try
        {
            return McmSettingReader.VerboseDiagnostics;
        }
        catch (Exception)
        {
            return false;
        }
    }

    public static bool TryGetClanPregnancyApart()
    {
        try
        {
            return McmSettingReader.ClanPregnancyApart;
        }
        catch (Exception)
        {
            return false;
        }
    }

    public static bool TryGetMainHeroPregnancyApart()
    {
        try
        {
            return McmSettingReader.MainHeroPregnancyApart;
        }
        catch (Exception)
        {
            return false;
        }
    }

    public static bool TryGetAutoAnswerEvents()
    {
        try
        {
            return McmSettingReader.AutoAnswerEvents;
        }
        catch (Exception)
        {
            return false;
        }
    }

    public static int TryGetAutoAnswerPresetIndex()
    {
        try
        {
            return McmSettingReader.AutoAnswerPresetIndex;
        }
        catch (Exception)
        {
            return 1;
        }
    }

    public static bool TryGetBrideSameCulture()
    {
        try
        {
            return McmSettingReader.BrideSameCulture;
        }
        catch (Exception)
        {
            return false;
        }
    }

    public static bool TryGetBrideAgeLimit()
    {
        try
        {
            return McmSettingReader.BrideAgeLimit;
        }
        catch (Exception)
        {
            return false;
        }
    }

    public static int TryGetBrideMaxAge()
    {
        try
        {
            return McmSettingReader.BrideMaxAge;
        }
        catch (Exception)
        {
            return 40;
        }
    }

    public static bool TryGetAutoBrideSearch()
    {
        try
        {
            return McmSettingReader.AutoBrideSearch;
        }
        catch (Exception)
        {
            return false;
        }
    }

    public static int TryGetBrideMaxDowryPercent()
    {
        try
        {
            return McmSettingReader.BrideMaxDowryPercent;
        }
        catch (Exception)
        {
            return 10;
        }
    }

    public static int TryGetGoldThreshold()
    {
        try
        {
            return McmSettingReader.GoldPriorityThreshold;
        }
        catch (Exception)
        {
            return 50000;
        }
    }
}

internal static class McmSettingReader
{
    public static bool CoastalEmbark => BangerlordSettings.Instance?.CoastalEmbark ?? true;

    public static bool PerksPlayerOnly => BangerlordSettings.Instance?.PerksPlayerOnly ?? false;

    public static bool ClanPartiesFormArmies => BangerlordSettings.Instance?.ClanPartiesFormArmies ?? false;

    public static bool PerksWorkAtSea => BangerlordSettings.Instance?.PerksWorkAtSea ?? true;

    public static bool ClanTroopRouting => BangerlordSettings.Instance?.ClanTroopRouting ?? false;

    public static bool GarrisonTroopRouting => BangerlordSettings.Instance?.GarrisonTroopRouting ?? false;

    public static bool DismissTroopRouting => BangerlordSettings.Instance?.DismissTroopRouting ?? false;

    public static bool VerboseDiagnostics => BangerlordSettings.Instance?.VerboseDiagnostics ?? false;

    public static bool ClanPregnancyApart => BangerlordSettings.Instance?.ClanPregnancyApart ?? false;

    public static bool MainHeroPregnancyApart => BangerlordSettings.Instance?.MainHeroPregnancyApart ?? false;

    public static bool BrideSameCulture => BangerlordSettings.Instance?.BrideSameCulture ?? false;

    public static bool BrideAgeLimit => BangerlordSettings.Instance?.BrideAgeLimit ?? false;

    public static int BrideMaxAge => BangerlordSettings.Instance?.BrideMaxAge ?? 40;

    public static bool AutoBrideSearch => BangerlordSettings.Instance?.AutoBrideSearch ?? false;

    public static int BrideMaxDowryPercent => BangerlordSettings.Instance?.BrideMaxDowryPercent ?? 10;

    public static bool AutoAnswerEvents => BangerlordSettings.Instance?.AutoAnswerEvents ?? false;

    public static int AutoAnswerPresetIndex => BangerlordSettings.Instance?.AutoAnswerPreset?.SelectedIndex ?? 1;

    public static int GoldPriorityThreshold => BangerlordSettings.Instance?.GoldPriorityThreshold ?? 50000;
}
