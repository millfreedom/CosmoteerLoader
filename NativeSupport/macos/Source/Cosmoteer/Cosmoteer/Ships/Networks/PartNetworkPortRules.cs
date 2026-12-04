using System.Collections.Generic;
using Cosmoteer.Ships.Blueprints;
using Cosmoteer.Ships.Parts;
using Cosmoteer.Ships.Repairs;
using Cosmoteer.Source.Ships.Blueprints;
using Halfling.Geometry;
using Halfling.PortableHashing;
using Halfling.Serialization;
using Halfling.Serialization.Generic;

namespace Cosmoteer.Ships.Networks;

/// <summary>
/// Rules for <see cref="T:Cosmoteer.Ships.Networks.PartNetworkPort" /> components.
/// <para /> (<inheritdoc cref="T:Cosmoteer.Ships.Networks.PartNetworkPort" />)
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[ReflectivePortableHashing(Explicit = true)]
[SerialDerivedType(TypeName = "NetworkPort")]
internal class PartNetworkPortRules : BasePartNetworkPortRules
{
	/// <summary>
	/// The location of the port.
	/// </summary>
	[Serialize]
	[PortableHash]
	public IntVector2 Location;

	/// <summary>
	/// The orthogonal direction that the port connects in.
	/// </summary>
	[Serialize]
	[PortableHash]
	public OrthogonalRotation Direction;

	public override bool IncludeInLightweightBlueprintUpdates => true;

	[GenericConstructor]
	protected PartNetworkPortRules(GenericSerialReader reader)
		: base(reader)
	{
	}

	public override PartComponent CreateComponent()
	{
		return new PartNetworkPort(this);
	}

	public override BlueprintPartComponent CreateBlueprintComponent()
	{
		return new BlueprintPartNetworkPort(this);
	}

	public override DestroyedPartComponent CreateDestroyedComponent()
	{
		return new DestroyedPartNetworkPort(this);
	}

	public override IEnumerable<(IntVector2 receiver, IntVector2 other)> GetPartCells()
	{
		yield return (receiver: Location, other: Location + Direction.ToVector());
	}
}
