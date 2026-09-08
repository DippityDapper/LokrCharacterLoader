namespace LokrCharacterLoader
{
	/// <summary>
	/// One fully-resolved recruit offer, ready to inject into a tavern's "Ask for recruits."
	/// flow -- the unified shape both the built-in vanilla catalog (<see cref="VanillaTavernRecruitCatalog"/>)
	/// and Lab-authored characters (<see cref="RecruitPoolRegistry"/>) resolve into via
	/// <see cref="TavernRecruitResolver"/>. This is the public surface a future plugin builds
	/// against to add its own tavern content in C#, with no Lua involved.
	/// </summary>
	internal sealed class TavernRecruitOffer
	{
		/// <summary>Roster hero id (matches <c>UnitDefinition.uniqueId</c>).</summary>
		internal string HeroId = string.Empty;

		/// <summary>The id <c>HeroManager.CreateHero</c>/<c>ShowTeamManage</c> actually need.</summary>
		internal string ArchetypeId = string.Empty;

		/// <summary>The tag <c>CinematicMapHelper.HeroByTag</c> checks to see if this hero already joined the party.</summary>
		internal string RecruitCheckTag = string.Empty;

		/// <summary>"Talk to the X." response label. Falls back to a generic label when empty.</summary>
		internal string TalkLabel = string.Empty;

		/// <summary>Flavor line shown after talking, before the recruit choice. Falls back to a generic line when empty.</summary>
		internal string FlavorText = string.Empty;

		/// <summary>"Recruit them." response label. Falls back to a generic label when empty.</summary>
		internal string RecruitLabel = string.Empty;

		/// <summary>Gold (guild loot) cost. 0 is free.</summary>
		internal int GoldCost;

		/// <summary>Gem cost. 0 is free.</summary>
		internal int GemCost;

		/// <summary>Only offered once the player has already recruited a hero matching this tag. Empty means no gate.</summary>
		internal string RequiresHeroTag = string.Empty;

		/// <summary>
		/// The exact <c>context.SetObject("option", ...)</c> string vanilla's own cinematic tree
		/// already has a matching <c>ConditionalIf</c> branch for (e.g. <c>"recruitKnight"</c>).
		/// Empty for anything not in <see cref="VanillaTavernRecruitCatalog"/> -- those get a
		/// generated option key and a new branch spliced into the quest's cinematic tree by
		/// <c>TavernRecruitInjectionPatches</c> instead.
		/// </summary>
		internal string VanillaOptionKey = string.Empty;

		/// <summary>The context "option" value this offer's recruit choice sets. Reuses vanilla's own string when this offer is a built-in vanilla hero, so no new cinematic branch is needed for it.</summary>
		internal string OptionKey => string.IsNullOrEmpty(VanillaOptionKey) ? "lokrRecruit:" + HeroId : VanillaOptionKey;

		/// <summary>Whether this offer needs a new <c>ConditionalIf</c> branch spliced into the quest's cinematic tree (anything not reusing a vanilla option key).</summary>
		internal bool NeedsCinematicBranch => string.IsNullOrEmpty(VanillaOptionKey);
	}
}
