using System;
using System.Runtime.CompilerServices;
using Cosmoteer.Ships.Parts.Construction;
using Cosmoteer.Ships.Parts.Logic;
using Cosmoteer.Ships.Rendering;
using Halfling;
using Halfling.Geometry;
using Halfling.Graphics;

namespace Cosmoteer.Ships.Parts.Graphics;

/// <summary>
/// A part sub-component that renders a sprite, possibly attached to another component.
/// </summary>
internal class PartSprite : OperationalChainablePartComponent
{
	private ManagedAtlasQuad? _quad;

	private IComponentTriggerProvider? _resetAnimationTrigger;

	private IPartComponentColor? _getColorFrom;

	private float _animStartTime;

	/// <summary>
	/// Gets the rules for this part sprite.
	/// </summary>
	public new PartSpriteRules Rules
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return Unsafe.As<PartSpriteRules>(base.Rules);
		}
	}

	/// <summary>
	/// Creates a new part sprite component.
	/// </summary>
	public PartSprite(PartSpriteRules rules)
		: base(rules)
	{
	}

	/// <summary>
	/// Called when this component is added to a part.
	/// </summary>
	protected sealed override void OnAddedToPart3(Part part)
	{
		if (Rules.ResetAnimationTrigger != null)
		{
			_resetAnimationTrigger = Rules.ResetAnimationTrigger.Get(part);
			_resetAnimationTrigger.Triggered += OnResetAnimation;
		}
		if (Rules.GetColorFrom.HasValue)
		{
			_getColorFrom = part.GetComponent<IPartComponentColor>(Rules.GetColorFrom.Value);
			_getColorFrom.ColorChanged += OnColorChanged;
		}
	}

	/// <summary>
	/// Called when this component is removed from its part.
	/// </summary>
	protected sealed override void OnRemovedFromPart3(Part part)
	{
		if (_resetAnimationTrigger != null)
		{
			_resetAnimationTrigger.Triggered -= OnResetAnimation;
			_resetAnimationTrigger = null;
		}
		if (_getColorFrom != null)
		{
			_getColorFrom.ColorChanged -= OnColorChanged;
			_getColorFrom = null;
		}
	}

	/// <summary>
	/// Called when this component becomes operational.
	/// </summary>
	protected sealed override void OnOperational()
	{
		int randomHash = GetShipCellHash(Part.Location);
		int spriteIndex = Mathx.Abs(randomHash % Rules.RandomDamageLevelSprites.Length);
		float damage = (Rules.UseConstructionProgressAsDamage ? PartConstructionTracker.GetConstructionTracker(Part).Color.R : Part.DamageFraction);
		AtlasSprite sprite = Rules.GetAtlasSpriteForDamage(spriteIndex, damage);
		_animStartTime = sprite.GetAnimationStartTime(Part.Sim?.Clock);
		_quad = Ship.Renderer.GetLayerQuads(Rules.Layer).CreateQuad(MakeQuad(sprite, randomHash), sprite.SubLayerIndex);
		if (Rules.HasDamageLevels)
		{
			if (Rules.UseConstructionProgressAsDamage)
			{
				PartConstructionTracker.GetConstructionTracker(Part).ColorChanged += OnConstructionColorChanged;
			}
			else
			{
				Part.HealthChanged += OnHealthChanged;
			}
		}
	}

	/// <summary>
	/// Called when this component becomes non-operational.
	/// </summary>
	protected sealed override void OnNonOperational()
	{
		if (Rules.HasDamageLevels)
		{
			if (Rules.UseConstructionProgressAsDamage)
			{
				PartConstructionTracker.GetConstructionTracker(Part).ColorChanged -= OnConstructionColorChanged;
			}
			else
			{
				Part.HealthChanged -= OnHealthChanged;
			}
		}
		if (_quad != null)
		{
			_quad.Dispose();
			_quad = null;
		}
	}

	/// <summary>
	/// Called when this part component's location has changed.
	/// </summary>
	protected override void OnLocationChanged()
	{
		RefreshQuad();
	}

	/// <summary>
	/// Called when this part component's rotation has changed.
	/// </summary>
	protected override void OnRotationChanged()
	{
		RefreshQuad();
	}

	/// <summary>
	/// Called when the provided color has changed.
	/// </summary>
	private void OnColorChanged(object? sender, EventArgs e)
	{
		RefreshQuad();
	}

	/// <summary>
	/// Called when the animation start time should be reset to the current time.
	/// </summary>
	private void OnResetAnimation(object? sender, EventArgs e)
	{
		if (Part != null)
		{
			_animStartTime = Part.Sim.Clock.Time;
			RefreshQuad();
		}
	}

	/// <summary>
	/// Called when the part's health has changed.
	/// </summary>
	private void OnHealthChanged(Part part, int oldHealth, int newHealth, int oldSalvageDamage, int newSalvageDamage)
	{
		RefreshQuad();
	}

	/// <summary>
	/// Called when this part's construction color has changed.
	/// </summary>
	private void OnConstructionColorChanged(object? sender, EventArgs e)
	{
		RefreshQuad();
	}

	/// <summary>
	/// Refreshes the rendered quad.
	/// </summary>
	private void RefreshQuad()
	{
		if (_quad != null)
		{
			int randomHash = GetShipCellHash(Part.Location);
			int spriteIndex = Mathx.Abs(randomHash % Rules.RandomDamageLevelSprites.Length);
			float damage = (Rules.UseConstructionProgressAsDamage ? PartConstructionTracker.GetConstructionTracker(Part).Color.R : Part.DamageFraction);
			AtlasSprite sprite = Rules.GetAtlasSpriteForDamage(spriteIndex, damage);
			_quad.Data = MakeQuad(sprite, randomHash);
		}
	}

	/// <summary>
	/// Returns the current quad for this sprite.
	/// </summary>
	private AtlasQuad MakeQuad(AtlasSprite sprite, int randomHash)
	{
		Vector2 size = sprite.Size;
		Rect rect = new Rect(ShipLocation - size / 2f + sprite.Offset, in size);
		Color color = _getColorFrom?.Color ?? Color.White;
		int uvRot = (Rules.RandomUVRotation ? Mathx.Abs(randomHash % 4) : 0);
		return new AtlasQuad(rect, color, ShipAngle, _animStartTime, 1f, sprite, Ship.WorldUniformScale, uvRot, Part.FlipX);
	}
}
