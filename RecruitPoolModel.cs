using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using LokrModAPI.Serialization;

namespace LokrCharacterLoader
{
	/// <summary>Which taverns a character is recruitable at.</summary>
	internal enum RecruitMode
	{
		/// <summary>Recruitable everywhere. Uses <see cref="RecruitConfig.Properties"/> as the one shared property set.</summary>
		All = 0,

		/// <summary>Recruitable only at the listed taverns, each with its own property set.</summary>
		Whitelist = 1,

		/// <summary>Recruitable everywhere except the listed tavern ids. Uses <see cref="RecruitConfig.Properties"/> as the shared property set.</summary>
		Blacklist = 2
	}

	/// <summary>One recruit-offer's authorable data. adventure-creator.md Phase 6 (locked 2026-08-18).</summary>
	internal sealed class RecruitPropertySet
	{
		/// <summary>Greeting/flavor line shown when talking to this recruit. Optional.</summary>
		internal string DialogText = string.Empty;

		/// <summary>Gold (guild loot) cost. 0 is free, matching vanilla's current (unintentional) behavior.</summary>
		internal int GoldCost;

		/// <summary>Gem cost, same shape as <see cref="GoldCost"/> on the alternate currency.</summary>
		internal int GemCost;

		/// <summary>Achievement id gating this offer. Empty means always available (subject to <see cref="RequiresHeroTag"/>).</summary>
		internal string UnlockAchievement = string.Empty;

		/// <summary>Only offered once the player has recruited a hero matching this tag. Empty means no gate.</summary>
		internal string RequiresHeroTag = string.Empty;

		/// <summary>Relative likelihood of being one of the randomly-offered options at a visit. Default 1 (equal weight).</summary>
		internal float Weight = 1f;

		/// <summary>Response label for the "talk to this recruit" line (e.g. "Talk to the knight."). Empty falls back to a generic label.</summary>
		internal string TalkLabel = string.Empty;

		/// <summary>Response label for the final "recruit them" choice (e.g. "Recruit her."). Empty falls back to a generic label.</summary>
		internal string RecruitLabel = string.Empty;

		internal RecruitPropertySet Clone()
		{
			return new RecruitPropertySet
			{
				DialogText = DialogText,
				GoldCost = GoldCost,
				GemCost = GemCost,
				UnlockAchievement = UnlockAchievement,
				RequiresHeroTag = RequiresHeroTag,
				Weight = Weight,
				TalkLabel = TalkLabel,
				RecruitLabel = RecruitLabel
			};
		}
	}

	/// <summary>One tavern entry in a <see cref="RecruitMode.Whitelist"/> config -- a tavern id plus its own property set.</summary>
	internal sealed class RecruitTavernEntry
	{
		/// <summary>Vanilla quest id (e.g. <c>TavernNew</c>) or a Lab-authored Recruit-kind node's own node id -- there is no separate tavern-id registry.</summary>
		internal string TavernId = string.Empty;

		internal RecruitPropertySet Properties = new RecruitPropertySet();
	}

	/// <summary>
	/// A character's <c>"recruit"</c> block -- optional JSON riding on the existing
	/// <c>legend_*.json</c>/<c>companion_*.json</c> roster-contribution convention
	/// (<see cref="CharacterAPI.RosterBuilder.AddLegend"/>/<c>AddCompanion</c>). Ignored by
	/// vanilla's own <c>HeroRosterConfig</c> parse (JsonUtility silently drops unknown keys), read
	/// separately by <see cref="RecruitPoolRegistry"/>.
	/// </summary>
	internal sealed class RecruitConfig
	{
		internal RecruitMode Mode = RecruitMode.All;

		/// <summary>
		/// The id <c>HeroManager.CreateHero</c> needs (vanilla's own <c>ShowTeamManage</c> candidate
		/// argument). Confirmed 2026-08-18, the hard way, in-game: this is <em>not</em> always the
		/// same string as the roster <c>"id"</c> this block rides on -- vanilla's own data has both
		/// namespaces for the same hero (e.g. roster id <c>"OrcCleaver"</c>, matching
		/// <c>UnitDefinition.uniqueId</c> and used by <c>HeroRosterManager</c>'s own level/rank
		/// lookups, vs. archetype id <c>"MinionOrcCleaver"</c>, the <c>Balance/UnitDefinitions</c> KV
		/// key <c>CreateHero</c>/<c>ShowTeamManage</c> actually need). Empty falls back to the roster
		/// id -- correct by construction for a brand-new custom hero, where a modder naturally uses
		/// one consistent id everywhere; only needs setting when reusing an existing vanilla hero
		/// whose two ids happen to differ.
		/// </summary>
		internal string ArchetypeId = string.Empty;

