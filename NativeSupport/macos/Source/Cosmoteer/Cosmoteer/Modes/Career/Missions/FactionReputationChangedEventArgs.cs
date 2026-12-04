using Cosmoteer.Data;
using Cosmoteer.Factions;
using Halfling.Events;

namespace Cosmoteer.Modes.Career.Missions;

/// <summary>
/// Stores data for an event that is signalled when the player's reputation with a faction changes.
/// </summary>
internal class FactionReputationChangedEventArgs : ValueChangedEventArgs<int>
{
	/// <summary>
	/// Gets the faction whose player reputation has changed.
	/// </summary>
	public ID<FactionRules> Faction { get; }

	/// <summary>
	/// Creates a new ValueChangedEventArgs.
	/// </summary>
	public FactionReputationChangedEventArgs(ID<FactionRules> faction, int oldValue, int newValue)
		: base(oldValue, newValue)
	{
		Faction = faction;
	}
}
