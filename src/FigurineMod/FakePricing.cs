using System;
using HarmonyLib;

namespace FigurinePort
{
    /// <summary>
    /// 手办价格按「三态」折算（用户 2026-11-04 定）：
    ///   标正品 100% / 标赝品 60% / 未鉴定 80%；鉴定后按真身（真 100% / 假 60%）。
    /// 只对手办生效，其它物品原样返回。
    /// </summary>
    [HarmonyPatch(typeof(GameItem), nameof(GameItem.GetCurrentValue))]
    internal static class FigurinePricingPatch
    {
        [HarmonyPostfix]
        private static void Postfix(GameItem __instance, ref long __result)
        {
            Apply(__instance, ref __result);
        }

        internal static void Apply(GameItem item, ref long result)
        {
            try
            {
                if (item == null || result <= 0) return;
                int pct = FigurineAuth.PricePercent(item);
                if (pct < 0 || pct == 100) return;
                result = result * pct / 100;
            }
            catch (System.Exception __ex) { Safe.Warn("FigurinePricing.Apply", __ex); }
        }
    }

    /// <summary>
    /// 实际买卖/砍价走 GetNegociatedValue，不是 GetCurrentValue。
    /// 之前只折算 CurrentValue，导致标签显示赝品降价、成交仍是正品价。
    /// </summary>
    [HarmonyPatch(typeof(GameItem), nameof(GameItem.GetNegociatedValue))]
    internal static class FigurineNegociatedPricingPatch
    {
        [HarmonyPostfix]
        private static void Postfix(GameItem __instance, ref long __result)
        {
            FigurinePricingPatch.Apply(__instance, ref __result);
        }
    }
}
