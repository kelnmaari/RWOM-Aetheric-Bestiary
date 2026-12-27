using System;
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using TorannMagic.AetherFlow;
using UnityEngine;
using Verse;

namespace TorannMagic.AethericBestiary
{
    // ==================== Corpse Parasite Reproduction ====================
    public class CompProperties_CorpseParasite : CompProperties
    {
        public string pawnKindDefName;
        public int implantIntervalTicks = 30000; // ~12h
        public float searchRadius = 10f;
        public int hatchTicks = 90000; // ~1.5 days
        public int maxNearbySameKind = 8;

        public CompProperties_CorpseParasite() => compClass = typeof(CompCorpseParasite);
    }

    public class CompCorpseParasite : ThingComp
    {
        private int nextImplantTick;
        public CompProperties_CorpseParasite Props => (CompProperties_CorpseParasite)props;

        public override void PostExposeData()
        {
            base.PostExposeData();
            Scribe_Values.Look(ref nextImplantTick, "TM_AB_nextImplantTick", 0);
        }

        public override void CompTick()
        {
            base.CompTick();
            if (parent is not Pawn pawn || !pawn.Spawned || pawn.Dead || pawn.Downed || pawn.Map == null) return;
            int now = Find.TickManager?.TicksGame ?? 0;
            if (now < nextImplantTick) return;
            nextImplantTick = now + Props.implantIntervalTicks;
            TryImplantNearbyCorpse(pawn);
        }

        public bool TryImplantNearbyCorpse(Pawn pawn)
        {
            Map map = pawn?.Map;
            if (map == null || string.IsNullOrEmpty(Props.pawnKindDefName)) return false;
            PawnKindDef kind = DefDatabase<PawnKindDef>.GetNamedSilentFail(Props.pawnKindDefName);
            if (kind == null) return false;

            // Cap population so swarms never explode on forgotten corpse piles.
            int sameCount = 0;
            var pawns = map.mapPawns?.AllPawnsSpawned;
            if (pawns != null)
            {
                for (int i = 0; i < pawns.Count; i++)
                {
                    if (pawns[i]?.kindDef == kind)
                    {
                        sameCount++;
                        if (sameCount >= Props.maxNearbySameKind) return false;
                    }
                }
            }

            foreach (Thing t in GenRadial.RadialDistinctThingsAround(pawn.Position, map, Props.searchRadius, true))
            {
                if (t is not Corpse corpse || corpse.Destroyed || corpse.InnerPawn == null) continue;
                if (corpse.GetRotStage() == RotStage.Dessicated) continue;
                CompCorpseBrood brood = corpse.TryGetComp<CompCorpseBrood>();
                if (brood == null || brood.HasBrood) continue;
                brood.Implant(Props.pawnKindDefName, pawn.Faction, Props.hatchTicks);
                FleckMaker.ThrowDustPuffThick(corpse.Position.ToVector3Shifted(), map, 0.8f, new Color(0.55f, 0.35f, 0.65f));
                return true;
            }
            return false;
        }
    }

    public class CompProperties_CorpseBrood : CompProperties
    {
        public CompProperties_CorpseBrood() => compClass = typeof(CompCorpseBrood);
    }

    public class CompCorpseBrood : ThingComp
    {
        private string broodKindDefName;
        private Faction broodFaction;
        private int hatchTick = -1;

        public bool HasBrood => !string.IsNullOrEmpty(broodKindDefName) && hatchTick >= 0;

        public void Implant(string kindDefName, Faction faction, int delayTicks)
        {
            broodKindDefName = kindDefName;
            broodFaction = faction;
            hatchTick = (Find.TickManager?.TicksGame ?? 0) + Math.Max(600, delayTicks);
        }

        public override void PostExposeData()
        {
            base.PostExposeData();
            Scribe_Values.Look(ref broodKindDefName, "TM_AB_broodKind");
            Scribe_References.Look(ref broodFaction, "TM_AB_broodFaction");
            Scribe_Values.Look(ref hatchTick, "TM_AB_broodHatchTick", -1);
        }

        public override void CompTickRare()
        {
            base.CompTickRare();
            if (!HasBrood || parent is not Corpse corpse || !corpse.Spawned || corpse.Map == null) return;
            int now = Find.TickManager?.TicksGame ?? 0;
            if (now < hatchTick) return;
            Hatch(corpse);
        }

