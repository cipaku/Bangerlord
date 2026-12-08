using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;
using HarmonyLib;
using TaleWorlds.CampaignSystem.Party;
using TaleWorlds.Library;

namespace Bangerlord.Patches;

internal static class CheckTransitionParallelPatch
{
    public static void Apply(Harmony harmony)
    {
        MethodInfo target = AccessTools.Method(typeof(MobileParty), "CheckTransitionParallel");
        MethodInfo transpiler = AccessTools.Method(typeof(CheckTransitionParallelPatch), nameof(EnableMainPartyLandToSeaTransitions));
        harmony.Patch(target, transpiler: new HarmonyMethod(transpiler));
        Debug.Print("[Bangerlord] Patched MobileParty.CheckTransitionParallel");
    }

    private static IEnumerable<CodeInstruction> EnableMainPartyLandToSeaTransitions(IEnumerable<CodeInstruction> instructions)
    {
        List<CodeInstruction> codes = instructions.ToList();
        for (int i = 1; i < codes.Count - 2; i++)
        {
            if (codes[i].operand is MethodInfo getter
                && getter.Name == "get_IsMainParty"
                && codes[i - 1].opcode == OpCodes.Ldarg_0
                && (codes[i + 1].opcode == OpCodes.Brfalse_S || codes[i + 1].opcode == OpCodes.Brfalse)
                && codes[i + 2].opcode == OpCodes.Ldarg_0)
            {
                object branchTarget = codes[i + 1].operand;
                List<CodeInstruction> patched = new List<CodeInstruction>(codes.Count + 2);
                patched.AddRange(codes.Take(i - 1));
                patched.Add(new CodeInstruction(OpCodes.Ldarg_0));
                patched.Add(new CodeInstruction(OpCodes.Call, AccessTools.Method(typeof(CheckTransitionParallelPatch), nameof(ShouldRunVanillaGuard))));
                patched.Add(new CodeInstruction(OpCodes.Brfalse, branchTarget));
                patched.AddRange(codes.Skip(i + 2));
                Debug.Print("[Bangerlord] CheckTransitionParallel: main-party embark guard now routed through the MCM toggle.");
                return patched;
            }
        }
        Debug.Print("[Bangerlord] CheckTransitionParallel: guard pattern not found; main party keeps vanilla embark rules.");
        return codes;
    }

    private static bool ShouldRunVanillaGuard(MobileParty party)
    {
        return party != null && party.IsMainParty && !Settings.McmBridge.TryGetCoastalEmbark();
    }
}
