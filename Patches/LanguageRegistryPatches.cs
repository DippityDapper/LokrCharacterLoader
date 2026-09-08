using System.Collections.Generic;
using HarmonyLib;
using Ironhide.Localization;

namespace LokrCharacterLoader.Patches
{
	/// <summary>Rewrites <c>LocalizationHelper.LanguageName</c>'s loc key for a <see cref="LanguageRegistry"/>-registered language so the Options picker looks up the translator-friendly <c>LANGUAGE_&lt;Id&gt;_NAME</c> instead of the raw assigned int vanilla's own <c>lang.ToString()</c> would otherwise produce (an undefined enum value's <c>ToString()</c> is just its integer, e.g. "LANGUAGE_1000_NAME").</summary>
	[HarmonyPatch(typeof(LocalizationHelper), nameof(LocalizationHelper.LanguageName))]
	internal static class LocalizationHelperLanguageNamePatch
	{
		[HarmonyPostfix]
		private static void Postfix(LocalizationManager.LanguageCode lang, ref string __result)
		{
			if (LanguageRegistry.TryGetDefinition(lang, out LanguageDefinition definition))
			{
				__result = "LANGUAGE_" + definition.Id + "_NAME";
			}
		}
	}

	/// <summary>Remaps a <see cref="LanguageRegistry"/>-registered language's code onto its borrowed vanilla font code before <c>GetConfig</c> runs, since <c>LocalizationFontAsset</c>'s cache is built only from <c>Enum.GetValues(LanguageCode)</c> and throws <c>KeyNotFoundException</c> for any code outside that fixed 16-value set.</summary>
	[HarmonyPatch(typeof(LocalizationFontAsset), nameof(LocalizationFontAsset.GetConfig), new[] { typeof(LocalizationManager.LanguageCode) })]
	internal static class LocalizationFontAssetGetConfigPatch
	{
		[HarmonyPrefix]
		private static void Prefix(ref LocalizationManager.LanguageCode languageCode)
		{
			if (LanguageRegistry.TryGetDefinition(languageCode, out LanguageDefinition definition))
			{
				languageCode = LanguageRegistry.ResolveFontCode(definition);
			}
		}
	}

	/// <summary>Merges every <see cref="LanguageRegistry"/>-registered language's device cultures into <c>cultureInfoMapping</c> right before <c>GetDefaultLanguageForDevice</c> reads it, so a matching OS/UI culture can default straight into that language.</summary>
	[HarmonyPatch(typeof(LocalizationManager), nameof(LocalizationManager.GetDefaultLanguageForDevice))]
	internal static class LocalizationManagerDefaultLanguagePatch
	{
		[HarmonyPrefix]
		private static void Prefix()
		{
			foreach (LanguageDefinition definition in LanguageRegistry.All)
			{
				if (definition.Cultures == null)
				{
					continue;
				}
				for (int i = 0; i < definition.Cultures.Count; i++)
				{
					LocalizationManager.cultureInfoMapping[definition.Cultures[i].ToLowerInvariant()] = definition.Code;
				}
			}
		}
	}

	/// <summary>Non-Harmony helpers shared by the patches above and by <see cref="LocalizationManagerPatches"/>'s replacement of <c>Load</c>.</summary>
	internal static class LanguageRegistryPatches
	{
		/// <summary>Registers the LANGUAGE_&lt;Id&gt;_NAME contributor, once, alongside every other content source.</summary>
		internal static void RegisterDefaults()
		{
			CharacterAPI.ContributingLocalization += OnContributingLocalization;
		}

		/// <summary>Contributes every registered language's picker-label key, independent of which language is currently loading -- matches vanilla's own LanguageNames resource, which lists every shipped language's name regardless of the active locale. A real translation file defining the same key (via the ordinary Mods/*/Localization/*_&lt;suffix&gt;.txt convention) overrides this default, same as any other contributed string.</summary>
		private static IDictionary<string, string> OnContributingLocalization(LocalizationManager.LanguageCode currLang)
		{
			Dictionary<string, string> extra = null;
			foreach (LanguageDefinition definition in LanguageRegistry.All)
			{
				extra ??= new Dictionary<string, string>();
				extra["LANGUAGE_" + definition.Id + "_NAME"] = definition.DisplayName;
			}
			return extra;
		}

		/// <summary>Adds every registered language to this LocalizationManager instance's own availableLanguages/fileNamesMapping, so the Options picker lists it and Load can find its file suffix. Safe to call on every Load() -- both collections are mutable despite being readonly fields, and re-adding an already-present entry is a no-op.</summary>
		internal static void SyncInto(LocalizationManager instance)
		{
			foreach (LanguageDefinition definition in LanguageRegistry.All)
			{
				instance.fileNamesMapping[definition.Code] = definition.Suffix;
				if (!instance.availableLanguages.Contains(definition.Code))
				{
					instance.availableLanguages.Add(definition.Code);
				}
			}
		}
	}
}
