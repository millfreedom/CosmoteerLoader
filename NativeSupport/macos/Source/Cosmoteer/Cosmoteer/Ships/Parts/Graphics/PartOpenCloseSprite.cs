using System.Runtime.CompilerServices;
using Cosmoteer.Ships.Rendering;
using Halfling;
using Halfling.Geometry;
using Halfling.Graphics;
using Halfling.Timing;

namespace Cosmoteer.Ships.Parts.Graphics;

/// <summary>
/// A part sub-component that displays one of two sprites depending on the state of its OperationalToggle.
/// </summary>
internal class PartOpenCloseSprite : OperationalChainablePartComponent
{
	private ManagedShipQuad? _quad;

	/// <summary>
	/// Gets the rules for this component.
	/// </summary>
	public new PartOpenCloseSpriteRules Rules
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return Unsafe.As<PartOpenCloseSpriteRules>(base.Rules);
		}
	}

	/// <summary>
	/// Creates a new part open/close sprite component.
	/// </summary>
	public PartOpenCloseSprite(PartOpenCloseSpriteRules rules)
		: base(rules)
	{
	}

	/// <summary>
	/// Called when this component's part has been added to a ship.
	/// </summary>
	protected override void OnPartAttached()
	{
		_quad = new ManagedShipQuad(Ship.Renderer.GetLayerQuads(Rules.Layer), IsOperational ? Rules.GetOpenAtlasSpriteForDamage(Part.DamageFraction) : Rules.GetClosedAtlasSpriteForDamage(Part.DamageFraction), 0, Part.FlipX, ShipLocation, Vector2.Zero, (Direction)ShipAngle, Ship.WorldUniformScale, Color.White, Ship.Rules.RenderLayers[Rules.Layer].Inflate, 1f, Ship.Root?.Clock);
		if (Rules.OpenDamageLevelSprites.Length > 1 || Rules.ClosedDamageLevelSprites.Length > 1)
		{
			Part.HealthChanged += OnHealthChanged;
		}
	}

	/// <summary>
	/// Called when this component's part is about to be detached from its ship.
	/// </summary>
	protected override void OnPartDetaching()
	{
		if (Rules.OpenDamageLevelSprites.Length > 1 || Rules.ClosedDamageLevelSprites.Length > 1)
		{
			Part.HealthChanged -= OnHealthChanged;
		}
		_quad.Sprite = null;
		_quad = null;
	}

	/// <summary>
	/// Called when this component becomes operational.
	/// </summary>
	protected override void OnOperational()
	{
		if (_quad != null)
		{
			float damageFraction = Part.DamageFraction;
			AtlasSprite openSprite = Rules.GetOpenAtlasSpriteForDamage(damageFraction);
			AtlasSprite closedSprite = Rules.GetClosedAtlasSpriteForDamage(damageFraction);
			_quad.Sprite = openSprite;
			Time now = Ship.Sim.Clock.Time;
			float t = Mathx.InverseLerp(_quad.AnimationStartTime, _quad.AnimationStartTime + closedSprite.AnimationDuration, now);
			_quad.AnimationStartTime = now - (1f - t) * (float)openSprite.AnimationDuration;
		}
	}

	/// <summary>
	/// Called when this component becomes non-operational.
	/// </summary>
	protected override void OnNonOperational()
	{
		if (_quad != null)
		{
			float damageFraction = Part.DamageFraction;
			AtlasSprite openSprite = Rules.GetOpenAtlasSpriteForDamage(damageFraction);
			AtlasSprite closedSprite = Rules.GetClosedAtlasSpriteForDamage(damageFraction);
			_quad.Sprite = closedSprite;
			Time now = Ship.Sim.Clock.Time;
			float t = Mathx.InverseLerp(_quad.AnimationStartTime, _quad.AnimationStartTime + openSprite.AnimationDuration, now);
			_quad.AnimationStartTime = now - (1f - t) * (float)closedSprite.AnimationDuration;
		}
	}

	/// <summary>
	/// Called when the part's health has changed.
	/// </summary>
	private void OnHealthChanged(Part arg1, int arg2, int arg3, int oldSalvageDamage, int newSalvageDamage)
	{
		if (_quad != null)
		{
			if (IsOperational)
			{
				_quad.Sprite = Rules.GetOpenAtlasSpriteForDamage(Part.DamageFraction);
			}
			else
			{
				_quad.Sprite = Rules.GetClosedAtlasSpriteForDamage(Part.DamageFraction);
			}
		}
	}

	/// <summary>
	/// Called when this part component's location has changed.
	/// </summary>
	protected override void OnLocationChanged()
	{
		if (_quad != null)
		{
			_quad.Location = ShipLocation;
		}
	}

	/// <summary>
	/// Called when this part component's rotation has changed.
	/// </summary>
	protected override void OnRotationChanged()
	{
		if (_quad != null)
		{
			_quad.Rotation = (Direction)ShipAngle;
		}
	}
}
