using System;
using System.Linq;
using Cosmoteer.Game.Multiplayer;
using Cosmoteer.Resources;
using Cosmoteer.Ships;
using Cosmoteer.Ships.Construction;
using Cosmoteer.Ships.Crew.Jobs;
using Cosmoteer.Ships.Parts;
using Cosmoteer.Ships.Parts.Crew;
using Cosmoteer.Ships.Resources;
using Halfling;
using Halfling.Geometry;
using Halfling.PortableHashing;
using Halfling.Serialization;

namespace Cosmoteer.Simulation.HitEffects;

/// <summary>
/// Draws a target resource nugget towards its destination sink.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[SerialDerivedType(TypeName = "CollectNugget")]
[ReflectivePortableHashing(Explicit = true)]
internal class CollectNuggetEffectRules : HitEffectRules
{
	[Serialize]
	[PortableHash]
	public Range<float> AccelerationOverDistance;

	[Serialize]
	[PortableHash]
	public Range<float> DampingOverDistance;

	[Serialize]
	[PortableHash]
	public Range<float> OverDistance;

	[Serialize]
	[PortableHash]
	public float DeliveryDistance;

	[Serialize(Optional = true)]
	[PortableHash]
	public float DoorOpenDistance;

	/// <summary>
	/// Applies this hit effect to the game simulation.
	/// </summary>
	public override void DoEffect(HitEffectParams effectParams)
	{
		if (effectParams == null)
		{
			throw new ArgumentNullException("effectParams");
		}
		if (!(effectParams.Target is CollectNuggetTarget target))
		{
			return;
		}
		Nugget n = target.Nugget;
		if (n.Sim != effectParams.Sim)
		{
			return;
		}
		IResourceSink sink = target.Sink;
		if (sink.Sim != effectParams.Sim || !sink.GetDeliveryDestination(null, null).TryConvertToExternal(out var d, sink))
		{
			return;
		}
		Vector2? spacePoint = d.SpacePoint;
		if (!spacePoint.HasValue)
		{
			return;
		}
		Vector2 dest = spacePoint.GetValueOrDefault();
		using (effectParams.Sim.PushCurrentActionSourcePlayer(effectParams))
		{
			Vector2 delta = dest - n.DetWorldLocation;
			float dd = delta.LengthSquared;
			float interval = effectParams.Sim.FixedUpdater.Interval;
			if (dd - (n.LinearVelocity * interval).LengthSquared <= DeliveryDistance.Squared())
			{
				TransferToSink(n, sink);
				return;
			}
			int requested = GetRequestedTransfer(n, sink, out var _, out var _);
			if (requested > 0)
			{
				if (requested < n.Quantity)
				{
					SplitUnrequestedResources(n, sink, requested);
				}
				Vector2 nrml = delta.Normalize();
				float dt = effectParams.Sim.FixedUpdater.Interval;
				float dist = Mathx.Sqrt(dd);
				float t = Mathx.InverseLerp(OverDistance, dist);
				n.LinearVelocity -= n.LinearVelocity * Mathx.Lerp(DampingOverDistance, t) * dt;
				n.LinearVelocity += nrml * Mathx.Lerp(AccelerationOverDistance, t) * dt;
				Part part = sink.Part;
				if (part != null && DoorOpenDistance > 0f && dd <= DoorOpenDistance.Squared())
				{
					CrewDestinationProximityToggle.GetOnPart(part)?.OpenForDuration(dt);
				}
			}
		}
	}

	/// <summary>
	/// Transfers the specified nugget to the specified sink.
	/// </summary>
	private static void TransferToSink(Nugget n, IResourceSink sink)
	{
		int requested = GetRequestedTransfer(n, sink, out var sticky, out var autoCancel);
		if (requested <= 0)
		{
			return;
		}
		int available = n.Quantity;
		int amount = Mathx.Min(requested, available);
		if (amount > 0)
		{
			int received = sink.ReceiveResources(n.ResourceType, amount, isCrewDelivery: false, sticky);
			int subtracted = n.SubtractResources(received);
			SubtractRequestedResources(n, sink, requested);
			if (received < requested && sink.Ship != null)
			{
				RequeueRemainingResources(n, sink.Ship, requested - received, sticky, autoCancel);
			}
		}
	}

