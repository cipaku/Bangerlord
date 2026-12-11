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
}
