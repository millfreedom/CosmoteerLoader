using System.Collections.Generic;
using Halfling.Scene2D;
using Halfling.Serialization;
using Halfling.Serialization.Generic;

namespace Cosmoteer.Ships.Special;

/// <summary>
/// The base class for ship components that don't exist on all ships.
/// Any special ship components attached to a ship through Ship.AddSpecialComponent() will be serialized.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[SerialBaseType(Explicit = true, ValueFieldName = "")]
internal abstract class SpecialShipComponent : ShipComponent
{
	/// <summary>
	/// Creates a new SpecialShipComponent.
	/// </summary>
	protected SpecialShipComponent()
	{
	}

	/// <summary>
	/// Reads a SpecialShipComponent from the specified reader.
	/// </summary>
	protected SpecialShipComponent(GenericSerialReader reader)
	{
		reader.ReflectiveRead(this);
	}

	/// <summary>
	/// Copies the state of this SpecialShipComponent to any matching stasis components in the specified collection.
	/// </summary>
	public virtual void CopyToStasisComponents(IEnumerable<SceneComponent> components)
	{
	}

	/// <summary>
	/// Copies the state of this SpecialShipComponent from any matching stasis components in the specified collection.
	/// </summary>
	public virtual void CopyFromStasisComponents(IEnumerable<SceneComponent> components)
	{
	}
}
