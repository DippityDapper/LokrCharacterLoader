using System;
using System.Collections.Generic;
using HarmonyLib;
using Ironhide.Legends.Model.Metagame;
using Ironhide.Legends.Model.Metagame.Dialogs;
using Ironhide.Legends.Model.Metagame.Map.Quests;
using MoonSharp.Interpreter;

namespace LokrCharacterLoader.Patches
{
	/// <summary>
	/// The three Harmony patches that splice <see cref="TavernRecruitDialogBuilder"/>'s C#-native
	/// "Ask for recruits." content into vanilla's already-parsed tavern quests -- the injection
	/// layer for adventure-creator.md Phase 6c, superseding Phase 6b's Lua text splice
	/// (<c>RecruitTavernSpliceRules</c>/<c>RecruitTavernScriptPatches</c>, retired).
	/// </summary>
	/// <remarks>
	/// Two seams, both real game classes (not MoonSharp-Lua-only surfaces):
	/// <list type="bullet">
	/// <item>
	/// <see cref="ScriptDoFilePatch"/> tracks which <c>Balance/QuestsDefinitions</c> script is
	/// currently executing (MoonSharp's own <c>Script.DoFile</c> is the single choke point every
	/// quest script's Lua runs through, one at a time, synchronously) so
	/// <see cref="DialogCreateDialogPatch"/> -- itself unaware of which quest called it -- knows
	/// whether the <c>Dialog</c> it just built belongs to a supported tavern.
	/// </item>
	/// <item>
	/// <see cref="MapQuestDefinitionAddCinematicPatch"/> splices a new <c>ConditionalIf</c>
	/// branch into the quest's own cinematic tree for every Lab-registered (non-vanilla) recruit
	/// offer, reusing the exact <c>CinematicMapHelper.ShowTeamManage</c> call vanilla's own
	/// hardcoded branches use. Vanilla's own 12 built-in offers need no new branch -- they reuse
	/// vanilla's own <c>context.SetObject("option", "recruitKnight")</c>-style strings, which
	/// vanilla's untouched cinematic tree already has a matching branch for.
	/// </item>
	/// </list>
	/// <c>CinematicItemSequence.items</c> and <c>CinematicWhile.action</c> are private fields
	/// (no public API to append a branch to an already-built cinematic tree) -- reached via
	/// Harmony's <see cref="Traverse"/> rather than reflection by hand, matching how the rest of
	/// this codebase touches non-public game state.
	/// </remarks>
	internal static class TavernRecruitInjectionPatches
	{
		private static string currentLoadingScriptName;

		[HarmonyPatch(typeof(Script), "DoFile", new[] { typeof(string), typeof(Table), typeof(string) })]
		private static class ScriptDoFilePatch
		{
			private static void Prefix(string filename)
			{
				currentLoadingScriptName = filename;
			}
		}

		[HarmonyPatch(typeof(DialogLuaHelperLoader.Helper), "CreateDialog", new[] { typeof(string), typeof(Action<Dialog>), typeof(Table) })]
		private static class DialogCreateDialogPatch
		{
			private static void Postfix(Dialog __result)
			{
				if (__result == null || !TavernRecruitDialogBuilder.IsSupported(currentLoadingScriptName))
				{
					return;
				}

				TavernRecruitDialogBuilder.InjectAskForRecruits(__result, currentLoadingScriptName);
			}
		}

		[HarmonyPatch(typeof(MapQuestDefinition), nameof(MapQuestDefinition.AddCinematic))]
		private static class MapQuestDefinitionAddCinematicPatch
		{
			private static readonly CinematicMapHelper Helper = new CinematicMapHelper();

			private static void Postfix(MapQuestDefinition __instance, string name, Cinematic cinematic)
			{
				if (!string.Equals(name, "onReach", StringComparison.Ordinal) || __instance == null)
				{
					return;
				}

				if (!TavernRecruitDialogBuilder.IsSupported(__instance.id))
				{
					return;
				}

				List<TavernRecruitOffer> customOffers = new List<TavernRecruitOffer>();
				foreach (TavernRecruitOffer offer in TavernRecruitResolver.GetOffers(__instance.id))
				{
					if (offer.NeedsCinematicBranch)
					{
						customOffers.Add(offer);
					}
				}

				if (customOffers.Count == 0)
				{
					return;
				}

				List<CinematicItem> sequenceItems = FindRecruitLoopItems(cinematic);
				if (sequenceItems == null)
				{
					return;
				}

				foreach (TavernRecruitOffer offer in customOffers)
				{
					string optionKey = offer.OptionKey;
					string archetypeId = offer.ArchetypeId;
					Func<bool> condition = () => string.Equals(Helper.CurrentQuestStatus().context.GetObject("option") as string, optionKey, StringComparison.Ordinal);
					CinematicItem afterRecruit = Helper.ShowTeamManage(
						() => "Newcomers",
						() => new List<string> { archetypeId },
						delegate(bool recruited)
						{
							if (recruited)
							{
								Helper.CurrentQuestStatus().context.SetInt("recruited", 1);
							}
						});
					sequenceItems.Add(Helper.ConditionalIf(condition, afterRecruit));
				}
			}

			/// <summary>
			/// Reaches into <c>Cinematic.items</c> (public) to find the single <see cref="CinematicWhile"/>
			/// item (the quest's <c>While(option != "leave", Sequence({...}))</c> recruit loop), then
			/// into its private <c>action</c> field and that inner <see cref="CinematicItemSequence"/>'s
			/// own private <c>items</c> field -- the live, mutable list every existing
			/// <c>ConditionalIf</c> branch already lives in.
			/// </summary>
			private static List<CinematicItem> FindRecruitLoopItems(Cinematic cinematic)
			{
				if (cinematic?.items == null)
				{
					return null;
				}

				CinematicWhile whileItem = null;
				foreach (CinematicItem item in cinematic.items)
				{
					if (item is CinematicWhile candidate)
					{
						whileItem = candidate;
						break;
					}
				}

				if (whileItem == null)
				{
					return null;
				}

				object action = Traverse.Create(whileItem).Field("action").GetValue();
				if (!(action is CinematicItemSequence sequence))
				{
					return null;
				}

				return Traverse.Create(sequence).Field("items").GetValue() as List<CinematicItem>;
			}
		}
	}
}