		/// <summary>
		/// The tag <c>CinematicMapHelper.HeroByTag</c> checks to decide whether this hero has
		/// already joined the party (vanilla's own "is this recruit still available" gate --
		/// e.g. the orc cleaver's own <c>cinematicTags</c> entry <c>"OrcCleaver"</c>). Empty falls
		/// back to <see cref="ArchetypeId"/>-or-heroId, correct by construction for a brand-new
		/// custom hero that tags itself with its own id; only needs setting when the character's
		/// own tag differs.
		/// </summary>
		internal string RecruitCheckTag = string.Empty;

		/// <summary>Shared property set. Used when <see cref="Mode"/> is <see cref="RecruitMode.All"/> or <see cref="RecruitMode.Blacklist"/>.</summary>
		internal RecruitPropertySet Properties = new RecruitPropertySet();

		/// <summary>Per-tavern entries. Used only when <see cref="Mode"/> is <see cref="RecruitMode.Whitelist"/>.</summary>
		internal List<RecruitTavernEntry> Taverns = new List<RecruitTavernEntry>();

		/// <summary>Excluded tavern ids. Used only when <see cref="Mode"/> is <see cref="RecruitMode.Blacklist"/>.</summary>
		internal List<string> ExcludedTavernIds = new List<string>();

		/// <summary>Parses a <c>"recruit": { ... }</c> block's inner text (without the outer key). Never fails -- unrecognized/missing fields fall back to defaults.</summary>
		internal static RecruitConfig Parse(string block)
		{
			RecruitConfig config = new RecruitConfig();
			if (string.IsNullOrWhiteSpace(block))
			{
				return config;
			}

			string mode = ReadString(block, "mode");
			config.Mode = ParseMode(mode);
			config.ArchetypeId = ReadString(block, "archetypeId");
			config.RecruitCheckTag = ReadString(block, "recruitCheckTag");
			config.Properties = ParsePropertiesBlock(block, "properties") ?? new RecruitPropertySet();

			string taversBlock = ExtractArrayBody(block, "taverns");
			if (taversBlock != null)
			{
				foreach (string entryText in SplitTopObjects(taversBlock))
				{
					string tavernId = ReadString(entryText, "tavernId");
					if (string.IsNullOrWhiteSpace(tavernId))
					{
						continue;
					}

					config.Taverns.Add(new RecruitTavernEntry
					{
						TavernId = tavernId.Trim(),
						Properties = ParsePropertiesBlock(entryText, "properties") ?? new RecruitPropertySet()
					});
				}
			}

			string excludedBlock = ExtractArrayBody(block, "excludedTavernIds");
			if (excludedBlock != null)
			{
				foreach (Match match in StringArrayItemPattern.Matches(excludedBlock))
				{
					string value = Unescape(match.Groups[1].Value);
					if (!string.IsNullOrWhiteSpace(value))
					{
						config.ExcludedTavernIds.Add(value.Trim());
					}
				}
			}

			return config;
		}

		/// <summary>Serializes to a <c>"recruit": { ... }</c> block, including the key.</summary>
		internal string ToJson()
		{
			StringBuilder json = new StringBuilder();
			json.Append("\"recruit\": {");
			json.Append("\"mode\": \"").Append(ModeToString(Mode)).Append("\"");
			if (!string.IsNullOrEmpty(ArchetypeId))
			{
				json.Append(", \"archetypeId\": \"").Append(TextEscaping.JsonEscape(ArchetypeId)).Append("\"");
			}

			if (!string.IsNullOrEmpty(RecruitCheckTag))
			{
				json.Append(", \"recruitCheckTag\": \"").Append(TextEscaping.JsonEscape(RecruitCheckTag)).Append("\"");
			}

			if (Mode == RecruitMode.All || Mode == RecruitMode.Blacklist)
			{
				json.Append(", ").Append(WritePropertiesBlock("properties", Properties));
			}

			if (Mode == RecruitMode.Whitelist && Taverns != null && Taverns.Count > 0)
			{
				json.Append(", \"taverns\": [");
				for (int i = 0; i < Taverns.Count; i++)
				{
					RecruitTavernEntry entry = Taverns[i];
					if (entry == null || string.IsNullOrWhiteSpace(entry.TavernId))
					{
						continue;
					}

					if (i > 0)
					{
						json.Append(", ");
					}

					json.Append("{ \"tavernId\": \"").Append(TextEscaping.JsonEscape(entry.TavernId)).Append("\", ")
						.Append(WritePropertiesBlock("properties", entry.Properties)).Append(" }");
				}

				json.Append("]");
			}

			if (Mode == RecruitMode.Blacklist && ExcludedTavernIds != null && ExcludedTavernIds.Count > 0)
			{
				json.Append(", \"excludedTavernIds\": [");
				for (int i = 0; i < ExcludedTavernIds.Count; i++)
				{
					if (i > 0)
					{
						json.Append(", ");
					}

					json.Append("\"").Append(TextEscaping.JsonEscape(ExcludedTavernIds[i])).Append("\"");
				}

				json.Append("]");
			}

			json.Append("}");
			return json.ToString();
		}

