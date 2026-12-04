using System;
using System.Collections.Generic;
using System.Reflection;
using Cosmoteer.Crew;
using Cosmoteer.Data;
using Cosmoteer.Game.Multiplayer;
using Cosmoteer.Ships.Crew;
using Cosmoteer.Ships.Crew.Jobs;
using Cosmoteer.Ships.Parts;
using Cosmoteer.Ships.Resources;
using Cosmoteer.Simulation;
using Cosmoteer.Simulation.MediaEffects;
using Halfling;
using Halfling.Geometry;
using Halfling.Serialization;
using Halfling.Serialization.Generic;

namespace Cosmoteer.Ships.Statuses;

/// <summary>
/// A job that sends crew to retrieve relevant resources and deliver them to <see cref="T:Cosmoteer.Ships.Statuses.IStatusResourceSink">IStatusResourceSinks</see>.
/// </summary>
[SerialDerivedType]
internal class StatusDeliveryJob : ResourceTransferJob
{
	public static readonly ID<PartComponentRules> FakeComponentID = new ID<PartComponentRules>("StatusDeliveryJob");

	private readonly Dictionary<CrewSoul, MultiMediaEffectNode> _effectNodes = new Dictionary<CrewSoul, MultiMediaEffectNode>();

	public IStatusResourceSink StatusSink => (IStatusResourceSink)Sink;

	public StatusDeliveryJob(IResourceSource? source, IStatusResourceSink sink, MPValue<int> resourcesRequested, float distance)
		: base(source, sink, sink.ResourceType, resourcesRequested, distance)
	{
	}

	[GenericConstructor]
	protected StatusDeliveryJob(GenericSerialReader reader)
		: this(reader.ReadFromPath<IResourceSource>("Source"), reader.ReadFromPath<IStatusResourceSink>("StatusSink"), new MPValue<int>(reader.ReadFromPath<int>("ResourcesRequested")), reader.ReadFromPath<float>("Distance"))
	{
		ReadAssignedCrew(reader);
	}

	public override void WriteTo(GenericSerialWriter writer, ProgressTracker? progressTracker, MemberInfo? member)
	{
		writer.WriteToPath("Source", Source, typeof(IResourceSource));
		writer.WriteToPath("StatusSink", StatusSink, typeof(IStatusResourceSink));
		writer.WriteToPath("ResourcesRequested", ResourcesRequested.Confirmed);
		writer.WriteToPath("Distance", Distance);
		WriteAssignedCrew(writer);
	}

	public override void UpdateDestinationOf(CrewSoul crew, ref Destination destination)
	{
		ArgumentNullException.ThrowIfNull(crew, "crew");
		int carried = crew.CarriedResource.QuantityOfType(StatusSink.ResourceType);
		if (carried == 0)
		{
			return;
		}
		ShipCrew sc = crew.ShipCrew;
		if (sc != null && TryGetCellInFront(sc, out var nextCell))
		{
			IStatusResourceSink sink;
			if (StatusSink.DestinationIncludesCell(nextCell))
			{
				destination = new Destination(sc.CurrentPart, sc.Location);
			}
			else if (StatusSink.TryGetOtherSinkAtCell(nextCell, out sink))
			{
				UnassignCrew(crew);
				StatusDeliveryJob newJob = new StatusDeliveryJob(null, sink, new MPValue<int>(carried), 0f);
				Ship.Resources.RegisterCustomTransferJob(newJob);
				newJob.AssignCrew(crew);
				newJob.UpdateDestinationOf(crew, ref destination);
			}
		}
	}

	private bool TryGetCellInFront(ShipCrew crew, out IntVector2 nextCell)
	{
		Vector2 point = crew.Location + Vector2.FromAngle(crew.Rotation) * 0.5f;
		nextCell = Cosmoteer.Ships.Ship.GetCellFromShipLoc(point);
		Part nextPart = Ship.Parts[nextCell];
		if (nextPart != null)
		{
			return !crew.CurrentPart.IsWalledAgainst(nextPart, nextCell);
		}
		return false;
	}

	protected sealed override void OnCrewUnassigned2(CrewSoul crew)
	{
		SimRoot sim = Sim ?? crew.Sim;
		if (sim == null && _effectNodes.TryGetValue(crew, out MultiMediaEffectNode n))
		{
			sim = n.Sim;
		}
		sim?.EnqueueNonDeterministic(() =>
		{
			if (_effectNodes.TryGetValue(crew, out MultiMediaEffectNode value))
			{
				value.EndContinuous();
				_effectNodes.Remove(crew);
			}
		});
	}

	protected override void DeliverResources(CrewSoul crew, out Destination newDest, int maxDelivery = int.MaxValue)
	{
		TryCreateDeliveryEffects(crew);
		CrewSoul.ICrewForm form = crew.Form;
		int num;
		if (!(form is SpaceCrew))
		{
			if (!(form is ShipCrew))
			{
				throw new ArgumentOutOfRangeException();
			}
			num = (int)Mathx.Ceiling(GameApp.Rules.Simulation.PhysicsUpdatesPerSecond / (float)crew.Rules.CrewUpdatesPerSecond);
		}
		else
		{
			num = 1;
		}
		maxDelivery = num;
		base.DeliverResources(crew, out newDest, maxDelivery);
		if (crew.Job == this)
		{
			ShipCrew sc = crew.ShipCrew;
			if (sc != null)
			{
				newDest = new Destination(sc.CurrentPart, sc.Location);
			}
			else
			{
				newDest = GetDestination(crew);
			}
		}
		else if (crew.Job != null)
		{
			newDest = crew.Job.GetDestination(crew);
		}
		else
		{
			newDest = default;
		}
	}

	private void TryCreateDeliveryEffects(CrewSoul crew)
	{
		MultiMediaEffectRules effectRules = StatusSink.SinkRules.DeliveryMediaEffects;
		if (effectRules == null || _effectNodes.ContainsKey(crew))
		{
			return;
		}
		Ship.Sim.EnqueueNonDeterministic(() =>
		{
			if (Ship?.Sim != null)
			{
				Vector2 visualLocationOnShip = crew.Form.GetVisualLocationOnShip(Ship);
				Direction rot = visualLocationOnShip.DirectionTo(Sink.Center) - (float)Math.PI / 2f;
				MultiMediaEffectNode multiMediaEffectNode = MultiMediaEffectNode.Alloc(effectRules, Ship, visualLocationOnShip, rot);
				multiMediaEffectNode.Parameters.HitShip = Ship;
				multiMediaEffectNode.Parameters.RoofOpacitySource = MediaEffectParams.ShipType.HitShip;
				multiMediaEffectNode.PlayContinuous();
				_effectNodes.Add(crew, multiMediaEffectNode);
			}
		});
	}

	protected override bool OverrideExclusiveAssignment()
	{
		return true;
	}

	protected override int GetTypeIntegrityHash()
	{
		return 943784;
	}
}
