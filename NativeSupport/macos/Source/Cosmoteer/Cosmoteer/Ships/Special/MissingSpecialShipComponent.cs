using Halfling.Scene2D;
using Halfling.Serialization;
using Halfling.Timing;

namespace Cosmoteer.Ships.Special;

/// <summary>
/// A subclass of SpecialShipComponent that does nothing but remove itself.
/// Used for special ship components that have been removed from the game so as not to break saves.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[SerialDerivedType(TypeName = "ShipDamageTracker")]
internal class MissingSpecialShipComponent : SpecialShipComponent
{
	/// <summary>
	/// Updates this component at a fixed rate. By overriding this method, this component will be automatically
	/// inserted into the SceneRoot's FixedUpdateables collection.
	/// </summary>
	protected override void FixedUpdate(FixedUpdater fixedUpdater, SceneRoot root)
	{
		Ship.RemoveSpecialComponent(this);
	}
}
