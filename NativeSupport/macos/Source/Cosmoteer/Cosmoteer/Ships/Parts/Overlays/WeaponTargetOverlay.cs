using System.Runtime.CompilerServices;
using Cosmoteer.Ships.Parts.Weapons;
using Halfling;
using Halfling.Geometry;
using Halfling.Graphics;

namespace Cosmoteer.Ships.Parts.Overlays;

/// <summary>
/// Renders an overlay on top of the weapon's target.
/// </summary>
internal class WeaponTargetOverlay : PartOverlay
{
	private TurretWeapon? _weapon;

	/// <summary>
	/// Gets the rules for this WeaponTargetOverlay component.
	/// </summary>
	public new WeaponTargetOverlayRules Rules
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return Unsafe.As<WeaponTargetOverlayRules>(base.Rules);
		}
	}

	/// <summary>
	/// Creates a new WeaponTargetOverlay component.
	/// </summary>
	public WeaponTargetOverlay(WeaponTargetOverlayRules rules)
		: base(rules)
	{
	}

	/// <summary>
	/// Renders the underlay.
	/// </summary>
	public override void DrawUnderlay(float camScale)
	{
		if (Rules.TargetLineColor.A > 0f && _weapon.Target != null && _weapon.Target.ExistsInSim(Sim))
		{
			App.Graphics.SetToMaterial(null);
			App.Graphics.Draw<Seg>(new Seg(_weapon.WorldLocation, _weapon.Target.WorldCenter, Rules.TargetLineColor));
		}
	}

	/// <summary>
	/// Renders the overlay.
	/// </summary>
	public override void DrawOverlay(float camScale)
	{
		if (Rules.TargetSprite != null && _weapon.Target != null && _weapon.Target.ExistsInSim(Sim))
		{
			float scale = Mathx.Pow(camScale, Rules.CameraScaleExponent);
			Rect r = Rect.CenteredOn(_weapon.Target.WorldCenter, Rules.TargetSprite.Size * scale);
			App.Graphics.SetToMaterial(Rules.TargetSprite);
			App.Graphics.Draw<Quad>(new Quad(r, Rules.TargetSprite));
		}
	}

	/// <summary>
	/// Called when this component is added to a part.
	/// </summary>
	protected sealed override void OnAddedToPart3(Part part)
	{
		_weapon = part.GetComponent<TurretWeapon>(Rules.Weapon);
	}

	/// <summary>
	/// Called when this component is removed from its part.
	/// </summary>
	protected sealed override void OnRemovedFromPart3(Part part)
	{
		_weapon = null;
	}
}
