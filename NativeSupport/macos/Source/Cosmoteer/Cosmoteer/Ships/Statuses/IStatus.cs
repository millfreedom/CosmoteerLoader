using Cosmoteer.Game;
using Cosmoteer.Ships.Parts;
using Halfling.Timing;

namespace Cosmoteer.Ships.Statuses;

internal interface IStatus : IValueSource<float>
{
	/// <summary>
	/// The logical time at which the instance was applied or last refreshed.
	/// </summary>
	Time StartTime { get; }

	/// <summary>
	/// The lifetime of the status instance, from its <see cref="P:Cosmoteer.Ships.Statuses.IStatus.StartTime" />.
	/// </summary>
	Time Duration { get; }

	/// <summary>
	/// The logical time at which the instance was last ticked.
	/// </summary>
	Time LastTickTime { get; }

	/// <summary>
	/// The ship responsible for this instance, if any.
	/// </summary>
	ObjectID? SourceShipID { get; }

	/// <summary>
	/// The player index of the player responsible for this instance.
	/// </summary>
	int? SourcePlayerIndex { get; }

	/// <summary>
	/// The part responsible for this instance, if any.
	/// </summary>
	Part? SourcePart { get; }

	/// <summary>
	/// The logical time at which this status will expire.
	/// </summary>
	Time ExpiryTime => StartTime + Duration;

	/// <summary>
	/// Whether this status expires, or is indefinite.
	/// </summary>
	bool Expires => Duration > Time.Zero;

	/// <summary>
	/// Whether this status object has been removed and is no longer valid.
	/// </summary>
	bool IsDisposed { get; }

	/// <summary>
	/// Returns the remaining time before this status instance expires from a <paramref name="logicalTime" />.
	/// </summary>
	Time GetRemainingDuration(Time logicalTime)
	{
		return ExpiryTime - logicalTime;
	}
}