        public Pawn Hatch(Corpse corpse)
        {
            if (corpse == null || corpse.Destroyed || corpse.Map == null) return null;
            PawnKindDef kind = DefDatabase<PawnKindDef>.GetNamedSilentFail(broodKindDefName);
            Map map = corpse.Map;
            IntVec3 cell = corpse.Position;
            Faction fac = broodFaction;
            broodKindDefName = null;
            hatchTick = -1;
            if (kind == null) return null;

            Pawn spawned = PawnGenerator.GeneratePawn(new PawnGenerationRequest(
                kind,
                fac != null && fac.IsPlayer ? fac : null,
                PawnGenerationContext.NonPlayer,
                forceGenerateNewPawn: true,
                allowDead: false,
                allowDowned: false,
                developmentalStages: DevelopmentalStage.Newborn));
            if (spawned == null) return null;
            GenSpawn.Spawn(spawned, cell, map, WipeMode.Vanish);
            FleckMaker.ThrowDustPuffThick(cell.ToVector3Shifted(), map, 1.3f, new Color(0.55f, 0.3f, 0.65f));
            if (!corpse.Destroyed) corpse.Destroy(DestroyMode.Vanish);
            return spawned;
        }

        public override string CompInspectStringExtra()
        {
            if (!HasBrood) return null;
            PawnKindDef kind = DefDatabase<PawnKindDef>.GetNamedSilentFail(broodKindDefName);
            int remainTicks = Math.Max(0, hatchTick - (Find.TickManager?.TicksGame ?? 0));
            return "TM_AB_CorpseBroodInspect".Translate(kind?.label ?? broodKindDefName, (remainTicks / 2500f).ToString("F1"));
        }
    }

    // ==================== Budding / Fission Reproduction ====================
    public class CompProperties_AetherBudding : CompProperties
    {
        public string pawnKindDefName;
        public int intervalTicks = 120000; // ~2 days
        public float minAetherDensity = 0.0f;
        public int maxOnMap = 6;

        public CompProperties_AetherBudding() => compClass = typeof(CompAetherBudding);
    }

    public class CompAetherBudding : ThingComp
    {
        private int nextBudTick;
        public CompProperties_AetherBudding Props => (CompProperties_AetherBudding)props;

        public override void PostExposeData()
        {
            base.PostExposeData();
            Scribe_Values.Look(ref nextBudTick, "TM_AB_nextBudTick", 0);
        }

        public override void CompTickRare()
        {
            base.CompTickRare();
            if (parent is not Pawn pawn || !pawn.Spawned || pawn.Dead || pawn.Downed || pawn.Map == null) return;
            int now = Find.TickManager?.TicksGame ?? 0;
            if (nextBudTick == 0) { nextBudTick = now + Props.intervalTicks; return; }
            if (now < nextBudTick) return;
            nextBudTick = now + Props.intervalTicks;
            if (pawn.needs?.food != null && pawn.needs.food.CurLevelPercentage < 0.45f) return;
            TryBud(pawn);
        }

        public Pawn TryBud(Pawn pawn)
        {
            Map map = pawn?.Map;
            if (map == null) return null;
            if (Props.minAetherDensity > 0f)
            {
                var flow = MapComponent_AetherFlow.For(map);
                if (flow == null || flow.SampleCell(pawn.Position).Density < Props.minAetherDensity) return null;
            }
            PawnKindDef kind = DefDatabase<PawnKindDef>.GetNamedSilentFail(Props.pawnKindDefName) ?? pawn.kindDef;
            int count = 0;
            var all = map.mapPawns?.AllPawnsSpawned;
            if (all != null)
            {
                for (int i = 0; i < all.Count; i++)
                    if (all[i]?.kindDef == kind && ++count >= Props.maxOnMap) return null;
            }
            Pawn child = PawnGenerator.GeneratePawn(new PawnGenerationRequest(
                kind, pawn.Faction, PawnGenerationContext.NonPlayer,
                forceGenerateNewPawn: true, developmentalStages: DevelopmentalStage.Newborn));
            if (child == null) return null;
            GenSpawn.Spawn(child, CellFinder.RandomClosewalkCellNear(pawn.Position, map, 2), map, WipeMode.Vanish);
            FleckMaker.ThrowDustPuffThick(pawn.Position.ToVector3Shifted(), map, 1.1f, new Color(0.75f, 0.4f, 0.95f));
            return child;
        }
    }

    // ==================== Spore Pod Reproduction (Mandragora Hound) ====================
    public class CompProperties_SporeBloom : CompProperties
    {
        public string podDefName = "TM_AB_MandrakePod";
        public int count = 1;
        public CompProperties_SporeBloom() => compClass = typeof(CompSporeBloom);
    }

