using System.Collections.Generic;
using System.IO;
using System.Text.RegularExpressions;
using Ironhide.Localization;
using LokrModAPI;

namespace LokrCharacterLoader.CustomRigs
{
	/// <summary>Feeds each LokrLab Adventure project's own <c>localizations/&lt;suffix&gt;.txt</c> into CharacterAPI's localization event, so a translated atlas brief (<c>ADVENTURE_BRIEF_&lt;id&gt;_TITLE</c>/<c>_DESCRIPTION</c>) shows for a player who only has LokrCharacterLoader installed.</summary>
	/// <remarks>
	/// Same shape as <see cref="EncounterLabContentLoader"/> right above it -- see that class's own
	/// remarks for why this lives here rather than in LokrLab, and why no legacy-root fallback is
	/// needed (this convention only ever existed under <c>localizations/</c>).
	/// </remarks>
	internal static class AdventureLabContentLoader
	{
		private const string Category = "LokrAdventureLab";

		/// <summary>Subscribes to CharacterAPI.ContributingLocalization.</summary>
		internal static void RegisterDefaults()
		{
			CharacterAPI.ContributingLocalization += OnContributingLocalization;
		}

		/// <summary>Merges each adventure folder's <c>localizations/&lt;suffix&gt;.txt</c> into the requested language.</summary>
		private static IDictionary<string, string> OnContributingLocalization(LocalizationManager.LanguageCode language)
		{
			if (!LocaleFileSuffixes.TryGetSuffix(language, out string suffix))
			{
				return null;
			}

			Dictionary<string, string> merged = null;
			Regex linePattern = new Regex("^\\s*\"(.*)\"\\s*=\\s*\"(.*)\"\\s*$");
			foreach (string adventureFolder in EnumerateAdventureFolders())
			{
				string path = Path.Combine(adventureFolder, "localizations", suffix + ".txt");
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

		private static IEnumerable<string> EnumerateAdventureFolders()
		{
			foreach ((string _, string adventureFolder) in ModAPI.Files.EnumerateCategorySubfolders(Category))
			{
				if (Directory.Exists(adventureFolder))
				{
					yield return adventureFolder;
				}
			}
		}
	}
}
