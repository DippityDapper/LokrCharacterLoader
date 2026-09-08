using System.Collections.Generic;

namespace LokrCharacterLoader
{
	/// <summary>
	/// The built-in vanilla hero pool for <c>TavernNew</c>/<c>SilveroakTavern</c>/<c>WastelandTavern</c>'s
	/// "Ask for recruits." offer -- a one-time, hand-verified port of the 17-hero list all three
	/// scripts share (<c>Official Pack/Mods/new_heroes_lib/Lua/{TavernNew,SilveroakTavern,WastelandTavern}.lua</c>),
	/// replacing <c>DialogLuaHelperLoader</c>'s Lua-authored dialogue with the same content built
	/// directly in C#. adventure-creator.md Phase 6c (2026-08-18) -- supersedes Phase 6b's text splice.
	/// </summary>
	/// <remarks>
	/// Only 12 of vanilla's 17 recruitable tags have a confirmed real roster id (cross-checked
	/// against <c>docs/character-reference/_extracted/base-game/resources/HeroRoster/HeroRoster.txt</c>,
	/// the authoritative extracted vanilla roster). <c>Enchantress</c>/<c>Necromancer</c>/<c>Cleric</c>/
	/// <c>Assassin</c>/<c>Musketeer</c> do not appear in that extraction at all (later-DLC heroes whose
	/// roster ids were not available to verify) -- deliberately left out rather than guessed, after
	/// this same session already hit one real in-game bug from a guessed roster/archetype id.
	/// Dialogue is TavernNew's exact wording, reused for SilveroakTavern (near-identical in vanilla)
	/// and WastelandTavern (vanilla's own bandit-flavored wording is not preserved -- a documented
	/// scope cut); only WastelandTavern's distinct pre-leveled ("Lvl2") archetype ids are preserved,
	/// since those are a real gameplay difference, not flavor text. Recruiting all 17 heroes is
	/// unconditionally free in the untouched vanilla scripts -- the <c>quest.results.recruitX</c>
	/// entries exist but nothing in the cinematic tree ever references them (dead code, confirmed by
	/// direct read; WastelandTavern.lua even leaves a comment noting the results were meant to be
	/// wired up and never were). Cost defaults to 0 here to avoid a live-game cost regression;
	/// per-hero cost first becomes real when a Lab project overrides one of these ids.
	/// </remarks>
	internal static class VanillaTavernRecruitCatalog
	{
		private sealed class Entry
		{
			internal string HeroId;
			internal string Tag;
			internal string Archetype;
			internal string WastelandArchetype;
			internal string VanillaOptionKey;
			internal string TalkLabel;
			internal string FlavorText;
			internal string RecruitLabel;
		}

