using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using HarmonyLib;
using RimWorld;
using UnityEngine;
using Verse;

namespace TorannMagic.AethericBestiary
{
    public class Dialog_AethericBestiary : Window
    {
        private readonly Building_BestiaryStand stand;
        private readonly List<PawnKindDef> allKinds;
        private PawnKindDef selected;
        private string search = "";
        private BestiaryAffinity? filterAffinity;
        private Vector2 listScroll;
        private Vector2 detailScroll;

        public override Vector2 InitialSize => new(980f, 680f);

        public Dialog_AethericBestiary(Building_BestiaryStand stand = null)
        {
            this.stand = stand;
            doCloseX = true;
            absorbInputAroundWindow = true;
            forcePause = false;
            allKinds = DefDatabase<PawnKindDef>.AllDefsListForReading
                .Where(k => k?.race?.GetModExtension<AethericBestiaryDefExtension>() != null)
                .OrderBy(k => (int)k.race.GetModExtension<AethericBestiaryDefExtension>().affinity)
                .ThenBy(k => k.label)
                .ToList();
            selected = allKinds.FirstOrDefault();
        }

        public override void DoWindowContents(Rect inRect)
        {
            Text.Font = GameFont.Medium;
            Widgets.Label(new Rect(inRect.x, inRect.y, inRect.width - 180f, 34f), "TM_AB_WindowTitle".Translate(allKinds.Count));
            Text.Font = GameFont.Small;

            // Search + affinity filter row
            float filterY = inRect.y + 38f;
            search = Widgets.TextField(new Rect(inRect.x, filterY, 260f, 28f), search);
            float bx = inRect.x + 270f;
            if (Widgets.ButtonText(new Rect(bx, filterY, 72f, 28f), "TM_AB_FilterAll".Translate()))
                filterAffinity = null;
            bx += 78f;
            foreach (BestiaryAffinity af in Enum.GetValues(typeof(BestiaryAffinity)))
            {
                string label = ("TM_AB_Affinity_" + af).Translate();
                Color old = GUI.color;
                if (filterAffinity == af) GUI.color = AffinityColor(af);
                if (Widgets.ButtonText(new Rect(bx, filterY, 108f, 28f), label))
                    filterAffinity = filterAffinity == af ? null : af;
                GUI.color = old;
                bx += 113f;
            }

            // Body split: left creature list, right details
            float bodyY = filterY + 38f;
            float bodyH = inRect.height - bodyY + inRect.y - 8f;
            Rect listRect = new(inRect.x, bodyY, 290f, bodyH);
            Rect detailRect = new(inRect.x + 306f, bodyY, inRect.width - 306f, bodyH);

            Widgets.DrawMenuSection(listRect);
            Widgets.DrawMenuSection(detailRect);

            var filtered = allKinds.Where(MatchesFilter).ToList();
            Rect viewRect = new(0f, 0f, listRect.width - 20f, filtered.Count * 32f);
            Widgets.BeginScrollView(listRect.ContractedBy(4f), ref listScroll, viewRect);
            for (int i = 0; i < filtered.Count; i++)
            {
                PawnKindDef k = filtered[i];
                var ext = k.race.GetModExtension<AethericBestiaryDefExtension>();
                Rect row = new(0f, i * 32f, viewRect.width, 30f);
                if (k == selected) Widgets.DrawHighlightSelected(row);
                else if (Mouse.IsOver(row)) Widgets.DrawHighlight(row);

                Color old = GUI.color;
                GUI.color = AffinityColor(ext.affinity);
                Widgets.DrawBoxSolid(new Rect(row.x + 4f, row.y + 8f, 6f, 14f), GUI.color);
                GUI.color = old;

                Widgets.Label(new Rect(row.x + 16f, row.y + 5f, row.width - 20f, 24f), k.LabelCap);
                if (Widgets.ButtonInvisible(row)) selected = k;
            }
            Widgets.EndScrollView();

            if (selected != null) DrawDetails(detailRect.ContractedBy(14f), selected);
        }

        private bool MatchesFilter(PawnKindDef k)
        {
            var ext = k.race.GetModExtension<AethericBestiaryDefExtension>();
            if (filterAffinity.HasValue && ext.affinity != filterAffinity.Value) return false;
            if (string.IsNullOrWhiteSpace(search)) return true;
            string q = search.Trim().ToLowerInvariant();
            return (k.label ?? "").ToLowerInvariant().Contains(q)
                || (k.defName ?? "").ToLowerInvariant().Contains(q)
                || (k.race.description ?? "").ToLowerInvariant().Contains(q);
        }

        private float lastDetailHeight = 680f;

