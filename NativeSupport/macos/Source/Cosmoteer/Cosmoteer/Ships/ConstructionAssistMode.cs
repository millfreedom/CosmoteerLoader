namespace Cosmoteer.Ships;

/// <summary>
/// Specifies under what conditions a ship will help another ship with construction.
/// </summary>
internal enum ConstructionAssistMode
{
	/// <summary>
	/// The ship will not help any other ships with construction.
	/// </summary>
	Off,
	/// <summary>
	/// The ship will help other ships belonging to the same player.
	/// </summary>
	Owned,
	/// <summary>
	/// The ship will help both owned and allied ships.
	/// </summary>
	Allied
}
