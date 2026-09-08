using System;
using System.Collections.Generic;

namespace LokrCharacterLoader
{
	/// <summary>In-memory recruit-pool lookup, built once per roster load from every hero's optional <c>"recruit"</c> block.</summary>
	/// <remarks>
	/// adventure-creator.md Phase 6 (locked 2026-08-18) -- data-layer slice. Populated by
	/// <c>HeroRosterManagerPatches</c> alongside the existing legend/companion roster-contribution
	/// merge; nothing about the actual tavern-visit Lua runtime reads this yet (that's the generic
	/// Lua template / injection slice, not built in this pass). Deliberately a plain static registry,
	/// not an event-based builder like <see cref="CharacterAPI.RosterBuilder"/> -- the recruit block
	/// already rides on the existing <c>AddLegend</c>/<c>AddCompanion</c> JSON-fragment convention,
	/// so no new authoring surface is needed to populate it.
	/// </remarks>
	internal static class RecruitPoolRegistry
	{
		private static readonly Dictionary<string, RecruitConfig> configsByHeroId = new Dictionary<string, RecruitConfig>(StringComparer.Ordinal);

		/// <summary>One resolved recruit offer: the roster id, the id <c>CreateHero</c> actually needs, and the property set that applies at the queried tavern.</summary>
		internal readonly struct Entry
		{
			internal readonly string HeroId;
			internal readonly string ArchetypeId;
			internal readonly string RecruitCheckTag;
			internal readonly RecruitPropertySet Properties;

			internal Entry(string heroId, string archetypeId, string recruitCheckTag, RecruitPropertySet properties)
			{
				HeroId = heroId;
				ArchetypeId = archetypeId;
				RecruitCheckTag = recruitCheckTag;
				Properties = properties;
			}
		}

		/// <summary>Discards every registration. Called once per roster (re)load before re-registering.</summary>
		internal static void Clear()
		{
			configsByHeroId.Clear();
		}

		/// <summary>Registers (or replaces) a hero's recruit config. Last write for a given id wins, matching the roster merge's own same-id-replaces rule.</summary>
		internal static void Register(string heroId, RecruitConfig config)
		{
			if (string.IsNullOrWhiteSpace(heroId) || config == null)
			{
				return;
			}

			configsByHeroId[heroId.Trim()] = config;
		}

		/// <summary>Every hero id with a registered recruit config, for diagnostics/tests.</summary>
		internal static IReadOnlyCollection<string> RegisteredHeroIds => configsByHeroId.Keys;

		/// <summary>The raw config for one hero id, or null when unregistered.</summary>
		internal static RecruitConfig Get(string heroId)
		{
			if (string.IsNullOrWhiteSpace(heroId))
			{
				return null;
			}

			return configsByHeroId.TryGetValue(heroId.Trim(), out RecruitConfig config) ? config : null;
		}

		/// <summary>Every hero eligible to be offered at <paramref name="tavernId"/>, with the property set that applies there.</summary>
		internal static List<Entry> GetEligibleRecruits(string tavernId)
		{
			List<Entry> results = new List<Entry>();
			if (string.IsNullOrWhiteSpace(tavernId))
			{
				return results;
			}

			string normalizedTavernId = tavernId.Trim();
			foreach (KeyValuePair<string, RecruitConfig> pair in configsByHeroId)
			{
				RecruitPropertySet properties = ResolveForTavern(pair.Value, normalizedTavernId);
				if (properties != null)
				{
					string archetypeId = string.IsNullOrEmpty(pair.Value.ArchetypeId) ? pair.Key : pair.Value.ArchetypeId;
					string recruitCheckTag = string.IsNullOrEmpty(pair.Value.RecruitCheckTag) ? archetypeId : pair.Value.RecruitCheckTag;
					results.Add(new Entry(pair.Key, archetypeId, recruitCheckTag, properties));
				}
			}

			return results;
		}

		/// <summary>The property set that applies for <paramref name="config"/> at <paramref name="tavernId"/>, or null when not eligible there.</summary>
		internal static RecruitPropertySet ResolveForTavern(RecruitConfig config, string tavernId)
		{
			if (config == null || string.IsNullOrWhiteSpace(tavernId))
			{
				return null;
			}

			switch (config.Mode)
			{
				case RecruitMode.All:
					return config.Properties;

				case RecruitMode.Blacklist:
					if (config.ExcludedTavernIds != null)
					{
						foreach (string excluded in config.ExcludedTavernIds)
						{
							if (string.Equals(excluded, tavernId, StringComparison.Ordinal))
							{
								return null;
							}
						}
					}

					return config.Properties;

				case RecruitMode.Whitelist:
					if (config.Taverns == null)
					{
						return null;
					}

					foreach (RecruitTavernEntry entry in config.Taverns)
					{
						if (entry != null && string.Equals(entry.TavernId, tavernId, StringComparison.Ordinal))
						{
							return entry.Properties;
						}
					}

					return null;

				default:
					return null;
			}
		}
	}
}
