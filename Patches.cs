using System;
using HarmonyLib;
using PavonisInteractive.TerraInvicta;

namespace ChinaPopulationDecline
{
    [HarmonyPatch(typeof(TIRegionState), nameof(TIRegionState.annualPopulationGrowth), MethodType.Getter)]
    internal static class RegionAnnualPopulationGrowthPatch
    {
        private static void Postfix(TIRegionState __instance, ref double __result)
        {
            if (!Main.Enabled || __instance == null)
            {
                return;
            }

            try
            {
                TINationState nation = __instance.nation;
                if (!ChinaPopulationModel.IsChina(nation))
                {
                    return;
                }

                TIDateTime now = TITimeState.Now();
                if (now == null)
                {
                    return;
                }

                DateTime campaignDate = now.ExportTime().Date;
                double annualGrowth;
                if (ChinaPopulationModel.TryGetAnnualGrowth(
                    nation.population_Millions,
                    campaignDate,
                    out annualGrowth))
                {
                    __result = annualGrowth;
                }
            }
            catch (Exception exception)
            {
                // Never let a diagnostic or a torn-down campaign state break monthly growth.
                Main.LogErrorOnce(exception);
            }
        }
    }
}
