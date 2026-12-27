# RWoM: Aetheric Bestiary

50 mythic and fantasy creatures across all 5 Aether affinities (`Pure`, `Anima`, `Wild`, `Necrotic`, `Void`) for **A RimWorld of Magic: Aetheric** (`huginn.rwom.aethericbestiary`).

![Preview](About/Preview.png)

## Features
- **50 Mythic Creatures** — Pegasus, Unicorn, Griffin, Hippogriff, Qilin, Simurgh, Riftstrider Steed, Kitsune, Alkonost, Cloud Manta, Leshy-Stag, Jackalope, Phoenix, Sphinx, Briarback Boar, Mandragora Hound, Grove Tortoise, Owlbear, Moon-Hare, Selkie-Otter, Wyvern, Ember Drake, Frost Lindworm, Chimera, Manticore, Basilisk, Cockatrice, Thunderbird, Hydra, Giant Roc, Hellhound, Barrow-Bear, Carrion Beetle, Wendigo, Plague Raven, Ghoul Hyena, Kelpie, Chupacabra, Banshee Moth, Crypt Scolopendra, Void Displacer, Eye-Beast, Rift Mimic, Null Serpent, Phase Mantis, Void Jelly, Angle-Hound, Abyssal Ooze, Void Weaver, and Void Dragonet.
- **Vanilla RimWorld-Style Sprites (`E / N / S`)** — 150 directional RGBA PNG sprites (`50 × 3`) drawn to match vanilla RimWorld creatures.
- **Native Biome Spawning + Modded Fallback** — spawns in herds and packs via `wildBiomes` across Core & Odyssey biomes, with automatic fallback classification for modded biomes.
- **Diverse Reproduction** — live birth (21), fertilized eggs (19, including Phoenix ash-egg rebirth), corpse parasites laying eggs in fresh corpses (5), budding/fission (4), and spore pods (1).
- **Drops & Materials** — Aetheric meats, hides/scales/chitin with Arcane Resistance, heavy Aether bones (large/colossal), trophies, reagents, and species eggs.
- **Bestiary Stand (`TM_AB_BestiaryStand`, 1×1)** — inspect every creature, drops, dynamic "Used For" recipes/uses, biome weights, reproduction, and jump directly into the internal **RWoM Grimoire Wiki** (`WikiSection.Bestiary`).
- **9-Language Parity** — `ChineseSimplified`, `English`, `Japanese`, `Portuguese`, `PortugueseBrazilian`, `Russian`, `Spanish`, `Turkish`, `Ukrainian`.

## Ecosystem Synergy
- Registers 5 `TorannMagic.BestiaryFamilyDef` groups automatically into `GrimoireWikiBuilder.BuildBestiary`.
- Soft-integrates with **RWoM: Aether Trade & Guilds** (`huginn.rwom.aethertrade`) so `Building_GuildContractBoard` posts contracts requesting creature parts matching active `WorldComponent_AetherCurrents` fronts.

## Screenshots
See `images/` for live RimWorld 1.7 captures.