	/// <summary>
	/// Returns the amount of resources requested for transfer to the specified sink.
	/// </summary>
	private static int GetRequestedTransfer(Nugget n, IResourceSink sink, out bool sticky, out bool autoCancel)
	{
		int total = 0;
		sticky = false;
		autoCancel = false;
		foreach (ResourceTransferJob job in ResourceTransferJob.GetTransferJobsFor(n, MPValueType.Confirmed))
		{
			if (job.Sink == sink)
			{
				total += job.ResourcesRequested.Confirmed - job.ResourcesInHand;
				if (job.IsSticky)
				{
					sticky = true;
				}
				if (job.AutoCancel.Confirmed)
				{
					autoCancel = true;
				}
			}
		}
		return total;
	}

	/// <summary>
	/// Subtracts the specified number of requested resources from jobs for the specified nugget/sink pair.
	/// </summary>
	private static void SubtractRequestedResources(Nugget n, IResourceSink sink, int amount)
	{
		if (amount <= 0)
		{
			return;
		}
		foreach (ResourceTransferJob job in from j in ResourceTransferJob.GetTransferJobsFor(n, MPValueType.Confirmed)
			orderby j.ManualID
			select j)
		{
			if (job.Sink == sink)
			{
				int subtract = Mathx.Min(job.ResourcesRequested.Confirmed, amount);
				job.ResourcesRequested = new MPValue<int>(job.ResourcesRequested.Confirmed - subtract);
				amount -= subtract;
				if (amount <= 0)
				{
					break;
				}
			}
		}
	}

	/// <summary>
	/// Re-queues any remaining resources to other sinks on the ship.
	/// </summary>
	private static void RequeueRemainingResources(Nugget n, Ship sinkShip, int amount, bool sticky, bool autoCancel)
	{
		while (amount > 0)
		{
			IResourceSink newSink = sinkShip.Resources.GetBestReceivingSink(n, amount, MPValueType.Confirmed, out var capacity);
			if (newSink == null)
			{
				break;
			}
			int newSinkAmount = Mathx.Min(amount, capacity);
			sinkShip.Resources.ManualResourceTransfer(n, newSink, newSinkAmount, sticky, TradeType.None, 0, autoCancel, confirmed: true, sinkShip.Jobs.AllocGlobalJobID());
			amount -= newSinkAmount;
		}
	}

	/// <summary>
	/// Splits off all but the specified number of requested resources into its own nugget.
	/// Existing transfer jobs will be moved as well.
	/// </summary>
	private static void SplitUnrequestedResources(Nugget n, IResourceSink sink, int requested)
	{
		int actualAmount = n.Quantity - requested;
		Nugget newNugget = new Nugget(n.ResourceType, actualAmount, n.DetWorldLocation, n.WorldRotation, n.Flags, n.LinearVelocity, n.AngularVelocity);
		n.Sim.Nuggets.AddNugget(newNugget);
		foreach (ResourceTransferJob job in from j in ResourceTransferJob.GetTransferJobsFor(n, MPValueType.Confirmed)
			orderby j.ManualID
			select j)
		{
			if (job.Sink != sink)
			{
				int amount = job.ResourcesRequested.Confirmed - job.ResourcesInHand;
				job.Cancel(amount);
				if (amount > 0)
				{
					Ship ship = job.Ship;
					ship.Resources.ManualResourceTransfer(newNugget, job.Sink, amount, job.IsSticky, job.TradeType, job.PricePerResource, job.AutoCancel.Confirmed, confirmed: true, ship.Jobs.AllocGlobalJobID());
				}
			}
		}
		int subtracted = n.SubtractResources(n.Quantity - requested);
		ConstructionManager cm = sink.Ship?.OptionalConstructionManager;
		if (cm != null && cm.IsDeconstructionNugget(n))
		{
			cm.RegisterDeconstructionNugget(newNugget);
		}
	}
}