		private static readonly Entry[] Entries =
		{
			new Entry
			{
				HeroId = "FemaleKnight", Tag = "Knight", Archetype = "MinionFemaleKnight", WastelandArchetype = "MinionFemaleKnightLvl2",
				VanillaOptionKey = "recruitKnight", TalkLabel = "Talk to the knight.", RecruitLabel = "Recruit her.",
				FlavorText = "\"I got a keen sword, a sturdy shield, and the muscles to carry them.\n\nIf you want fancy introductions, go find yourself a mage,\"\n\nsaid the knight as she sharpened her sword."
			},
			new Entry
			{
				HeroId = "Ranger", Tag = "Ranger", Archetype = "MinionRanger", WastelandArchetype = "MinionRangerLvl2",
				VanillaOptionKey = "recruitRanger", TalkLabel = "Talk to the ranger.", RecruitLabel = "Recruit him.",
				FlavorText = "\"If you're looking for an experienced woodsman with a deadly bow, look no further, I'm your guy!\"\n\nsaid the ranger, before hitting the bullseye with one of the tavern's darts."
			},
			new Entry
			{
				HeroId = "ArcaneMage", Tag = "Wizard", Archetype = "MinionArcaneMage", WastelandArchetype = "MinionArcaneMageLvl2",
				VanillaOptionKey = "recruitMage", TalkLabel = "Talk to the mage.", RecruitLabel = "Recruit him.",
				FlavorText = "\"I am well versed in the secrets of the Arcane Lore.\nThe mind and all its mysteries are my domain,\"\n\nsaid the mage, lifting his eyes from the large book he was reading."
			},
			new Entry
			{
				HeroId = "Barbarian", Tag = "Barbarian", Archetype = "MinionBarbarian", WastelandArchetype = "MinionBarbarianLvl2",
				VanillaOptionKey = "recruitBarbarian", TalkLabel = "Talk to the barbarian.", RecruitLabel = "Recruit him.",
				FlavorText = "\"The wilds give me strength of ox and legs of quick snow leopard.\nPoint me at enemy and no more enemy,\"\n\nsaid the barbarian, flexing his muscles."
			},
			new Entry
			{
				HeroId = "Bombardier", Tag = "Bombardier", Archetype = "MinionDwarfBombardier", WastelandArchetype = "MinionDwarfBombardierLvl2",
				VanillaOptionKey = "recruitBombardier", TalkLabel = "Talk to the bombardier.", RecruitLabel = "Recruit her.",
				FlavorText = "\"Oi, need some exploding done?\nTake me with ya and I'll blast the lights out of your enemies,\"\n\nsaid the dwarf bombardier, kissing the barrel of her Dwarvenfaust rifle."
			},
			new Entry
			{
				HeroId = "DarkKnight", Tag = "DarkKnight", Archetype = "MinionDarkKnight", WastelandArchetype = "MinionDarkKnightLvl2",
				VanillaOptionKey = "recruitDarkKnight", TalkLabel = "Talk to the Dark Knight.", RecruitLabel = "Recruit him.",
				FlavorText = "\"...\"\n\nThe heavily armored Dark Knight looked at us without saying a word, before standing up, ready to leave."
			},
			new Entry
			{
				HeroId = "WitchDoctor", Tag = "WitchDoctor", Archetype = "MinionWitchDoctor", WastelandArchetype = "MinionWitchDoctorLvl2",
				VanillaOptionKey = "recruitWitchDoctor", TalkLabel = "Talk to the witch doctor.", RecruitLabel = "Recruit him.",
				FlavorText = "\"Spirits say I come with you. Great things are planned for us,\"\n\nthe scrawny goblin doctor said eagerly, getting ready to join our adventure."
			},
			new Entry
			{
				HeroId = "Sasquatch", Tag = "Sasquatch", Archetype = "MinionSasquatch", WastelandArchetype = "MinionSasquatchLvl2",
				VanillaOptionKey = "recruitSasquatch", TalkLabel = "Talk to the sasquatch.", RecruitLabel = "Recruit him.",
				FlavorText = "\"Oh, I believe in you guys! Sure, I'll join your party,\"\n\nthe sasquatch said with a huge tusky smile before standing up."
			},
			new Entry
			{
				HeroId = "Tesla", Tag = "Tesla", Archetype = "MinionTesla", WastelandArchetype = "MinionTeslaLvl2",
				VanillaOptionKey = "recruitZapper", TalkLabel = "Talk to the zapper.", RecruitLabel = "Recruit him.",
				FlavorText = "\"I'm shocked it took you so long to offer me a place in your party,\"\n\nthe zapper said with a crazy smile."
			},
			new Entry
			{
				HeroId = "OrcCleaver", Tag = "OrcCleaver", Archetype = "MinionOrcCleaver", WastelandArchetype = "MinionOrcCleaverLvl2",
				VanillaOptionKey = "recruitOrcCleaver", TalkLabel = "Talk to the orc cleaver.", RecruitLabel = "Recruit him.",
				FlavorText = "\"So you want me to join you? Keep my plate and pouch full and we won't have any problems,\"\n\nthe huge orc said, getting up and picking up his gear."
			},
			new Entry
			{
				HeroId = "Sorceress", Tag = "Sorceress", Archetype = "MinionSorceress", WastelandArchetype = "MinionSorceressLvl2",
				VanillaOptionKey = "recruitSorceress", TalkLabel = "Talk to the sorceress.", RecruitLabel = "Recruit her.",
				FlavorText = "\"Sure I'll come with you, sweeties! There's still some adventuring left in me,\"\n\n said the sorceress with a warm, granny-like smile."
			},
			new Entry
			{
				HeroId = "SylvanElf", Tag = "SylvanElf", Archetype = "MinionSylvanElf", WastelandArchetype = "MinionSylvanElfLvl2",
				VanillaOptionKey = "recruitSylvanElf", TalkLabel = "Talk to the sylvan elf.", RecruitLabel = "Recruit him.",
				FlavorText = "\"You fellows look like you need a fighter with my expertise. You are lucky; I am available,\"\n\nthe elf said, showing us his spear."
			}
		};

		/// <summary>Every hero id this catalog provides a built-in offer for.</summary>
		internal static IEnumerable<string> HeroIds
		{
			get
			{
				foreach (Entry entry in Entries)
				{
					yield return entry.HeroId;
				}
			}
		}

		/// <summary>Builds the default offer list for <paramref name="tavernId"/> (archetype ids vary for WastelandTavern's pre-leveled recruits).</summary>
		internal static List<TavernRecruitOffer> BuildOffers(string tavernId)
		{
			List<TavernRecruitOffer> offers = new List<TavernRecruitOffer>(Entries.Length);
			bool wasteland = string.Equals(tavernId, "WastelandTavern", System.StringComparison.Ordinal);
			foreach (Entry entry in Entries)
			{
				offers.Add(new TavernRecruitOffer
				{
					HeroId = entry.HeroId,
					ArchetypeId = wasteland ? entry.WastelandArchetype : entry.Archetype,
					RecruitCheckTag = entry.Tag,
					TalkLabel = entry.TalkLabel,
					FlavorText = entry.FlavorText,
					RecruitLabel = entry.RecruitLabel,
					GoldCost = 0,
					GemCost = 0,
					VanillaOptionKey = entry.VanillaOptionKey
				});
			}

			return offers;
		}
	}
}
