using Halfling.Timing;

namespace Cosmoteer.Simulation;

/// <summary>
/// Holds information about the action source
/// </summary>
public class ActionSourcePlayer
{
	public int PlayerId;

	public bool IsForgivable;

	public Time? SourceInitiateTime;

	public ActionSourcePlayer(int playerId, Time? sourceInitiateTime, bool isForgivable = false)
	{
		PlayerId = playerId;
		SourceInitiateTime = sourceInitiateTime;
		IsForgivable = isForgivable;
	}
}
