using System;
using Cosmoteer.Game;
using Cosmoteer.Ships.Parts;
using Halfling.Serialization;
using Halfling.Serialization.Generic;
using Halfling.Timing;

namespace Cosmoteer.Ships.Statuses;

/// <summary>
/// Stores data for a single status instance.
/// </summary>
[TrackMultipleReferences]
internal class Status<TLocation> : IStatus, IValueSource<float>, IDisposable
{
	/// <summary>
	/// The location of the instance on its layer.
	/// </summary>
	public TLocation Location { get; set; }

	/// <summary>
	/// The logical time at which the instance was applied or last refreshed.
	/// </summary>
	public Time StartTime { get; set; }

	/// <summary>
	/// The lifetime of the status instance, from its <see cref="P:Cosmoteer.Ships.Statuses.Status`1.StartTime" />.
	/// </summary>
	public Time Duration { get; set; }

	/// <summary>
	/// The logical time at which the instance was last ticked.
	/// </summary>
	public Time LastTickTime { get; set; }

	/// <summary>
	/// The current value of the instance.
	/// </summary>
	public float Value { get; set; }

	/// <summary>
	/// The ship responsible for this instance, if any.
	/// </summary>
	[Serialize(Optional = true)]
	public ObjectID? SourceShipID { get; set; }

	/// <summary>
	/// The player index of the player responsible for this instance.
	/// </summary>
	public int? SourcePlayerIndex { get; set; }

	/// <summary>
	/// The part responsible for this instance, if any.
	/// </summary>
	[Serialize(Read = false)]
	public Part? SourcePart { get; set; }

	/// <summary>
	/// The logical time at which this status will expire.
	/// </summary>
	public Time ExpiryTime => StartTime + Duration;

	/// <summary>
	/// Whether this status expires, or is indefinite.
	/// </summary>
	public bool Expires => Duration > Time.Zero;

	/// <summary>
	/// Whether this status object has been removed and is no longer valid.
	/// </summary>
	public bool IsDisposed => Time.IsNaN(StartTime);

	public Status(TLocation location, Time startTime, Time duration, float value)
	{
		Location = location;
		StartTime = startTime;
		Duration = duration;
		LastTickTime = startTime;
		Value = value;
	}

	[GenericConstructor]
	private Status(GenericSerialReader reader)
	{
		using SerialState ss = SerialState.BeginOperation();
		ss.TrackObject(reader.SourceKey, this, reader.CreateTrackingContext());
		reader.ReflectiveRead(this);
		if (!SourceShipID.HasValue && reader.TryReadFromPath<ObjectID>("SourceShip/UniqueID", out var id))
		{
			SourceShipID = id;
		}
	}

	/// <summary>
	/// Returns the remaining time before this status instance expires from a <paramref name="logicalTime" />.
	/// </summary>
	public Time GetRemainingDuration(Time logicalTime)
	{
		return ExpiryTime - logicalTime;
	}

	public void Dispose()
	{
		StartTime = Time.NaN;
	}
}
