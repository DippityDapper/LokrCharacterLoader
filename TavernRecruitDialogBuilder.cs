using System;
using System.Collections;
using System.Collections.Generic;
using Ironhide.Legends.Model.Metagame;
using Ironhide.Legends.Model.Metagame.Dialogs;

namespace LokrCharacterLoader
{
	/// <summary>
	/// Builds and splices a fully C#-native "Ask for recruits." subtree into an already-parsed
	/// vanilla tavern <see cref="Dialog"/> -- replaces Phase 6b's Lua text splice. Every field
	/// on <see cref="DialogNode"/> is a plain delegate, and <see cref="CinematicMapHelper"/>'s
	/// methods (<c>HeroByTag</c>, <c>Guild</c>, <c>InList</c>, <c>RandomItemN</c>) are plain C#
	/// methods too -- nothing here runs through Lua/MoonSharp at all.
	/// </summary>
	/// <remarks>
	/// Only mutates two things on vanilla's already-built tree: the "Ask for recruits." node's
	/// <c>onEnter</c> (which heroes are on offer) and the "recruits" node's per-hero response
	/// children -- everything else (the node's own <c>condition</c>, its "Sure, take your
	/// pick..." intro text, the "Not right now." exit, jumpTo-resolved "return" wiring) is left
	/// exactly as vanilla built it, since by the time <c>DialogLuaHelperLoader.Helper.CreateDialog</c>
	/// returns, <c>Dialog.Preprocess</c> has already resolved every <c>jumpTo</c>/<c>inheritFrom</c>
	/// into real child references -- setting a new node's <c>jumpTo</c> string here would silently
	/// do nothing, so "look for other recruits" reuses the real "recruits" <see cref="DialogNode"/>
	/// object reference directly instead.
	/// </remarks>
	internal static class TavernRecruitDialogBuilder
	{
		/// <summary>Tavern quest ids this port supports -- vanilla's "Ask for recruits." shape. <c>SecondWind</c> is structurally different and not covered.</summary>
		internal static readonly string[] SupportedTavernIds = { "TavernNew", "SilveroakTavern", "WastelandTavern" };

		private static readonly CinematicMapHelper Helper = new CinematicMapHelper();

		internal static bool IsSupported(string tavernId)
		{
			foreach (string id in SupportedTavernIds)
			{
				if (string.Equals(id, tavernId, StringComparison.Ordinal))
				{
					return true;
				}
			}

			return false;
		}

		/// <summary>Finds and rewrites the "Ask for recruits." subtree in-place. No-ops safely if the expected shape is not found (a full-file override already replaced it, or vanilla's structure changed).</summary>
		internal static void InjectAskForRecruits(Dialog dialog, string tavernId)
		{
			if (!IsSupported(tavernId))
			{
				return;
			}

			List<TavernRecruitOffer> offers = TavernRecruitResolver.GetOffers(tavernId);
			if (offers.Count == 0 || dialog == null || dialog.rootNode == null)
			{
				return;
			}

			DialogNode startNode = FindNodeById(dialog.rootNode, "start");
			if (startNode == null || startNode.children == null)
			{
				return;
			}

			DialogNode askForRecruitsNode = null;
			foreach (DialogNode candidate in startNode.children)
			{
				if (HasDirectChildWithId(candidate, "recruits"))
				{
					askForRecruitsNode = candidate;
					break;
				}
			}

			if (askForRecruitsNode == null)
			{
				return;
			}

			DialogNode recruitsListNode = FindNodeById(askForRecruitsNode, "recruits");
			if (recruitsListNode == null || recruitsListNode.children == null)
			{
				return;
			}

			DialogNode notRightNowNode = null;
			foreach (DialogNode child in recruitsListNode.children)
			{
				if (child.condition == null)
				{
					notRightNowNode = child;
				}
			}

			askForRecruitsNode.onEnter = delegate(Dialog d, DialogNode n)
			{
				List<string> available = new List<string>();
				foreach (TavernRecruitOffer offer in offers)
				{
					if (Helper.HeroByTag(offer.RecruitCheckTag) != null)
					{
						continue;
					}

					if (!string.IsNullOrEmpty(offer.RequiresHeroTag) && Helper.HeroByTag(offer.RequiresHeroTag) == null)
					{
						continue;
					}

					available.Add(offer.HeroId);
				}

				d.SetData("lokrOptions", Helper.RandomItemN(available, 3));
			};

			List<DialogNode> newChildren = new List<DialogNode>();
			foreach (TavernRecruitOffer offer in offers)
			{
				newChildren.Add(BuildTalkNode(offer, recruitsListNode));
			}

			if (notRightNowNode != null)
			{
				newChildren.Add(notRightNowNode);
			}

			recruitsListNode.children = newChildren;
		}

