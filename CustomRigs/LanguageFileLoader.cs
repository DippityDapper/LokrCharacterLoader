using System;
using System.Collections.Generic;
using System.IO;
using LokrModAPI;
using SimpleJSON;

namespace LokrCharacterLoader.CustomRigs
{
	/// <summary>Scans <c>Mods/*/Languages/*.json</c> for <see cref="CharacterAPI.RegisterLanguage"/> definitions, so a translator can add a language without writing any C#.</summary>
	/// <remarks>
	/// See docs/mods-folder-structure.md's "Languages/" section and
	/// docs/roadmaps/not-started/custom-languages.md. Schema (only <c>id</c> is required):
	/// <code>
	/// {
	///   "id": "UK",
	///   "suffix": "uk",
	///   "displayName": "Українська",
	///   "cultures": ["uk", "uk-ua"],
	///   "fontBorrow": "RU"
	/// }
	/// </code>
	/// Scanned once at plugin startup, the same as every other file-convention content source in
	/// this assembly -- a language dropped in after boot needs a restart, matching
	/// <c>LocalizationManager.Load</c>'s own "runs once per language selection, restart after file
	/// changes" behavior for everything else under <c>Localization/</c>.
	/// </remarks>
	internal static class LanguageFileLoader
	{
		private const string Category = "Languages";

		/// <summary>Registers every well-formed <c>Mods/*/Languages/*.json</c> file found.</summary>
		internal static void RegisterDefaults()
		{
			foreach ((string _, string path) in ModAPI.Files.EnumerateCategoryFiles(Category, "*.json"))
			{
				TryRegisterFromFile(path);
			}
		}

		private static void TryRegisterFromFile(string path)
		{
			JSONNode root;
			try
			{
				root = JSON.Parse(File.ReadAllText(path));
			}
			catch (Exception ex)
			{
				LokrCharacterLoaderPlugin.Log.LogError("LanguageFileLoader: failed to read '" + path + "': " + ex);
				return;
			}

			if (root == null || string.IsNullOrEmpty(root["id"].Value))
			{
				LokrCharacterLoaderPlugin.Log.LogWarning("LanguageFileLoader: '" + path + "' has no \"id\" -- skipped.");
				return;
			}

			LanguageDefinition definition = new LanguageDefinition
			{
				Id = root["id"].Value,
				Suffix = root["suffix"].Value,
				DisplayName = root["displayName"].Value,
				FontBorrow = root["fontBorrow"].Value,
				Cultures = ParseCultures(root["cultures"]),
			};

			LanguageRegistry.Register(definition);
			LokrCharacterLoaderPlugin.Log.LogInfo("LanguageFileLoader: registered language '" + definition.Id + "' from '" + path + "'.");
		}

		private static IReadOnlyList<string> ParseCultures(JSONNode node)
		{
			JSONArray array = node?.AsArray;
			if (array == null)
			{
				return null;
			}

			List<string> cultures = new List<string>();
			foreach (JSONNode culture in array.Children)
			{
				if (!string.IsNullOrEmpty(culture.Value))
				{
					cultures.Add(culture.Value);
				}
			}
			return cultures;
		}
	}
}
