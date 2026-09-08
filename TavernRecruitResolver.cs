using System.Collections.Generic;

namespace LokrCharacterLoader
{
	/// <summary>
	/// Merges <see cref="VanillaTavernRecruitCatalog"/>'s built-in offers with Lab-registered
	/// ones from <see cref="RecruitPoolRegistry"/> into the single unified list
	/// <see cref="TavernRecruitDialogBuilder"/> injects -- vanilla heroes and Lab-authored
	/// heroes are indistinguishable past this point. A Lab project registering a
	/// <c>"recruit"</c> block under one of <see cref="VanillaTavernRecruitCatalog"/>'s own hero
	/// ids (e.g. <c>"OrcCleaver"</c>) overrides that built-in default entirely -- no separate
	/// authoring surface needed to reskin a vanilla hero's cost or dialogue.
	/// </summary>
	internal static class TavernRecruitResolver
	{
		/// <summary>Every offer eligible at <paramref name="tavernId"/>, vanilla defaults and Lab registrations merged.</summary>
		internal static List<TavernRecruitOffer> GetOffers(string tavernId)
		{
			List<TavernRecruitOffer> offers = new List<TavernRecruitOffer>();
			if (string.IsNullOrWhiteSpace(tavernId))
			{
				return offers;
			}

			foreach (TavernRecruitOffer builtIn in VanillaTavernRecruitCatalog.BuildOffers(tavernId))
			{
				if (RecruitPoolRegistry.Get(builtIn.HeroId) == null)
				{
					offers.Add(builtIn);
				}
			}

			foreach (RecruitPoolRegistry.Entry entry in RecruitPoolRegistry.GetEligibleRecruits(tavernId))
			{
				bool isVanillaHero = false;
				foreach (string vanillaHeroId in VanillaTavernRecruitCatalog.HeroIds)
				{
					if (string.Equals(vanillaHeroId, entry.HeroId, System.StringComparison.Ordinal))
					{
						isVanillaHero = true;
						break;
					}
				}

				offers.Add(new TavernRecruitOffer
				{
					HeroId = entry.HeroId,
					ArchetypeId = entry.ArchetypeId,
					RecruitCheckTag = entry.RecruitCheckTag,
					TalkLabel = entry.Properties.TalkLabel,
					FlavorText = entry.Properties.DialogText,
					RecruitLabel = entry.Properties.RecruitLabel,
					GoldCost = entry.Properties.GoldCost,
					GemCost = entry.Properties.GemCost,
					RequiresHeroTag = entry.Properties.RequiresHeroTag,
					// A Lab project overriding a vanilla hero id still reuses vanilla's own
					// cinematic branch (ShowTeamManage already wired for that archetype) --
					// only genuinely new hero ids need a new branch spliced in.
					VanillaOptionKey = isVanillaHero ? VanillaOptionKeyFor(entry.HeroId) : string.Empty
				});
			}

			return offers;
		}

		private static string VanillaOptionKeyFor(string heroId)
		{
			foreach (TavernRecruitOffer offer in VanillaTavernRecruitCatalog.BuildOffers("TavernNew"))
			{
				if (string.Equals(offer.HeroId, heroId, System.StringComparison.Ordinal))
				{
					return offer.VanillaOptionKey;
				}
			}

			return string.Empty;
		}
	}
}
