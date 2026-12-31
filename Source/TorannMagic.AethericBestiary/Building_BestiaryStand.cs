using System;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using RimWorld;
using UnityEngine;
using Verse;

namespace TorannMagic.AethericBestiary
{
    /// <summary>
    /// 1x1 Aetheric Bestiary podium. Lets players inspect all 50 creatures,
    /// their exact drops, crafting/guild uses, open the matching entry inside
    /// the internal RWoM Grimoire Wiki, and log field notes (optional Arcane
    /// Academy archive synergy via reflection).
    /// </summary>
    public class Building_BestiaryStand : Building
    {
        private const int FieldNotesCooldownTicks = 30000; // 12 in-game hours
        private int lastStudyTick = -60000;

        private static bool academyResolved;
        private static MethodInfo creditArchiveMethod;

        public int LastStudyTick => lastStudyTick;
        public bool CanLogFieldNotes => Find.TickManager != null && (Find.TickManager.TicksGame - lastStudyTick >= FieldNotesCooldownTicks);

        public override void ExposeData()
        {
            base.ExposeData();
            Scribe_Values.Look(ref lastStudyTick, "lastStudyTick", -60000);
        }

        private static bool TryCreditAcademyArchive(Map map)
        {
            if (map == null) return false;
            if (!academyResolved)
            {
                academyResolved = true;
                Type t = AccessTools.TypeByName("TorannMagic.ArcaneAcademy.ArcaneAcademyStartup");
                creditArchiveMethod = t == null ? null : AccessTools.Method(t, "CreditArchiveOnMap", new[] { typeof(Map) });
            }
            if (creditArchiveMethod == null) return false;
            try
            {
                return creditArchiveMethod.Invoke(null, new object[] { map }) is true;
            }
            catch
            {
                return false;
            }
        }

        public bool LogFieldNotes(Pawn scholar = null, bool ignoreCooldown = false)
        {
            if (!Spawned || Map == null) return false;
            if (!ignoreCooldown && !CanLogFieldNotes)
            {
                Messages.Message("TM_AB_FieldNotesCooldown".Translate(), MessageTypeDefOf.RejectInput, false);
                return false;
            }
            lastStudyTick = Find.TickManager?.TicksGame ?? 0;

            if (scholar == null)
            {
                var cols = Map.mapPawns?.FreeColonistsSpawned;
                if (cols != null && cols.Count > 0) scholar = cols[0];
            }
            if (scholar != null && !scholar.Dead)
            {
                scholar.skills?.Learn(SkillDefOf.Intellectual, 450f, false);
                scholar.skills?.Learn(SkillDefOf.Animals, 350f, false);
            }

            bool credited = TryCreditAcademyArchive(Map);
            bool droppedCrystal = false;
            if (Rand.Chance(0.25f))
            {
                ThingDef crystalDef = DefDatabase<ThingDef>.GetNamedSilentFail("TM_ManaCrystal_Pure");
                if (crystalDef != null)
                {
                    IntVec3 dropCell = InteractionCell.InBounds(Map) ? InteractionCell : Position;
                    GenPlace.TryPlaceThing(ThingMaker.MakeThing(crystalDef), dropCell, Map, ThingPlaceMode.Near);
                    droppedCrystal = true;
                }
            }

            string msgKey = credited
                ? "TM_AB_FieldNotesArchive"
                : droppedCrystal ? "TM_AB_FieldNotesCrystal" : "TM_AB_FieldNotesDone";
            Messages.Message(msgKey.Translate(), this, MessageTypeDefOf.PositiveEvent, false);
            return true;
        }

        public override IEnumerable<Gizmo> GetGizmos()
        {
            foreach (Gizmo g in base.GetGizmos()) yield return g;
            yield return new Command_Action
            {
                defaultLabel = "TM_AB_OpenBestiary".Translate(),
                defaultDesc = "TM_AB_OpenBestiaryDesc".Translate(),
                icon = def.uiIcon,
                action = () => Find.WindowStack.Add(new Dialog_AethericBestiary(this))
            };
            yield return new Command_Action
            {
                defaultLabel = "TM_AB_FieldNotesLabel".Translate(),
                defaultDesc = "TM_AB_FieldNotesDesc".Translate(),
                icon = TexCommand.Install,
                action = () => LogFieldNotes()
            };
        }

        public override IEnumerable<FloatMenuOption> GetFloatMenuOptions(Pawn selPawn)
        {
            foreach (FloatMenuOption opt in base.GetFloatMenuOptions(selPawn)) yield return opt;
            yield return new FloatMenuOption("TM_AB_OpenBestiary".Translate(), () =>
            {
                Find.WindowStack.Add(new Dialog_AethericBestiary(this));
            });
            if (selPawn != null && selPawn.IsColonistPlayerControlled)
            {
                yield return new FloatMenuOption("TM_AB_FieldNotesLabel".Translate(), () => LogFieldNotes(selPawn));
            }
        }

        public override string GetInspectString()
        {
            string baseStr = base.GetInspectString();
            string status = CanLogFieldNotes
                ? "TM_AB_FieldNotesReady".Translate().ToString()
                : "TM_AB_FieldNotesWait".Translate(Mathf.Max(0.1f, (FieldNotesCooldownTicks - (Find.TickManager.TicksGame - lastStudyTick)) / 2500f).ToString("F1")).ToString();
            return string.IsNullOrEmpty(baseStr) ? status : baseStr + "\n" + status;
        }
    }
}
