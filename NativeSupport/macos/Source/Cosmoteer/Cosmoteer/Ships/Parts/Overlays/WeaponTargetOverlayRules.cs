using Cosmoteer.Data;
using Halfling.Graphics;
using Halfling.PortableHashing;
using Halfling.Serialization;

namespace Cosmoteer.Ships.Parts.Overlays;

/// <summary>
/// Stores rules for a weapon target overlay component.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[SerialDerivedType(TypeName = "WeaponTargetOverlay")]
[ReflectivePortableHashing(Explicit = true)]
internal class WeaponTargetOverlayRules : PartOverlayRules
{
	[Serialize]
	public ID<PartComponentRules> Weapon;

	[Serialize(Optional = true)]
	public Sprite? TargetSprite;

	[Serialize(Optional = true)]
	public float CameraScaleExponent;

	[Serialize(Optional = true)]
	public Color TargetLineColor;

	/// <summary>
	/// Creates a new component using these rules.
	/// Can return null if no component should be created.
	/// </summary>
	public override PartComponent CreateComponent()
	{
		return new WeaponTargetOverlay(this);
	}
}
