using System.Collections.Generic;
using Verse;

namespace TorannMagic.AethericBestiary
{
    public enum BestiaryAffinity
    {
        Pure,
        Anima,
        Wild,
        Necrotic,
        Void
    }

    public enum BestiaryReproduction
    {
        Viviparous,
        Oviparous,
        CorpseParasite,
        BuddingFission,
        SporeBloom
    }

    public class AethericBestiaryDefExtension : DefModExtension
    {
        public BestiaryAffinity affinity = BestiaryAffinity.Pure;
        public BestiaryReproduction reproduction = BestiaryReproduction.Viviparous;
        public string originKey;
        public string reproNoteKey;
        public string tradeCategory;
        public string specialDropDefName;
        public int specialDropCount = 1;
        public string boneDropDefName;
        public int boneDropCount = 0;
        public string eggDefName;
        public float fallbackWeight = 0.03f;
        public List<string> fallbackBiomes; // Cold, Temperate, Swamp, Arid, Tropical, Underground
    }
}