		private static DialogNode BuildTalkNode(TavernRecruitOffer offer, DialogNode recruitsListNode)
		{
			DialogNode recruitResponse = new DialogNode
			{
				type = DialogNode.DialogNodeType.Response,
				who = (d, n) => "mapCinematicId",
				text = (d, n) => string.IsNullOrEmpty(offer.RecruitLabel) ? "Recruit them." : offer.RecruitLabel,
				exit = true,
				enabled = delegate(Dialog d, DialogNode n)
				{
					IGuildManager guild = Helper.Guild();
					if (offer.GoldCost > 0 && guild.GetLoot() < offer.GoldCost)
					{
						return false;
					}

					if (offer.GemCost > 0 && guild.GetGems() < offer.GemCost)
					{
						return false;
					}

					return true;
				},
				onChoose = delegate(Dialog d, DialogNode n)
				{
					IGuildManager guild = Helper.Guild();
					if (offer.GoldCost > 0)
					{
						guild.AddLoot(-offer.GoldCost);
					}

					if (offer.GemCost > 0)
					{
						guild.AddGems(-offer.GemCost);
					}

					Helper.CurrentQuestStatus().context.SetObject("option", offer.OptionKey);
				},
				children = new List<DialogNode>()
			};

			DialogNode lookForOthers = new DialogNode
			{
				type = DialogNode.DialogNodeType.Response,
				who = (d, n) => "mapCinematicId",
				text = (d, n) => "Look for other recruits.",
				children = new List<DialogNode> { recruitsListNode }
			};

			DialogNode flavorNode = new DialogNode
			{
				type = DialogNode.DialogNodeType.Dialog,
				who = (d, n) => "mapCinematicId",
				text = (d, n) => string.IsNullOrEmpty(offer.FlavorText) ? "They look ready for adventure." : offer.FlavorText,
				children = new List<DialogNode> { recruitResponse, lookForOthers }
			};

			return new DialogNode
			{
				type = DialogNode.DialogNodeType.Response,
				who = (d, n) => "mapCinematicId",
				text = (d, n) => string.IsNullOrEmpty(offer.TalkLabel) ? "Talk to this traveler." : offer.TalkLabel,
				condition = delegate(Dialog d, DialogNode n)
				{
					IList options = d.GetData("lokrOptions") as IList;
					return options != null && Helper.InList(options, offer.HeroId);
				},
				children = new List<DialogNode> { flavorNode }
			};
		}

		private static DialogNode FindNodeById(DialogNode node, string id)
		{
			return FindNodeById(node, id, new HashSet<DialogNode>());
		}

		private static DialogNode FindNodeById(DialogNode node, string id, HashSet<DialogNode> visited)
		{
			if (node == null || visited.Contains(node))
			{
				return null;
			}

			visited.Add(node);
			if (string.Equals(node.id, id, StringComparison.Ordinal))
			{
				return node;
			}

			if (node.children == null)
			{
				return null;
			}

			foreach (DialogNode child in node.children)
			{
				DialogNode found = FindNodeById(child, id, visited);
				if (found != null)
				{
					return found;
				}
			}

			return null;
		}

		/// <summary>
		/// Direct-children-only check (deliberately NOT the unbounded <see cref="FindNodeById"/>
		/// search): after <c>Dialog.Preprocess</c> resolves every <c>jumpTo</c>/<c>inheritFrom</c>
		/// into real child references, vanilla's own "Rest." node's flow (<c>jumpTo = "return"</c>)
		/// resolves into a reference to the "return" node, which (via <c>inheritFrom = "start"</c>)
		/// shares "start"'s own children -- including the real "Ask for recruits." node. An
		/// unbounded "is 'recruits' reachable anywhere below this" search therefore matches "Rest."
		/// too (confirmed in-game 2026-08-18: it silently overwrote "Rest."'s own <c>onEnter</c>,
		/// which crashed vanilla's loot-cost check the moment it ran). "recruits" is always
		/// literally the "Ask for recruits." node's own direct child in all three supported
		/// scripts, so checking only one level down is both correct and cycle-safe.
		/// </summary>
		private static bool HasDirectChildWithId(DialogNode node, string id)
		{
			if (node?.children == null)
			{
				return false;
			}

			foreach (DialogNode child in node.children)
			{
				if (string.Equals(child.id, id, StringComparison.Ordinal))
				{
					return true;
				}
			}

			return false;
		}
	}
}