		private static string WritePropertiesBlock(string key, RecruitPropertySet properties)
		{
			properties ??= new RecruitPropertySet();
			StringBuilder json = new StringBuilder();
			json.Append("\"").Append(key).Append("\": {");
			json.Append("\"dialogText\": \"").Append(TextEscaping.JsonEscape(properties.DialogText ?? string.Empty)).Append("\"");
			json.Append(", \"goldCost\": ").Append(properties.GoldCost.ToString(CultureInfo.InvariantCulture));
			json.Append(", \"gemCost\": ").Append(properties.GemCost.ToString(CultureInfo.InvariantCulture));
			json.Append(", \"unlockAchievement\": \"").Append(TextEscaping.JsonEscape(properties.UnlockAchievement ?? string.Empty)).Append("\"");
			json.Append(", \"requiresHeroTag\": \"").Append(TextEscaping.JsonEscape(properties.RequiresHeroTag ?? string.Empty)).Append("\"");
			json.Append(", \"weight\": ").Append(properties.Weight.ToString(CultureInfo.InvariantCulture));
			json.Append(", \"talkLabel\": \"").Append(TextEscaping.JsonEscape(properties.TalkLabel ?? string.Empty)).Append("\"");
			json.Append(", \"recruitLabel\": \"").Append(TextEscaping.JsonEscape(properties.RecruitLabel ?? string.Empty)).Append("\"");
			json.Append("}");
			return json.ToString();
		}

		private static RecruitPropertySet ParsePropertiesBlock(string outerBlock, string key)
		{
			string inner = ExtractObjectBody(outerBlock, key);
			if (inner == null)
			{
				return null;
			}

			return new RecruitPropertySet
			{
				DialogText = ReadString(inner, "dialogText"),
				GoldCost = ReadInt(inner, "goldCost", 0),
				GemCost = ReadInt(inner, "gemCost", 0),
				UnlockAchievement = ReadString(inner, "unlockAchievement"),
				RequiresHeroTag = ReadString(inner, "requiresHeroTag"),
				Weight = ReadFloat(inner, "weight", 1f),
				TalkLabel = ReadString(inner, "talkLabel"),
				RecruitLabel = ReadString(inner, "recruitLabel")
			};
		}

		private static RecruitMode ParseMode(string mode)
		{
			if (string.Equals(mode, "whitelist", StringComparison.OrdinalIgnoreCase))
			{
				return RecruitMode.Whitelist;
			}

			if (string.Equals(mode, "blacklist", StringComparison.OrdinalIgnoreCase))
			{
				return RecruitMode.Blacklist;
			}

			return RecruitMode.All;
		}

		private static string ModeToString(RecruitMode mode)
		{
			switch (mode)
			{
				case RecruitMode.Whitelist:
					return "whitelist";
				case RecruitMode.Blacklist:
					return "blacklist";
				default:
					return "all";
			}
		}

		private static readonly Regex StringArrayItemPattern = new Regex("\"((?:\\\\.|[^\"\\\\])*)\"");

		private static string ReadString(string block, string key)
		{
			Match match = new Regex("\"" + Regex.Escape(key) + "\"\\s*:\\s*\"((?:\\\\.|[^\"\\\\])*)\"").Match(block);
			return match.Success ? Unescape(match.Groups[1].Value) : string.Empty;
		}

		private static int ReadInt(string block, string key, int fallback)
		{
			Match match = new Regex("\"" + Regex.Escape(key) + "\"\\s*:\\s*(-?\\d+)").Match(block);
			if (!match.Success)
			{
				return fallback;
			}

			return int.TryParse(match.Groups[1].Value, NumberStyles.Integer, CultureInfo.InvariantCulture, out int value) ? value : fallback;
		}

