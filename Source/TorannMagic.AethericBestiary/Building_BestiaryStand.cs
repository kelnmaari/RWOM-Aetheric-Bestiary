using System.Collections.Generic;
using RimWorld;
using Verse;

namespace TorannMagic.AethericBestiary
{
    /// <summary>
    /// 1x1 Aetheric Bestiary podium. Lets players inspect all 50 creatures,
    /// their exact drops, downstream crafting/trade uses, and open the
    /// matching entry inside the internal RWoM Grimoire Wiki.
    /// </summary>
    public class Building_BestiaryStand : Building
    {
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
        }

        public override IEnumerable<FloatMenuOption> GetFloatMenuOptions(Pawn selPawn)
        {
            foreach (FloatMenuOption opt in base.GetFloatMenuOptions(selPawn)) yield return opt;
            yield return new FloatMenuOption("TM_AB_OpenBestiary".Translate(), () =>
            {
                Find.WindowStack.Add(new Dialog_AethericBestiary(this));
            });
        }
    }
}
