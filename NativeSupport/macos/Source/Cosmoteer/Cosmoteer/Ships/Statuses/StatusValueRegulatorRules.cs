using System.Collections.Generic;
using System.Linq;
using Cosmoteer.Data;
using Cosmoteer.Game.Gui;
using Cosmoteer.Ships.Blueprints.Graphics;
using Cosmoteer.Ships.Parts;
using Cosmoteer.Ships.Parts.Logic;
using Cosmoteer.Simulation.MediaEffects;
using Cosmoteer.Source.Ships.Parts.Regions;
using Halfling;
using Halfling.Geometry;
using Halfling.PortableHashing;
using Halfling.Serialization;
using Halfling.Serialization.Generic;

namespace Cosmoteer.Ships.Statuses;

[ReflectiveSerialization(Explicit = true)]
[ReflectivePortableHashing(Explicit = true)]
[SerialDerivedType(TypeName = "StatusValueRegulator")]
internal class StatusValueRegulatorRules : PartComponentRules, IHighlightOverlayAreaProvider
{
	public enum ValueChangeDirection
	{
		Negative,
		Positive,
		Any
	}

	/// <summary>
	/// The <see cref="F:Cosmoteer.Ships.Statuses.StatusValueRegulatorRules.StatusType" /> to modify.
	/// </summary>
	[PortableHash]
	public StatusType StatusType;

	[Serialize]
	[PortableHash]
	public ComponentTriggerReferenceRules Trigger;

	/// <summary>
	/// The region that the regulator affects.
	/// </summary>
	[Serialize]
	[PortableHash]
	public IPartRelativeRegion Region;

	[Serialize(Optional = true)]
	public ID<PartHighlightGuiRules>? RegionHighlightID;

	[Serialize(Optional = true)]
	[PortableHash]
	public float Falloff;

	[Serialize(Optional = true)]
	[PortableHash]
	public StatusPickingMode PickingMode;

	/// <summary>
	/// The value to move status values towards.
	/// </summary>
	[Serialize]
	[PortableHash]
	public ModifiableFloat TargetValue;

	/// <summary>
	/// How the <see cref="F:Cosmoteer.Ships.Statuses.StatusValueRegulatorRules.TargetValue" /> is interpreted.
	/// </summary>
	[Serialize(Optional = true)]
	[PortableHash]
	public StatusValueType TargetValueType;

	/// <summary>
	/// The amount that each status' value may be moved towards the target. 
	/// </summary>
	[Serialize]
	[PortableHash]
	public ModifiableFloat ValueDelta;

	/// <summary>
	/// The total amount of value that may be added or removed
	/// </summary>
	[Serialize(Optional = true)]
	[PortableHash]
	public ModifiableFloat ValueDeltaPool = 0f;

	/// <summary>
	/// The resource storage that the regulator will draw from.
	/// </summary>
	[Serialize(Optional = true)]
	[PortableHash]
	public ID<PartComponentRules>? ValueSourceStorage;

	/// <summary>
	/// The conversion rate of <see cref="F:Cosmoteer.Ships.Statuses.StatusValueRegulatorRules.ValueSourceStorage" /> resources to status value.
	/// </summary>
	[Serialize(Optional = true)]
	[PortableHash]
	public ModifiableFloat ValuePerSourceResource = 1f;

	/// <summary>
	/// Whether the regulator requires available resources in the <see cref="F:Cosmoteer.Ships.Statuses.StatusValueRegulatorRules.ValueSourceStorage" /> in order to function.
	/// </summary>
	[Serialize(Optional = true)]
	[PortableHash]
	public bool LimitBySourceResources = true;

	/// <summary>
	/// The resource storage that the regulator will deposit into.
	/// </summary>
	[Serialize(Optional = true)]
	[PortableHash]
	public ID<PartComponentRules>? ValueTargetStorage;

	/// <summary>
	/// The conversion rate of status value to <see cref="F:Cosmoteer.Ships.Statuses.StatusValueRegulatorRules.ValueTargetStorage" /> resources.
	/// </summary>
	[Serialize(Optional = true)]
	[PortableHash]
	public ModifiableFloat ValuePerTargetResource = 1f;

	/// <summary>
	/// Whether the regular requires free space in the <see cref="F:Cosmoteer.Ships.Statuses.StatusValueRegulatorRules.ValueTargetStorage" /> in order to function.
	/// </summary>
	[Serialize(Optional = true)]
	[PortableHash]
	public bool LimitByTargetFreeSpace = true;

	[Serialize(Optional = true)]
	[PortableHash]
	public ValueChangeDirection AllowedChangeDirections = ValueChangeDirection.Any;

	[Serialize(Optional = true)]
	public MultiMediaEffectRules? MediaEffectsOnIncrease;

	[Serialize(Optional = true)]
	public MultiMediaEffectRules? MediaEffectsOnDecrease;

	ID<PartHighlightGuiRules>? IHighlightOverlayAreaProvider.HighlightID => RegionHighlightID;

	static StatusValueRegulatorRules()
	{
		BlueprintOverlayManager.RegisterOverlay(5000, () => new HighlightBlueprintOverlayRenderer());
	}

	[GenericConstructor]
	public StatusValueRegulatorRules(GenericSerialReader reader, ProgressTracker? pt)
	{
		reader.ReflectiveRead(this, forceNoOption: false, pt);
		ID<StatusType> statusTypeID = reader.ReadFromPath<ID<StatusType>>("StatusType");
		StatusType = null;
		Cosmoteer.Ships.Statuses.StatusType.ResolveStatusType(statusTypeID, (StatusType statusType) =>
		{
			StatusType = statusType;
		});
	}

	public override PartComponent CreateComponent()
	{
		return new StatusValueRegulator(this);
	}

	public IEnumerable<(IntVector2 Cell, float Intensity)> GetHighlightCells(PartInfo partInfo)
	{
		if (!Falloff.Equals(0f))
		{
			return _GetCellsWithFalloff();
		}
		return from c in Region.GetExactAreaAndFactors(partInfo)
			select (Cell: c.Cell, 1f);
		IEnumerable<(IntVector2 Cell, float Intensity)> _GetCellsWithFalloff()
		{
			foreach (var cellData in Region.GetExactAreaAndFactors(partInfo))
			{
				yield return (Cell: cellData.Cell, Intensity: Mathx.Pow(1f - cellData.Factor, Falloff));
			}
		}
	}
}
