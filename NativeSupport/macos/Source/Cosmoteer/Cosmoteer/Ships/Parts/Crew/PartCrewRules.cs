using System.Linq;
using Cosmoteer.Data;
using Cosmoteer.Localization;
using Cosmoteer.Ships.Parts.Logic;
using Cosmoteer.Ships.Roles;
using Halfling;
using Halfling.Geometry;
using Halfling.PortableHashing;
using Halfling.Serialization;
using Halfling.Serialization.Generic;
using Halfling.Timing;

namespace Cosmoteer.Ships.Parts.Crew;

/// <summary>
/// Stores rules for a part crew part component.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[SerialDerivedType(TypeName = "PartCrew")]
[ReflectivePortableHashing(Explicit = true)]
internal class PartCrewRules : OperationalPartComponentRules
{
	[Serialize]
	[PortableHash]
	public int Crew;

	[Serialize]
	[PortableHash]
	public int DefaultPriority;

	[Serialize(Optional = true)]
	[PortableHash]
	public ID<PartRules>? OverridePriorityPart;

	[Serialize(Optional = true)]
	[PortableHash]
	public ID<PartComponentRules>? OverridePriorityKey;

	[Serialize(Optional = true)]
	public KeyString? OverridePriorityName;

	[Serialize(Optional = true)]
	[PortableHash]
	public PartMultiToggleRules.ToggleRules[]? PrerequisitesBeforeCrewing;

	[Serialize(Optional = true)]
	[PortableHash]
	public PartMultiToggleRules.ToggleRules[]? HighPriorityPrerequisites;

	[Serialize(Optional = true)]
	[PortableHash]
	public Vector2[]? CrewDestinations;

	[Serialize(Optional = true)]
	[PortableHash]
	public ID<PartComponentRules>[]? CrewLocations;

	[Serialize(Optional = true)]
	[PortableHash]
	public Range<Time>? SwitchLocationInterval;

	/// <summary>
	/// The minimum <see cref="F:Cosmoteer.Ships.Statuses.StatusType.JobInterruptionSeverity" /> for abandonment of this job, if any.
	/// </summary>
	[Serialize(Optional = true)]
	[PortableHash]
	public int? AbandonOnStatusSeverity;

	[Serialize(Optional = true)]
	[PortableHash]
	public Time PrerequisitesUnmetAbandonDelay = 1.5;

	[Serialize(Optional = true)]
	public AccessWarningLevel AccessWarningLevel = AccessWarningLevel.Strong;

	public readonly PriorityKey PriorityKey;

	/// <summary>
	/// Gets whether parts with this component can be targeted by a CrewSource.
	/// </summary>
	public override bool CanBeCrewSourceTarget => true;

	/// <summary>
	/// Deserializes a PartCrewRules and adds its job priority info to its part.
	/// </summary>
	[GenericConstructor]
	public PartCrewRules(GenericSerialReader reader)
	{
		DisableWhenDeconstructing = true;
		reader.ReflectiveRead(this);
		PriorityKey = new PriorityKey(OverridePriorityPart ?? PartRules.ID, OverridePriorityKey ?? ID);
		if (!OverridePriorityPart.HasValue && PartRules.PriorityInfos.All((PriorityInfo pi) => pi.Key != PriorityKey))
		{
			PartRules.PriorityInfos.Add(new PriorityInfo(PriorityKey, OverridePriorityName ?? Strings.KeyString("JobNames/PartCrew"), DefaultPriority, 0));
		}
	}

	/// <summary>
	/// Creates a new component using these rules.
	/// Can return null if no component should be created.
	/// </summary>
	public override PartComponent CreateComponent()
	{
		return new PartCrew(this);
	}
}