		private static float ReadFloat(string block, string key, float fallback)
		{
			Match match = new Regex("\"" + Regex.Escape(key) + "\"\\s*:\\s*(-?\\d+(?:\\.\\d+)?)").Match(block);
			if (!match.Success)
			{
				return fallback;
			}

			return float.TryParse(match.Groups[1].Value, NumberStyles.Float, CultureInfo.InvariantCulture, out float value) ? value : fallback;
		}

		/// <summary>Body text of the first <c>"key": { ... }</c> object found in <paramref name="block"/>, or null when absent.</summary>
		private static string ExtractObjectBody(string block, string key)
		{
			Match keyMatch = new Regex("\"" + Regex.Escape(key) + "\"\\s*:\\s*\\{").Match(block);
			if (!keyMatch.Success)
			{
				return null;
			}

			int start = block.IndexOf('{', keyMatch.Index);
			int end = FindMatchingBracket(block, start);
			if (start < 0 || end < 0)
			{
				return null;
			}

			return block.Substring(start + 1, end - start - 1);
		}

		/// <summary>Body text of the first <c>"key": [ ... ]</c> array found in <paramref name="block"/>, or null when absent.</summary>
		private static string ExtractArrayBody(string block, string key)
		{
			Match keyMatch = new Regex("\"" + Regex.Escape(key) + "\"\\s*:\\s*\\[").Match(block);
			if (!keyMatch.Success)
			{
				return null;
			}

			int start = block.IndexOf('[', keyMatch.Index);
			int end = FindMatchingBracket(block, start);
			if (start < 0 || end < 0)
			{
				return null;
			}

			return block.Substring(start + 1, end - start - 1);
		}

		private static List<string> SplitTopObjects(string arrayBody)
		{
			List<string> blocks = new List<string>();
			if (string.IsNullOrEmpty(arrayBody))
			{
				return blocks;
			}

			int depth = 0;
			int start = -1;
			bool inString = false;
			bool escape = false;
			for (int i = 0; i < arrayBody.Length; i++)
			{
				char c = arrayBody[i];
				if (inString)
				{
					if (escape)
					{
						escape = false;
					}
					else if (c == '\\')
					{
						escape = true;
					}
					else if (c == '"')
					{
						inString = false;
					}

					continue;
				}

				if (c == '"')
				{
					inString = true;
				}
				else if (c == '{')
				{
					if (depth == 0)
					{
						start = i;
					}

					depth++;
				}
				else if (c == '}')
				{
					depth--;
					if (depth == 0 && start >= 0)
					{
						blocks.Add(arrayBody.Substring(start, i - start + 1));
						start = -1;
					}
				}
			}

			return blocks;
		}

		private static int FindMatchingBracket(string text, int openIndex)
		{
			if (openIndex < 0 || openIndex >= text.Length)
			{
				return -1;
			}

			char open = text[openIndex];
			char close = open == '[' ? ']' : (open == '{' ? '}' : '\0');
			if (close == '\0')
			{
				return -1;
			}

			int depth = 0;
			bool inString = false;
			bool escape = false;
			for (int i = openIndex; i < text.Length; i++)
			{
				char c = text[i];
				if (inString)
				{
					if (escape)
					{
						escape = false;
					}
					else if (c == '\\')
					{
						escape = true;
					}
					else if (c == '"')
					{
						inString = false;
					}

					continue;
				}

				if (c == '"')
				{
					inString = true;
				}
				else if (c == open)
				{
					depth++;
				}
				else if (c == close)
				{
					depth--;
					if (depth == 0)
					{
						return i;
					}
				}
			}

			return -1;
		}

		private static string Unescape(string value)
		{
			if (string.IsNullOrEmpty(value) || value.IndexOf('\\') < 0)
			{
				return value ?? string.Empty;
			}

			StringBuilder text = new StringBuilder(value.Length);
			bool escape = false;
			foreach (char c in value)
			{
				if (!escape)
				{
					if (c == '\\')
					{
						escape = true;
					}
					else
					{
						text.Append(c);
					}

					continue;
				}

				escape = false;
				if (c == 'n')
				{
					text.Append('\n');
				}
				else if (c == 'r')
				{
					text.Append('\r');
				}
				else if (c == 't')
				{
					text.Append('\t');
				}
				else
				{
					text.Append(c);
				}
			}

			return text.ToString();
		}
	}
}
