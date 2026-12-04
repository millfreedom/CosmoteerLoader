using Cosmoteer.Data;
using Cosmoteer.Simulation.MediaEffects;
using Halfling;
using Halfling.Geometry;
using Halfling.PortableHashing;
using Halfling.Serialization;
using Halfling.Timing;

namespace Cosmoteer.Ships.Parts.Crew;

/// <summary>
/// Stores rules for a part airlock component.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[SerialDerivedType(TypeName = "Airlock")]
[ReflectivePortableHashing(Explicit = true)]
internal class AirlockRules : OperationalPartComponentRules
{
	[Serialize]
	[PortableHash]
	public Vector2 EnterExitPoint;

	[Serialize]
	[PortableHash]
	public Range<float> NuggetEjectVelocity;

	[Serialize]
	[PortableHash]
	public Range<Angle> NuggetEjectDirection;

	[Serialize]
	[PortableHash]
	public Time NuggetEjectDoorOpenDuration;

	[Serialize(Optional = true)]
	[PortableHash]
	public Rect? UITileRect;

	[Serialize(Optional = true)]
	[PortableHash]
	public ID<PartComponentRules>? EntryToggle;

	[Serialize(Optional = true)]
	[PortableHash]
	public ID<PartComponentRules>? ExitToggle;

	[Serialize(Optional = true)]
	public MultiMediaEffectRules? CrewLeaveEffects;

	[Serialize(Optional = true)]
	public MultiMediaEffectRules? CrewEnterEffects;

	/// <summary>
	/// Creates a new component using these rules.
	/// Can return null if no component should be created.
	/// </summary>
	public override PartComponent CreateComponent()
	{
		return new Airlock(this);
	}
}
