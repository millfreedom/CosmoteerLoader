namespace Cosmoteer.Ships.Commands;

/// <summary>
/// Exposes a property that can be configured to make the command wait for off-ship crew.
/// </summary>
internal interface ICrewWaitableCommand
{
	/// <summary>
	/// Gets or sets whether this command should wait for all off-ship crew to return before flying to the destination.
	/// </summary>
	bool WaitForCrew { get; set; }

	/// <summary>
	/// Gets the distance from this command to its destination.
	/// </summary>
	float DistToFinalDest { get; }
}
