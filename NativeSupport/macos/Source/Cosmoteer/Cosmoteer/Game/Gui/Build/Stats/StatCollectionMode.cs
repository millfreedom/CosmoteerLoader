namespace Cosmoteer.Game.Gui.Build.Stats;

public enum StatCollectionMode
{
	/// <summary>
	/// Retrieve stats from part stat blocks only.
	/// </summary>
	StatBlocks,
	/// <summary>
	/// Retrieve stats from <see cref="T:Cosmoteer.Ships.Parts.PartStatProviderRules" /> components only.
	/// </summary>
	Providers,
	/// <summary>
	/// Retrieve stats for <see cref="T:Cosmoteer.Ships.Parts.PartStatProviderRules" />, but fallback to the part stat block if no provider was found.
	/// </summary>
	ProvidersThenStatBlocks
}