    public class CompSporeBloom : ThingComp
    {
        public CompProperties_SporeBloom Props => (CompProperties_SporeBloom)props;

        public override void Notify_Killed(Map prevMap, DamageInfo? dinfo = null)
        {
            base.Notify_Killed(prevMap, dinfo);
            if (prevMap == null) return;
            ThingDef podDef = DefDatabase<ThingDef>.GetNamedSilentFail(Props.podDefName);
            if (podDef == null) return;
            Thing pod = ThingMaker.MakeThing(podDef);
            pod.stackCount = Math.Max(1, Props.count);
            GenPlace.TryPlaceThing(pod, parent.Position, prevMap, ThingPlaceMode.Near);
            FleckMaker.ThrowDustPuffThick(parent.Position.ToVector3Shifted(), prevMap, 1.0f, new Color(0.45f, 0.78f, 0.35f));
        }
    }

    public class CompProperties_MandrakePod : CompProperties
    {
        public string pawnKindDefName = "AB_MandrakeHound";
        public int sproutTicks = 180000; // ~3 days
        public CompProperties_MandrakePod() => compClass = typeof(CompMandrakePod);
    }

    public class CompMandrakePod : ThingComp
    {
        private int ageTicks;
        public CompProperties_MandrakePod Props => (CompProperties_MandrakePod)props;

        public override void PostExposeData()
        {
            base.PostExposeData();
            Scribe_Values.Look(ref ageTicks, "TM_AB_podAgeTicks", 0);
        }

        public override void CompTickRare()
        {
            base.CompTickRare();
            if (!parent.Spawned || parent.Map == null) return;
            TerrainDef terrain = parent.Position.GetTerrain(parent.Map);
            if (terrain == null || terrain.fertility <= 0.1f) return;
            ageTicks += 250;
            if (ageTicks < Props.sproutTicks) return;
            PawnKindDef kind = DefDatabase<PawnKindDef>.GetNamedSilentFail(Props.pawnKindDefName);
            if (kind == null) return;
            Map map = parent.Map;
            IntVec3 pos = parent.Position;
            parent.SplitOff(1).Destroy(DestroyMode.Vanish);
            Pawn pup = PawnGenerator.GeneratePawn(new PawnGenerationRequest(
                kind, null, PawnGenerationContext.NonPlayer,
                forceGenerateNewPawn: true, developmentalStages: DevelopmentalStage.Newborn));
            if (pup != null)
            {
                GenSpawn.Spawn(pup, pos, map, WipeMode.Vanish);
                FleckMaker.ThrowDustPuffThick(pos.ToVector3Shifted(), map, 1.0f, new Color(0.45f, 0.78f, 0.35f));
            }
        }

        public override string CompInspectStringExtra()
        {
            int pct = Mathf.Clamp(Mathf.RoundToInt(100f * ageTicks / Math.Max(1, Props.sproutTicks)), 0, 100);
            return "TM_AB_PodProgress".Translate(pct);
        }
    }

    // ==================== Phoenix Ash-Egg Rebirth ====================
    public class CompProperties_PhoenixRebirthEgg : CompProperties
    {
        public string eggDefName = "TM_AB_Egg_AB_Phoenix";
        public int cooldownDays = 15;
        public CompProperties_PhoenixRebirthEgg() => compClass = typeof(CompPhoenixRebirthEgg);
    }

    public class CompPhoenixRebirthEgg : ThingComp
    {
        private int lastRebirthTick = -9999999;
        public CompProperties_PhoenixRebirthEgg Props => (CompProperties_PhoenixRebirthEgg)props;

        public override void PostExposeData()
        {
            base.PostExposeData();
            Scribe_Values.Look(ref lastRebirthTick, "TM_AB_phoenixLastRebirth", -9999999);
        }

        public override void Notify_Killed(Map prevMap, DamageInfo? dinfo = null)
        {
            base.Notify_Killed(prevMap, dinfo);
            if (prevMap == null) return;
            int now = Find.TickManager?.TicksGame ?? 0;
            if (now - lastRebirthTick < Props.cooldownDays * 60000) return;
            lastRebirthTick = now;
            ThingDef eggDef = DefDatabase<ThingDef>.GetNamedSilentFail(Props.eggDefName);
            if (eggDef == null) return;
            Thing egg = ThingMaker.MakeThing(eggDef);
            GenPlace.TryPlaceThing(egg, parent.Position, prevMap, ThingPlaceMode.Near);
            FleckMaker.ThrowFireGlow(parent.Position.ToVector3Shifted(), prevMap, 1.6f);
        }
    }
}
