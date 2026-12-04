namespace Cosmoteer.Modes;

/// <summary>
/// Specifies how the player constructs and repair ships.
/// </summary>
internal enum ConstructionMode
{
	/// <summary>
	/// Ships are constructed instantly without costing any credits or resources.
	/// </summary>
	InstantFree,
	/// <summary>
	/// Ships are constructed instantly by spending credits.
	/// </summary>
	InstantCredits,
	/// <summary>
	/// Ships are constructed instantly using resources.
	/// </summary>
	InstantResources,
	/// <summary>
	/// Ships are constructed by crew using resources.
	/// </summary>
	CrewResources
}
