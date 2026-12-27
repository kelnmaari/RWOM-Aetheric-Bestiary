using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using HarmonyLib;
using RimWorld;
using TorannMagic.AetherFlow;
using Verse;

namespace TorannMagic.AethericBestiary
{
    /// <summary>
    /// Optional zero-dependency integration with RWoM: Aether Trade &amp; Guilds.
    /// When installed, ~45% of guild contracts request creature parts matching
    /// the active Aether Currents front.
    /// </summary>
    internal static class AetherTradeCompat
    {
        private static FieldInfo requestedDefField;
        private static FieldInfo requestedCountField;
        private static FieldInfo silverRewardField;

        private static readonly Dictionary<BestiaryAffinity, string[]> AffinityParts = new()
        {
            [BestiaryAffinity.Pure] = new[] { "TM_AB_Hide_Pure", "TM_AB_Trophy_Pure", "TM_AB_UnicornHorn", "TM_AB_AetherBone" },
            [BestiaryAffinity.Anima] = new[] { "TM_AB_Hide_Anima", "TM_AB_Trophy_Anima", "TM_AB_PhoenixAsh", "TM_AB_AetherBone" },
            [BestiaryAffinity.Wild] = new[] { "TM_AB_Hide_Wild_Scales", "TM_AB_Trophy_Wild", "TM_AB_HydraBlood", "TM_AB_AetherBone" },
            [BestiaryAffinity.Necrotic] = new[] { "TM_AB_Hide_Necrotic_Chitin", "TM_AB_Trophy_Necrotic", "TM_AB_AetherBone" },
            [BestiaryAffinity.Void] = new[] { "TM_AB_Hide_Void_Scales", "TM_AB_Trophy_Void", "TM_AB_VoidSilk", "TM_AB_DragonHeart", "TM_AB_AetherBone" },
        };

        internal static void TryInstall(Harmony harmony)
        {
            try
            {
                if (!ModsConfig.IsActive("huginn.rwom.aethertrade")) return;
                Type boardType = AccessTools.TypeByName("TorannMagic.AetherTrade.Building_GuildContractBoard");
                MethodInfo refresh = boardType == null ? null : AccessTools.Method(boardType, "RefreshContract", Type.EmptyTypes);
                if (refresh == null) return;

                requestedDefField = AccessTools.Field(boardType, "requestedDefName");
                requestedCountField = AccessTools.Field(boardType, "requestedCount");
                silverRewardField = AccessTools.Field(boardType, "silverReward");
                if (requestedDefField == null || requestedCountField == null || silverRewardField == null) return;

                harmony.Patch(refresh, postfix: new HarmonyMethod(typeof(AetherTradeCompat), nameof(OnContractRefresh)));
                Log.Message("[RWoM: Aetheric Bestiary] Linked guild contracts with RWoM: Aether Trade & Guilds.");
            }
            catch (Exception ex)
            {
                Log.Warning($"[RWoM: Aetheric Bestiary] Aether Trade integration skipped: {ex.Message}");
            }
        }

        private static void OnContractRefresh(object __instance)
        {
            if (__instance == null || !Rand.Chance(0.45f)) return;

            BestiaryAffinity chosen = BestiaryAffinity.Pure;
            var wc = Find.World?.GetComponent<WorldComponent_AetherCurrents>();
            if (wc?.ActiveFronts != null && wc.ActiveFronts.Count > 0)
            {
                var front = wc.ActiveFronts[Rand.Range(0, wc.ActiveFronts.Count)];
                chosen = front.Kind switch
                {
                    AetherFrontKind.Storm => BestiaryAffinity.Wild,
                    AetherFrontKind.Drain => BestiaryAffinity.Void,
                    AetherFrontKind.ImpurityPlume => Rand.Bool ? BestiaryAffinity.Necrotic : BestiaryAffinity.Anima,
                    _ => BestiaryAffinity.Pure
                };
            }
            else
            {
                chosen = (BestiaryAffinity)Rand.Range(0, 5);
            }

            if (!AffinityParts.TryGetValue(chosen, out string[] pool)) return;
            var valid = pool.Select(DefDatabase<ThingDef>.GetNamedSilentFail).Where(d => d != null).ToList();
            if (valid.Count == 0) return;

            ThingDef pick = valid.RandomElement();
            bool isHideOrBone = pick.defName.Contains("Hide_") || pick.defName.Contains("AetherBone") || pick.defName.Contains("VoidSilk");
            int count = isHideOrBone ? Rand.RangeInclusive(10, 25) : Rand.RangeInclusive(1, 3);
            int reward = Math.Max(180, UnityEngine.Mathf.RoundToInt(pick.BaseMarketValue * count * 1.65f));

            requestedDefField.SetValue(__instance, pick.defName);
            requestedCountField.SetValue(__instance, count);
            silverRewardField.SetValue(__instance, reward);
        }
    }
}
