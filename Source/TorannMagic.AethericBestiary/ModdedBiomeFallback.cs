using System;
using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using RimWorld;
using Verse;

namespace TorannMagic.AethericBestiary
{
    [StaticConstructorOnStartup]
    public static class AethericBestiaryStartup
    {
        private static readonly HashSet<string> KnownVanillaAndDlcBiomes = new(StringComparer.OrdinalIgnoreCase)
        {
            "TemperateForest", "TemperateSwamp", "BorealForest", "Tundra", "ColdBog",
            "IceSheet", "SeaIce", "AridShrubland", "Desert", "ExtremeDesert",
            "TropicalRainforest", "TropicalSwamp", "Underground", "Ocean", "Lake",
            "Space", "Orbit", "Scarlands", "LavaField", "Grasslands", "Glowforest", "GlacialPlain"
        };

        static AethericBestiaryStartup()
        {
            var harmony = new Harmony("huginn.rwom.aethericbestiary");
            harmony.PatchAll(typeof(AethericBestiaryStartup).Assembly);
            InjectCorpseBroodComp();
            ApplyModdedBiomeFallback();
            AetherTradeCompat.TryInstall(harmony);
        }

        private static void InjectCorpseBroodComp()
        {
            foreach (ThingDef def in DefDatabase<ThingDef>.AllDefsListForReading)
            {
                if (def?.IsCorpse != true) continue;
                def.comps ??= new List<CompProperties>();
                if (!def.comps.Any(c => c?.compClass == typeof(CompCorpseBrood)))
                    def.comps.Add(new CompProperties_CorpseBrood());
                if (def.tickerType == TickerType.Never)
                    def.tickerType = TickerType.Rare;
            }
        }

        private static void ApplyModdedBiomeFallback()
        {
            var extSpecies = DefDatabase<PawnKindDef>.AllDefsListForReading
                .Select(k => new { Kind = k, Ext = k?.race?.GetModExtension<AethericBestiaryDefExtension>() })
                .Where(x => x.Ext != null && x.Ext.fallbackBiomes != null && x.Ext.fallbackBiomes.Count > 0)
                .ToList();

            if (extSpecies.Count == 0) return;

            int injectedBiomes = 0;
            int injectedEntries = 0;
            var wildField = AccessTools.Field(typeof(BiomeDef), "wildAnimals");
            var cacheField = AccessTools.Field(typeof(BiomeDef), "cachedAnimalCommonalities");

            foreach (BiomeDef biome in DefDatabase<BiomeDef>.AllDefsListForReading)
            {
                if (biome == null || KnownVanillaAndDlcBiomes.Contains(biome.defName)) continue;
                if (biome.animalDensity <= 0.01f) continue;

                // Classify modded biome by environmental characteristics.
                string lower = biome.defName.ToLowerInvariant();
                bool isUnderground = lower.Contains("cave") || lower.Contains("underground") || lower.Contains("cavern") || lower.Contains("tunnel");
                bool isSwamp = lower.Contains("swamp") || lower.Contains("bog") || lower.Contains("marsh") || lower.Contains("mire") || lower.Contains("fen");
                bool isCold = lower.Contains("snow") || lower.Contains("ice") || lower.Contains("tundra") || lower.Contains("frost") || lower.Contains("glac") || lower.Contains("polar") || lower.Contains("boreal");
                bool isArid = biome.forageability < 0.25f || lower.Contains("desert") || lower.Contains("arid") || lower.Contains("dune") || lower.Contains("badland") || lower.Contains("waste") || lower.Contains("lava") || lower.Contains("ash");
                bool isTropical = lower.Contains("jungle") || lower.Contains("tropic") || lower.Contains("rainforest");

                var tags = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                if (isUnderground) tags.Add("Underground");
                if (isSwamp) tags.Add("Swamp");
                if (isCold) tags.Add("Cold");
                if (isArid) tags.Add("Arid");
                if (isTropical) tags.Add("Tropical");
                if (tags.Count == 0) tags.Add("Temperate");

                var wildList = wildField?.GetValue(biome) as List<BiomeAnimalRecord>;
                if (wildList == null)
                {
                    wildList = new List<BiomeAnimalRecord>();
                    wildField?.SetValue(biome, wildList);
                }

                bool touched = false;
                foreach (var entry in extSpecies)
                {
                    if (!entry.Ext.fallbackBiomes.Any(t => tags.Contains(t))) continue;
                    if (wildList.Any(r => r?.animal == entry.Kind)) continue;
                    wildList.Add(new BiomeAnimalRecord
                    {
                        animal = entry.Kind,
                        commonality = entry.Ext.fallbackWeight
                    });
                    injectedEntries++;
                    touched = true;
                }
                if (touched)
                {
                    cacheField?.SetValue(biome, null);
                    injectedBiomes++;
                }
            }

            if (injectedBiomes > 0)
                Log.Message($"[RWoM: Aetheric Bestiary] Modded-biome fallback added {injectedEntries} spawn entries across {injectedBiomes} modded biome(s).");
        }
    }
}
