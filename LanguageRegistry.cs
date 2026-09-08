using System;
using System.Collections.Generic;
using Ironhide.Localization;

namespace LokrCharacterLoader
{
	/// <summary>A language the base game does not ship, to be registered via <see cref="CharacterAPI.RegisterLanguage"/> so it becomes selectable/loadable alongside the 16 built-in <see cref="LocalizationManager.LanguageCode"/> values.</summary>
	/// <remarks>
	/// See docs/roadmaps/not-started/custom-languages.md for the full design. Only <see cref="Id"/>
	/// is required -- <see cref="Suffix"/> and <see cref="DisplayName"/> default from it.
	/// </remarks>
	public sealed class LanguageDefinition
	{
		/// <summary>Stable machine id, e.g. "UK" for Ukrainian -- used for the picker's <c>LANGUAGE_&lt;Id&gt;_NAME</c> loc key and as the default file suffix. Not shown to the player directly.</summary>
		public string Id;

		/// <summary>File-suffix convention this language's content uses: <c>Mods/*/Localization/*_&lt;Suffix&gt;.txt</c> and Lab project <c>localizations/&lt;Suffix&gt;.txt</c> -- e.g. "uk". Defaults to a lowercased <see cref="Id"/> when left null/empty.</summary>
		public string Suffix;

		/// <summary>Native display name shown on the Options language button, e.g. "Українська" -- also this language's default <c>LANGUAGE_&lt;Id&gt;_NAME</c> contribution, overridable by a real translation file defining that same key. Defaults to <see cref="Id"/> when left null/empty.</summary>
		public string DisplayName;

		/// <summary>Device culture names (lowercase, e.g. "uk", "uk-ua") that should default a matching OS/UI culture into this language -- merged into <c>LocalizationManager.cultureInfoMapping</c>. May be null.</summary>
		public IReadOnlyList<string> Cultures;

		/// <summary>Vanilla <see cref="LocalizationManager.LanguageCode"/> name (e.g. "RU") whose font config this language borrows, since it has no <c>LocalizationFontAsset</c> config of its own. Null, empty, or an unrecognized name falls back to English's config.</summary>
		public string FontBorrow;

		/// <summary>The <see cref="LocalizationManager.LanguageCode"/> this definition was assigned by <see cref="LanguageRegistry.Register"/> -- an int outside the base game's 16-value enum, stable for this <see cref="Id"/> for the process lifetime.</summary>
		public LocalizationManager.LanguageCode Code { get; internal set; }
	}

	/// <summary>Registers and resolves languages beyond the base game's 16 -- backs <see cref="CharacterAPI.RegisterLanguage"/>. See <see cref="LanguageDefinition"/>'s own remarks and the Harmony patches in Patches/LanguageRegistryPatches.cs that keep every closed vanilla surface in sync with this registry.</summary>
	/// <remarks>
	/// <see cref="LocalizationManager.LanguageCode"/> is a closed 16-value enum (0-15 in the
	/// decompiled source, with <c>EN_GB</c>/<c>FR_CA</c> declared last) -- a 17th language cannot be a
	/// new named member, only an unused underlying int. This class assigns each registered
	/// definition one of those unused ints (starting comfortably above the vanilla range) and lets
	/// every other consumer -- <c>LocalizationManagerPatches</c>, the Lab locale chips, the Options
	/// picker -- treat it exactly like a real <c>LanguageCode</c> from then on.
	///
	/// Deliberately does NOT patch the Options picker's confirm callback or
	/// <c>UserSettings.Language</c>: <c>Enum.ToString()</c>/<c>Enum.TryParse</c> already round-trip an
	/// undefined enum value's raw underlying int transparently (a documented .NET behavior, not a
	/// LoKR-specific quirk), so persisting and re-selecting a registered language works with zero
	/// changes to either of those vanilla classes.
	/// </remarks>
	internal static class LanguageRegistry
	{
		/// <summary>First <see cref="LocalizationManager.LanguageCode"/> int a registered language can be assigned -- comfortably above the vanilla enum's highest defined value (<c>FR_CA</c> = 15), leaving room without ever colliding.</summary>
		private const int FirstCustomCode = 1000;

		private static readonly Dictionary<string, LanguageDefinition> byId = new Dictionary<string, LanguageDefinition>(StringComparer.OrdinalIgnoreCase);
		private static readonly Dictionary<LocalizationManager.LanguageCode, LanguageDefinition> byCode = new Dictionary<LocalizationManager.LanguageCode, LanguageDefinition>();
		private static int nextCode = FirstCustomCode;

		/// <summary>Every registered language, in registration order.</summary>
		internal static IEnumerable<LanguageDefinition> All => byId.Values;

		/// <summary>Registers (or replaces) a language definition by <see cref="LanguageDefinition.Id"/>, assigning it a stable <see cref="LocalizationManager.LanguageCode"/> the first time that id is seen. A later registration of the same id replaces the definition but keeps the same assigned code, and wins over the earlier one -- matching every other last-wins content convention in this assembly (unit defs, roster, abilities).</summary>
		internal static void Register(LanguageDefinition definition)
		{
			if (definition == null || string.IsNullOrEmpty(definition.Id))
			{
				LokrCharacterLoaderPlugin.Log.LogWarning("LanguageRegistry: ignoring a language definition with no Id.");
				return;
			}

			if (string.IsNullOrEmpty(definition.Suffix))
			{
				definition.Suffix = definition.Id.ToLowerInvariant();
			}
			if (string.IsNullOrEmpty(definition.DisplayName))
			{
				definition.DisplayName = definition.Id;
			}

			if (byId.TryGetValue(definition.Id, out LanguageDefinition existing))
			{
				definition.Code = existing.Code;
				LokrCharacterLoaderPlugin.Log.LogInfo("LanguageRegistry: replacing language '" + definition.Id + "' (already registered).");
			}
			else
			{
				definition.Code = (LocalizationManager.LanguageCode)nextCode;
				nextCode++;
			}

			byId[definition.Id] = definition;
			byCode[definition.Code] = definition;
		}

		/// <summary>Looks up a registered language's definition by its assigned code. False for any vanilla code (those are never registered here).</summary>
		internal static bool TryGetDefinition(LocalizationManager.LanguageCode code, out LanguageDefinition definition) =>
			byCode.TryGetValue(code, out definition);

		/// <summary>Looks up a registered language's file suffix by its assigned code -- consulted by <c>LocaleFileSuffixes</c> and <c>LocalizationManagerPatches.LanguageMapping</c> as the fallback once the vanilla 16-case switch misses.</summary>
		internal static bool TryGetSuffix(LocalizationManager.LanguageCode code, out string suffix)
		{
			if (byCode.TryGetValue(code, out LanguageDefinition definition))
			{
				suffix = definition.Suffix;
				return true;
			}
			suffix = null;
			return false;
		}

		/// <summary>Resolves which vanilla <see cref="LocalizationManager.LanguageCode"/> a definition's font config should be read from -- <see cref="LanguageDefinition.FontBorrow"/> if it names a real vanilla language, else English.</summary>
		internal static LocalizationManager.LanguageCode ResolveFontCode(LanguageDefinition definition)
		{
			if (!string.IsNullOrEmpty(definition.FontBorrow)
				&& Enum.TryParse(definition.FontBorrow, true, out LocalizationManager.LanguageCode parsed))
			{
				return parsed;
			}
			return LocalizationManager.LanguageCode.EN;
		}
	}
}