        private void DrawDetails(Rect rect, PawnKindDef k)
        {
            var ext = k.race.GetModExtension<AethericBestiaryDefExtension>();
            Rect content = new(0f, 0f, rect.width - 20f, Mathf.Max(rect.height, lastDetailHeight));
            Widgets.BeginScrollView(rect, ref detailScroll, content);

            // Header with real creature texture
            Rect iconBox = new(0f, 0f, 108f, 108f);
            Widgets.DrawBoxSolid(iconBox, new Color(0.14f, 0.17f, 0.22f));
            Texture2D tex = k.lifeStages?.LastOrDefault()?.bodyGraphicData?.Graphic?.MatEast?.mainTexture as Texture2D;
            if (tex != null) GUI.DrawTexture(iconBox.ContractedBy(6f), tex, ScaleMode.ScaleToFit);

            Text.Font = GameFont.Medium;
            Widgets.Label(new Rect(122f, 2f, content.width - 420f, 34f), k.LabelCap);
            Text.Font = GameFont.Small;

            // Open in internal RWoM Wiki + external Web Wiki buttons
            string webUrl = ResolveBestiaryWebUrl();
            var webRect = new Rect(content.width - 126f, 4f, 122f, 30f);
            if (Widgets.ButtonText(webRect, "↗ " + "TM_AB_OpenWebWiki".Translate()))
                Application.OpenURL(webUrl);
            TooltipHandler.TipRegion(webRect, webUrl);
            if (Widgets.ButtonText(new Rect(content.width - 292f, 4f, 160f, 30f), "TM_AB_OpenInWiki".Translate()))
                OpenInWiki(k.race);

            Color old = GUI.color;
            GUI.color = AffinityColor(ext.affinity);
            Widgets.Label(new Rect(122f, 36f, content.width - 126f, 24f),
                ("TM_AB_Affinity_" + ext.affinity).Translate() + "  ·  " + ("TM_AB_Repro_" + ext.reproduction).Translate());
            GUI.color = old;

            Widgets.Label(new Rect(122f, 62f, content.width - 126f, 48f),
                $"{("TM_AB_BodySize").Translate()}: {k.race.race.baseBodySize:F2}   |   {("TM_AB_PackSize").Translate()}: {k.wildGroupSize}\n" +
                (!string.IsNullOrEmpty(ext.originKey) ? ext.originKey.Translate().ToString() : ""));

            float y = 122f;
            Widgets.Label(new Rect(0f, y, content.width, 62f), k.race.description ?? "");
            y += 66f;

            // Reproduction details
            y = DrawSectionHeader(content.width, y, "TM_AB_SectionRepro".Translate());
            string reproLine = !string.IsNullOrEmpty(ext.reproNoteKey)
                ? ext.reproNoteKey.Translate().ToString()
                : ("TM_AB_Repro_" + ext.reproduction).Translate().ToString();
            Widgets.Label(new Rect(8f, y, content.width - 12f, 30f), reproLine);
            y += 34f;

            // Drops + Uses
            y = DrawSectionHeader(content.width, y, "TM_AB_SectionDrops".Translate());
            var dropDefs = CollectDropDefs(k.race, ext);
            foreach (var (def, note) in dropDefs)
            {
                Rect dRow = new(8f, y, content.width - 12f, 28f);
                if (def.uiIcon != null) GUI.DrawTexture(new Rect(dRow.x, dRow.y + 2f, 24f, 24f), def.uiIcon, ScaleMode.ScaleToFit);
                Widgets.Label(new Rect(dRow.x + 30f, dRow.y + 4f, dRow.width - 70f, 24f), $"{def.LabelCap} — {note}");
                Widgets.InfoCardButton(dRow.width - 28f, dRow.y + 2f, def);
                y += 29f;
            }
            y += 6f;

            y = DrawSectionHeader(content.width, y, "TM_AB_SectionUses".Translate());
            var uses = CollectUses(dropDefs.Select(x => x.def).Distinct().ToList());
            if (uses.Count == 0)
                Widgets.Label(new Rect(8f, y, content.width - 12f, 24f), "TM_AB_UsesFallback".Translate());
            else
            {
                foreach (string u in uses.Take(10))
                {
                    Widgets.Label(new Rect(8f, y, content.width - 12f, 22f), "• " + u);
                    y += 22f;
                }
            }
            y += 8f;

            // Biomes
            y = DrawSectionHeader(content.width, y, "TM_AB_SectionBiomes".Translate());
            var biomeLines = DefDatabase<BiomeDef>.AllDefsListForReading
                .Select(b => new { b, rec = b != null ? b.CommonalityOfAnimal(k) : 0f })
                .Where(x => x.rec > 0f)
                .OrderByDescending(x => x.rec)
                .Select(x => $"{x.b.LabelCap} ({x.rec:F2})")
                .ToList();
            string biomesText = biomeLines.Count > 0 ? string.Join(", ", biomeLines) : "TM_AB_BiomesNone".Translate().ToString();
            float bh = Text.CalcHeight(biomesText, content.width - 16f);
            Widgets.Label(new Rect(8f, y, content.width - 16f, bh + 4f), biomesText);
            lastDetailHeight = y + bh + 20f;

            Widgets.EndScrollView();
        }

