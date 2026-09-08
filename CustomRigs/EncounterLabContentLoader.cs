using System.Collections.Generic;
using System.IO;
using System.Text.RegularExpressions;
using Ironhide.Localization;
using LokrModAPI;

namespace LokrCharacterLoader.CustomRigs
{
	/// <summary>Feeds each LokrLab Encounter project's own <c>localizations/&lt;suffix&gt;.txt</c> into CharacterAPI's localization event, so a translated cinematic comment shows for a player who only has LokrCharacterLoader installed.</summary>
	/// <remarks>
	/// Same shape as <see cref="CharacterLabContentLoader"/>/<see cref="AbilityLabContentLoader"/>
	/// right above it -- <see cref="CharacterAPI.ContributingLocalization"/> is a public
	/// multi-subscriber event and <see cref="ModAPI.Files.EnumerateCategorySubfolders"/> already
	/// scans across every installed mod folder, so this is one more ordinary participant.
	/// Encounter has no other runtime content-loading dependency on this assembly (Sandbox/Adventure
	/// Play read <c>encounter.json</c> directly from LokrLab itself) -- this loader exists purely so
	/// the loc merge, which every other Lab project type already gets, also covers Encounter's own
	/// comment translations. No legacy-root fallback is needed here (unlike Character/Ability):
	/// <c>localizations/</c> is the only convention Encounter's own loc files have ever used.
	/// </remarks>
	internal static class EncounterLabContentLoader
	{
		private const string Category = "LokrEncounterLab";

		/// <summary>Subscribes to CharacterAPI.ContributingLocalization.</summary>
		internal static void RegisterDefaults()
		{
			CharacterAPI.ContributingLocalization += OnContributingLocalization;
		}

		/// <summary>Merges each encounter folder's <c>localizations/&lt;suffix&gt;.txt</c> into the requested language.</summary>
		private static IDictionary<string, string> OnContributingLocalization(LocalizationManager.LanguageCode language)
		{
			if (!LocaleFileSuffixes.TryGetSuffix(language, out string suffix))
			{
				return null;
			}

			Dictionary<string, string> merged = null;
			Regex linePattern = new Regex("^\\s*\"(.*)\"\\s*=\\s*\"(.*)\"\\s*$");
			foreach (string encounterFolder in EnumerateEncounterFolders())
			{
				string path = Path.Combine(encounterFolder, "localizations", suffix + ".txt");
				if (!File.Exists(path))
				{
					continue;
				}

				foreach (string rawLine in File.ReadAllLines(path))
				{
					Match match = linePattern.Match(rawLine);
					if (!match.Success)
					{
						continue;
					}

					merged ??= new Dictionary<string, string>();
					merged[match.Groups[1].Value] = match.Groups[2].Value.Replace("\\\"", "\"");
				}
			}

			return merged;
		}

		private static IEnumerable<string> EnumerateEncounterFolders()
		{
			foreach ((string _, string encounterFolder) in ModAPI.Files.EnumerateCategorySubfolders(Category))
			{
				if (Directory.Exists(encounterFolder))
				{
					yield return encounterFolder;
				}
			}
		}
	}
}
