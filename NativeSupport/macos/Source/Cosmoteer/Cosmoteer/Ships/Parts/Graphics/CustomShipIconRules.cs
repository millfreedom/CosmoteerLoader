using Halfling.Graphics;
using Halfling.PortableHashing;
using Halfling.Serialization;
using Halfling.Timing;

namespace Cosmoteer.Ships.Parts.Graphics;

/// <summary>
/// Stores rules for a part component that causes the ship's indicator to use a custom icon.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[SerialDerivedType(TypeName = "CustomShipIcon")]
[ReflectivePortableHashing(Explicit = true)]
internal class CustomShipIconRules : OperationalPartComponentRules
{
	[Serialize]
	public ISprite Icon;

	[Serialize(Optional = true)]
	public int Weight = 1;

	[Serialize(Optional = true)]
	public Time PulseInterval = 1f;

	[Serialize(Optional = true)]
	public Color PulseColor = Color.White;

	[Serialize(Optional = true)]
	public float? ShowAtZoom;

	/// <summary>
	/// Creates a new component using these rules.
	/// </summary>
	public override PartComponent CreateComponent()
	{
		return new CustomShipIcon(this);
	}
}