        private static float DrawSectionHeader(float width, float y, string title)
        {
            Text.Font = GameFont.Small;
            Color old = GUI.color;
            GUI.color = new Color(0.95f, 0.78f, 0.36f);
            Widgets.Label(new Rect(0f, y, width, 24f), title);
            GUI.color = old;
            Widgets.DrawLineHorizontal(0f, y + 22f, width);
            return y + 28f;
        }

        private static List<(ThingDef def, string note)> CollectDropDefs(ThingDef race, AethericBestiaryDefExtension ext)
        {
            var result = new List<(ThingDef, string)>();
            if (race.race.meatDef != null)
                result.Add((race.race.meatDef, $"x{Mathf.RoundToInt(race.race.baseBodySize * 45f)}"));
            if (race.race.leatherDef != null)
                result.Add((race.race.leatherDef, $"x{Mathf.RoundToInt(race.race.baseBodySize * 28f)}"));
            if (race.butcherProducts != null)
            {
                foreach (var tc in race.butcherProducts)
                    if (tc?.thingDef != null) result.Add((tc.thingDef, $"x{tc.count}"));
            }
            if (!string.IsNullOrEmpty(ext.eggDefName))
            {
                ThingDef egg = DefDatabase<ThingDef>.GetNamedSilentFail(ext.eggDefName);
                if (egg != null) result.Add((egg, "TM_AB_DropEgg".Translate()));
            }
            return result;
        }

        private static List<string> CollectUses(List<ThingDef> drops)
        {
            var uses = new List<string>();
            if (drops.Count == 0) return uses;

            if (drops.Any(d => d.IsMeat)) uses.Add("TM_AB_UseCook".Translate());
            if (drops.Any(d => d.IsLeather)) uses.Add("TM_AB_UseLeather".Translate());
            if (drops.Any(d => d.defName == "TM_AB_AetherBone")) uses.Add("TM_AB_UseBones".Translate());
            if (ModsConfig.IsActive("huginn.rwom.aethertrade")) uses.Add("TM_AB_UseTrade".Translate());

            foreach (RecipeDef r in DefDatabase<RecipeDef>.AllDefsListForReading)
            {
                if (r?.ingredients == null || r.products == null || r.products.Count == 0) continue;
                bool matched = r.ingredients.Any(ing => ing?.filter != null && drops.Any(d => ing.filter.Allows(d)));
                if (matched) uses.Add(r.LabelCap.ToString());
                if (uses.Count >= 10) break;
            }
            return uses.Distinct().ToList();
        }

        private static string ResolveBestiaryWebUrl()
        {
            string folder = LanguageDatabase.activeLanguage?.folderName ?? "English";
            string lang = folder switch
            {
                "Russian" => "ru",
                "ChineseSimplified" => "zh",
                "Japanese" => "ja",
                "Portuguese" => "pt",
                "PortugueseBrazilian" => "pt-BR",
                "Spanish" => "es",
                "Turkish" => "tr",
                "Ukrainian" => "uk",
                _ => "en"
            };
            return $"https://kelnmaari.github.io/RWoM-Wiki/#/{lang}/bestiary";
        }

        private static void OpenInWiki(ThingDef race)
        {
            try
            {
                Type winType = AccessTools.TypeByName("TorannMagic.Window_TMGrimoire");
                Type guideType = AccessTools.TypeByName("TorannMagic.Window_TMGrimoire+PathGuide");
                Type secEnum = AccessTools.TypeByName("TorannMagic.WikiSection");
                if (winType == null || guideType == null || secEnum == null) return;

                Pawn p = Find.Selector?.SingleSelectedThing as Pawn ?? PawnsFinder.AllMaps_FreeColonistsSpawned.FirstOrDefault();
                object grimoire = p != null ? Activator.CreateInstance(winType, p) : null;
                ConstructorInfo ctor = guideType.GetConstructor(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, new[] { winType }, null);
                Window guide = ctor?.Invoke(new[] { grimoire }) as Window;
                if (guide == null) return;

                Find.WindowStack.Add(guide);
                MethodInfo nav = AccessTools.Method(guideType, "NavigateTo", new[] { secEnum, typeof(string), typeof(bool) });
                if (nav != null)
                {
                    object bestiarySec = Enum.Parse(secEnum, "Bestiary");
                    string entryId = race != null ? "bestiary:" + race.defName : null;
                    nav.Invoke(guide, new[] { bestiarySec, entryId, false });
                }
            }
            catch (Exception ex)
            {
                Log.Warning($"[RWoM: Aetheric Bestiary] Could not open RWoM Wiki: {ex.Message}");
            }
        }

        private static Color AffinityColor(BestiaryAffinity af) => af switch
        {
            BestiaryAffinity.Pure => new Color(0.36f, 0.88f, 0.90f),
            BestiaryAffinity.Anima => new Color(0.49f, 0.88f, 0.50f),
            BestiaryAffinity.Wild => new Color(1.00f, 0.62f, 0.37f),
            BestiaryAffinity.Necrotic => new Color(0.62f, 0.53f, 0.78f),
            BestiaryAffinity.Void => new Color(0.82f, 0.42f, 1.00f),
            _ => Color.white
        };
    }
}
