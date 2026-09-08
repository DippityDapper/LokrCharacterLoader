using System.Collections.Generic;
using System.IO;
using System.Text.RegularExpressions;
using Ironhide.Localization;
using LokrModAPI;

namespace LokrCharacterLoader.CustomRigs
{
	/// <summary>Feeds each LokrLab Atlas project's own <c>localizations/&lt;suffix&gt;.txt</c> into CharacterAPI's localization event, so a translated polaroid brief title/description (<c>ADVENTURE_BRIEF_&lt;id&gt;_TITLE</c>/<c>_DESCRIPTION</c>) shows for a player who only has LokrCharacterLoader installed.</summary>
	/// <remarks>
	/// Same shape as <see cref="AdventureLabContentLoader"/> -- see that class's own remarks for why
	/// this lives here rather than in LokrLab. Registered after the adventure loader so a non-empty
	/// atlas-authored brief overrides the linked adventure's own text (last-wins merge). An empty
	/// atlas title or description writes no loc line, so the adventure / vanilla string stays.
	/// </remarks>
	internal static class AtlasLabContentLoader
	{
		private const string Category = "LokrAtlasLab";

		/// <summary>Subscribes to CharacterAPI.ContributingLocalization.</summary>
		internal static void RegisterDefaults()
		{
			CharacterAPI.ContributingLocalization += OnContributingLocalization;
		}

		/// <summary>Merges each atlas folder's <c>localizations/&lt;suffix&gt;.txt</c> into the requested language.</summary>
		private static IDictionary<string, string> OnContributingLocalization(LocalizationManager.LanguageCode language)
		{
			if (!LocaleFileSuffixes.TryGetSuffix(language, out string suffix))
			{
				return null;
			}

			Dictionary<string, string> merged = null;
			Regex linePattern = new Regex("^\\s*\"(.*)\"\\s*=\\s*\"(.*)\"\\s*$");
			foreach (string atlasFolder in EnumerateAtlasFolders())
			{
				string path = Path.Combine(atlasFolder, "localizations", suffix + ".txt");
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

		private static IEnumerable<string> EnumerateAtlasFolders()
		{
			foreach ((string _, string atlasFolder) in ModAPI.Files.EnumerateCategorySubfolders(Category))
			{
				if (Directory.Exists(atlasFolder))
				{
					yield return atlasFolder;
				}
			}
		}
	}
}
