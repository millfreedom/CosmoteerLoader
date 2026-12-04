using System;
using System.Runtime.CompilerServices;
using Cosmoteer.Ships.Parts.Logic;
using Cosmoteer.Ships.Rendering;
using Halfling;
using Halfling.Geometry;
using Halfling.Graphics;
using Halfling.Gui.Quick;

namespace Cosmoteer.Ships.Parts.Graphics;

/// <summary>
/// The base class for part components that render a sprite based on a value.
/// </summary>
internal abstract class BasePartValueSprites : ChainablePartComponent
{
	private ManagedShipQuad? _quad;

	private IPartComponentToggle? _animationToggle;

	private IPartComponentValue? _animationSpeedFactor;

	public new BasePartValueSpritesRules Rules
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return Unsafe.As<BasePartValueSpritesRules>(base.Rules);
		}
	}

	protected BasePartValueSprites(BasePartValueSpritesRules rules)
		: base(rules)
	{
	}

	/// <summary>
	/// Will be called to display any additional expanded debugging UI for this component in the part debugger.
	/// </summary>
	public override void DoExpandedDebugGui(QuickGui gui)
	{
		base.DoExpandedDebugGui(gui);
		PartDebugger.DoExpandableComponentGui(gui, (PartComponent)_animationToggle, "AnimationToggle");
		PartDebugger.DoExpandableComponentGui(gui, (PartComponent)_animationSpeedFactor, "AnimationSpeedFactor");
	}

	protected sealed override void OnAddedToPart2(Part part)
	{
		if (Rules.AnimationToggle.HasValue)
		{
			_animationToggle = part.GetComponent<IPartComponentToggle>(Rules.AnimationToggle.Value);
			_animationToggle.ToggleChanged += OnAnimationSpeedFactorChanged;
		}
		if (Rules.AnimationSpeedFactor.HasValue)
		{
			_animationSpeedFactor = part.GetComponent<IPartComponentValue>(Rules.AnimationSpeedFactor.Value);
			_animationSpeedFactor.ValueChanged += OnAnimationSpeedFactorChanged;
		}
		OnAddedToPart3(part);
	}

	protected virtual void OnAddedToPart3(Part part)
	{
	}

	protected sealed override void OnRemovedFromPart2(Part part)
	{
		if (_animationToggle != null)
		{
			_animationToggle.ToggleChanged -= OnAnimationSpeedFactorChanged;
			_animationToggle = null;
		}
		if (_animationSpeedFactor != null)
		{
			_animationSpeedFactor.ValueChanged -= OnAnimationSpeedFactorChanged;
			_animationSpeedFactor = null;
		}
		OnRemovedFromPart3(part);
	}

	protected virtual void OnRemovedFromPart3(Part part)
	{
	}

	protected sealed override void OnPartAttached()
	{
		OnPartAttached2();
		CreateQuad();
		UpdateSprite();
	}

	protected virtual void OnPartAttached2()
	{
	}

	protected sealed override void OnPartDetaching()
	{
		_quad.Sprite = null;
		_quad = null;
		OnPartDetaching2();
	}

	protected virtual void OnPartDetaching2()
	{
	}

	protected override void OnLocationChanged()
	{
		if (_quad != null)
		{
			_quad.Location = ShipLocation;
		}
	}

	protected override void OnRotationChanged()
	{
		if (_quad != null)
		{
			_quad.Rotation = (Direction)ShipAngle;
		}
	}

	private void OnAnimationSpeedFactorChanged(object? sender, EventArgs e)
	{
		_quad?.UpdateAnimationSpeedFactor(GetAnimSpeedFactor(), Part.Sim?.Clock);
	}

	private void CreateQuad()
	{
		_quad = new ManagedShipQuad(Ship.Renderer.GetLayerQuads(Rules.Layer), null, 0, Part.FlipX, ShipLocation, Vector2.Zero, (Direction)ShipAngle, Ship.WorldUniformScale, Color.White, Ship.Rules.RenderLayers[Rules.Layer].Inflate, 1f, Part.Sim?.Clock);
	}

	protected void UpdateSprite()
	{
		_quad.SetSprite(Rules.GetAtlasSprite(GetRawValue(), GetFallbackMaxValue()), Part.Sim?.Clock);
		_quad.UpdateAnimationSpeedFactor(GetAnimSpeedFactor(), Part.Sim?.Clock);
	}

	protected abstract float GetRawValue();

	protected abstract float GetFallbackMaxValue();

	private float GetAnimSpeedFactor()
	{
		if (_animationToggle == null || _animationToggle.IsToggleOn)
		{
			float t = _animationSpeedFactor?.Value ?? 1f;
			if ((double)Mathx.Abs(t) < 0.0001)
			{
				t = 0f;
			}
			return Mathx.UnclampedLerp(Rules.AnimationSpeedFactorRenormalize, t);
		}
		return 0f;
	}
}
