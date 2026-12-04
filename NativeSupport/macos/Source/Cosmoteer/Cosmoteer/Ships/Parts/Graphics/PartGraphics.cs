using System;
using System.Runtime.CompilerServices;
using Cosmoteer.Ships.Parts.Construction;
using Cosmoteer.Ships.Parts.Logic;
using Cosmoteer.Ships.Rendering;
using Halfling;
using Halfling.Geometry;
using Halfling.Graphics;
using Halfling.Gui.Quick;
using Halfling.Scene2D;
using Halfling.Timing;

namespace Cosmoteer.Ships.Parts.Graphics;

/// <summary>
/// A part sub-components that renders the graphics for a part depending on its damage level and operational status.
/// </summary>
internal class PartGraphics : OperationalChainablePartComponent
{
	[Flags]
	private enum ColorUpdateFlags
	{
		/// <summary>
		/// Quad colors require updating
		/// </summary>
		Dirty = 1,
		/// <summary>
		/// Currently registered to event for color update
		/// </summary>
		Registered = 2
	}

	private IPartComponentToggle? _doodadToggle;

	private IPartComponentToggle? _animationToggle;

	private IPartComponentValue? _animationSpeedFactor;

	private IComponentTriggerProvider? _resetAnimationTrigger;

	private IPartComponentColor? _getColorFrom;

	private ManagedShipQuad? _floor;

	private ManagedShipQuad? _operationalDoodad;

	private ManagedShipQuad? _nonOperationalDoodad;

	private ManagedShipQuad? _toggleOnDoodad;

	private ManagedShipQuad? _toggleOffDoodad;

	private ManagedShipQuad? _operationalLighting;

	private ManagedShipQuad? _walls;

	private ManagedShipQuad? _wallsStencil;

	private ManagedShipQuad? _roof;

	private ManagedShipQuad? _operationalRoofDoodad;

	private ManagedShipQuad? _nonOperationalRoofDoodad;

	private ManagedShipQuad? _operationalRoofLighting;

	private ColorUpdateFlags _colorUpdateStatus;

	/// <summary>
	/// Gets the rules for this part graphics.
	/// </summary>
	public new PartGraphicsRules Rules
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return Unsafe.As<PartGraphicsRules>(base.Rules);
		}
	}

	/// <summary>
	/// Creates a new part graphics component.
	/// </summary>
	public PartGraphics(PartGraphicsRules rules)
		: base(rules)
	{
	}

	/// <summary>
	/// Will be called to display any additional expanded debugging UI for this component in the part debugger.
	/// </summary>
	public override void DoExpandedDebugGui(QuickGui gui)
	{
		base.DoExpandedDebugGui(gui);
		PartDebugger.DoExpandableComponentGui(gui, (PartComponent)_doodadToggle, "DoodadToggle");
		PartDebugger.DoExpandableComponentGui(gui, (PartComponent)_animationToggle, "AnimationToggle");
		PartDebugger.DoExpandableComponentGui(gui, (PartComponent)_animationSpeedFactor, "AnimationSpeedFactor");
		PartDebugger.DoComponentTriggerProviderGui(gui, _resetAnimationTrigger, "ResetAnimationTrigger");
	}

	/// <summary>
	/// Called when this component is added to a part.
	/// </summary>
	protected override void OnAddedToPart3(Part part)
	{
		if (Rules.DoodadToggle.HasValue)
		{
			_doodadToggle = part.GetComponent<IPartComponentToggle>(Rules.DoodadToggle.Value);
			_doodadToggle.ToggleChanged += OnDoodadToggleChanged;
		}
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
		if (Rules.UseConstructionProgressAsDamage)
		{
			PartConstructionTracker.GetConstructionTracker(part).ColorChanged += OnConstructionColorChanged;
		}
		else
		{
			part.HealthChanged += OnPartHealthChanged;
		}
	}

	/// <summary>
	/// Called when this component is removed from its part.
	/// </summary>
	protected override void OnRemovedFromPart3(Part part)
	{
		if (_doodadToggle != null)
		{
			_doodadToggle.ToggleChanged -= OnDoodadToggleChanged;
			_doodadToggle = null;
		}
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
		if (Rules.UseConstructionProgressAsDamage)
		{
			PartConstructionTracker.GetConstructionTracker(part).ColorChanged -= OnConstructionColorChanged;
		}
		else
		{
			part.HealthChanged -= OnPartHealthChanged;
		}
	}

	/// <summary>
	/// Called when this component's part has been added to a ship.
	/// </summary>
	protected override void OnPartAttached()
	{
		CreateQuads();
		UpdateSprites();
	}

	/// <summary>
	/// Called when this component's part is about to be detached from its ship.
	/// </summary>
	protected override void OnPartDetaching()
	{
		ClearSprites();
		_floor = null;
		_operationalDoodad = null;
		_nonOperationalDoodad = null;
		_toggleOnDoodad = null;
		_toggleOffDoodad = null;
		_operationalLighting = null;
		_walls = null;
		_wallsStencil = null;
		_roof = null;
		_operationalRoofDoodad = null;
		_nonOperationalRoofDoodad = null;
		_operationalRoofLighting = null;
		if (_colorUpdateStatus.HasFlag(ColorUpdateFlags.Registered))
		{
			Ship.Renderer.BeforeDraw -= UpdateColor;
			_colorUpdateStatus &= ~ColorUpdateFlags.Registered;
		}
	}

	/// <summary>
	/// Called when the animation speed factor has changed.
	/// </summary>
	private void OnAnimationSpeedFactorChanged(object? sender, EventArgs e)
	{
		if (Ship != null)
		{
			float f = GetAnimSpeedFactor();
			Clock clock = Part.Sim?.Clock;
			_floor?.UpdateAnimationSpeedFactor(f, clock);
			_operationalDoodad?.UpdateAnimationSpeedFactor(f, clock);
			_nonOperationalDoodad?.UpdateAnimationSpeedFactor(f, clock);
			_toggleOnDoodad?.UpdateAnimationSpeedFactor(f, clock);
			_toggleOffDoodad?.UpdateAnimationSpeedFactor(f, clock);
			_operationalLighting?.UpdateAnimationSpeedFactor(f, clock);
			_walls?.UpdateAnimationSpeedFactor(f, clock);
			_wallsStencil?.UpdateAnimationSpeedFactor(f, clock);
			_roof?.UpdateAnimationSpeedFactor(f, clock);
			_operationalRoofDoodad?.UpdateAnimationSpeedFactor(f, clock);
			_nonOperationalRoofDoodad?.UpdateAnimationSpeedFactor(f, clock);
			_operationalRoofLighting?.UpdateAnimationSpeedFactor(f, clock);
		}
	}

	/// <summary>
	/// Called when this part's operational or structural health has been changed.
	/// </summary>
	private void OnPartHealthChanged(Part part, int oldHealth, int newHealth, int oldSalvageDamage, int newSalvageDamage)
	{
		if (Ship != null)
		{
			UpdateSprites();
		}
	}

	/// <summary>
	/// Called when this part's construction color has changed.
	/// </summary>
	private void OnConstructionColorChanged(object? sender, EventArgs e)
	{
		if (Ship != null)
		{
			UpdateSprites();
		}
	}

	/// <summary>
	/// Called when the doodad toggle has changed.
	/// </summary>
	private void OnDoodadToggleChanged(object? sender, EventArgs e)
	{
		if (Ship != null)
		{
			UpdateSprites();
		}
	}

	/// <summary>
	/// Called when this component becomes operational.
	/// </summary>
	protected override void OnOperational()
	{
		if (Ship != null)
		{
			UpdateSprites();
		}
	}

	/// <summary>
	/// Called when this component becomes non-operational.
	/// </summary>
	protected override void OnNonOperational()
	{
		if (Ship != null)
		{
			UpdateSprites();
		}
	}

	/// <summary>
	/// Called when this part component's location has changed.
	/// </summary>
	protected override void OnLocationChanged()
	{
		if (Ship != null)
		{
			Vector2 loc = ShipLocation;
			if (_floor != null)
			{
				_floor.Location = loc;
			}
			if (_operationalDoodad != null)
			{
				_operationalDoodad.Location = loc;
			}
			if (_nonOperationalDoodad != null)
			{
				_nonOperationalDoodad.Location = loc;
			}
			if (_toggleOnDoodad != null)
			{
				_toggleOnDoodad.Location = loc;
			}
			if (_toggleOffDoodad != null)
			{
				_toggleOffDoodad.Location = loc;
			}
			if (_operationalLighting != null)
			{
				_operationalLighting.Location = loc;
			}
			if (_walls != null)
			{
				_walls.Location = loc;
			}
			if (_wallsStencil != null)
			{
				_wallsStencil.Location = loc;
			}
			if (_roof != null)
			{
				_roof.Location = loc;
			}
			if (_operationalRoofDoodad != null)
			{
				_operationalRoofDoodad.Location = loc;
			}
			if (_nonOperationalRoofDoodad != null)
			{
				_nonOperationalRoofDoodad.Location = loc;
			}
			if (_operationalRoofLighting != null)
			{
				_operationalRoofLighting.Location = loc;
			}
		}
	}

	/// <summary>
	/// Called when this part component's rotation has changed.
	/// </summary>
	protected override void OnRotationChanged()
	{
		if (Ship != null)
		{
			Direction rot = (Direction)ShipAngle;
			if (_floor != null)
			{
				_floor.Rotation = rot;
			}
			if (_operationalDoodad != null)
			{
				_operationalDoodad.Rotation = rot;
			}
			if (_nonOperationalDoodad != null)
			{
				_nonOperationalDoodad.Rotation = rot;
			}
			if (_toggleOnDoodad != null)
			{
				_toggleOnDoodad.Rotation = rot;
			}
			if (_toggleOffDoodad != null)
			{
				_toggleOffDoodad.Rotation = rot;
			}
			if (_operationalLighting != null)
			{
				_operationalLighting.Rotation = rot;
			}
			if (_walls != null)
			{
				_walls.Rotation = rot;
			}
			if (_wallsStencil != null)
			{
				_wallsStencil.Rotation = rot;
			}
			if (_roof != null)
			{
				_roof.Rotation = rot;
			}
			if (_operationalRoofDoodad != null)
			{
				_operationalRoofDoodad.Rotation = rot;
			}
			if (_nonOperationalRoofDoodad != null)
			{
				_nonOperationalRoofDoodad.Rotation = rot;
			}
			if (_operationalRoofLighting != null)
			{
				_operationalRoofLighting.Rotation = rot;
			}
		}
	}

	/// <summary>
	/// Called when this part component's color has changed.
	/// </summary>
	protected void OnColorChanged(object? sender, EventArgs e)
	{
		if (Ship != null && !_colorUpdateStatus.HasFlag(ColorUpdateFlags.Dirty))
		{
			_colorUpdateStatus |= ColorUpdateFlags.Dirty;
			if (!_colorUpdateStatus.HasFlag(ColorUpdateFlags.Registered))
			{
				Ship.Renderer.BeforeDraw += UpdateColor;
				_colorUpdateStatus |= ColorUpdateFlags.Registered;
			}
		}
	}

	/// <summary>
	/// Clears all current sprites.
	/// </summary>
	private void ClearSprites()
	{
		if (_floor != null)
		{
			_floor.Sprite = null;
		}
		if (_operationalDoodad != null)
		{
			_operationalDoodad.Sprite = null;
		}
		if (_nonOperationalDoodad != null)
		{
			_nonOperationalDoodad.Sprite = null;
		}
		if (_toggleOnDoodad != null)
		{
			_toggleOnDoodad.Sprite = null;
		}
		if (_toggleOffDoodad != null)
		{
			_toggleOffDoodad.Sprite = null;
		}
		if (_operationalLighting != null)
		{
			_operationalLighting.Sprite = null;
		}
		if (_walls != null)
		{
			_walls.Sprite = null;
		}
		if (_wallsStencil != null)
		{
			_wallsStencil.Sprite = null;
		}
		if (_roof != null)
		{
			_roof.Sprite = null;
		}
		if (_operationalRoofDoodad != null)
		{
			_operationalRoofDoodad.Sprite = null;
		}
		if (_nonOperationalRoofDoodad != null)
		{
			_nonOperationalRoofDoodad.Sprite = null;
		}
		if (_operationalRoofLighting != null)
		{
			_operationalRoofLighting.Sprite = null;
		}
	}

	/// <summary>
	/// Creates the managed ship quads.
	/// </summary>
	private void CreateQuads()
	{
		Vector2 loc = ShipLocation;
		Direction rot = (Direction)ShipAngle;
		bool flipX = Part.FlipX;
		float shipScale = Ship.WorldUniformScale;
		Color color = _getColorFrom?.Color ?? Color.White;
		float animSpeedFactor = GetAnimSpeedFactor();
		Clock clock = Part.Sim?.Clock;
		int? randomRot = null;
		if (Rules.Floor != null)
		{
			_floor = new ManagedShipQuad(Ship.Renderer.GetLayerQuads(Rules.Floor.Layer), null, Rules.Floor.RandomUVRotation ? _GetRandomRot() : 0, flipX, loc, Rules.Floor.Offset, rot, shipScale, color, Ship.Rules.RenderLayers[Rules.Floor.Layer].Inflate, animSpeedFactor, clock);
		}
		if (Rules.OperationalDoodad != null)
		{
			_operationalDoodad = new ManagedShipQuad(Ship.Renderer.GetLayerQuads(Rules.OperationalDoodad.Layer), null, Rules.OperationalDoodad.RandomUVRotation ? _GetRandomRot() : 0, flipX, loc, Rules.OperationalDoodad.Offset, rot, shipScale, color, Ship.Rules.RenderLayers[Rules.OperationalDoodad.Layer].Inflate, animSpeedFactor, clock);
		}
		if (Rules.NonOperationalDoodad != null)
		{
			_nonOperationalDoodad = new ManagedShipQuad(Ship.Renderer.GetLayerQuads(Rules.NonOperationalDoodad.Layer), null, Rules.NonOperationalDoodad.RandomUVRotation ? _GetRandomRot() : 0, flipX, loc, Rules.NonOperationalDoodad.Offset, rot, shipScale, color, Ship.Rules.RenderLayers[Rules.NonOperationalDoodad.Layer].Inflate, animSpeedFactor, clock);
		}
		if (Rules.ToggleOnDoodad != null)
		{
			_toggleOnDoodad = new ManagedShipQuad(Ship.Renderer.GetLayerQuads(Rules.ToggleOnDoodad.Layer), null, Rules.ToggleOnDoodad.RandomUVRotation ? _GetRandomRot() : 0, flipX, loc, Rules.ToggleOnDoodad.Offset, rot, shipScale, color, Ship.Rules.RenderLayers[Rules.ToggleOnDoodad.Layer].Inflate, animSpeedFactor, clock);
		}
		if (Rules.ToggleOffDoodad != null)
		{
			_toggleOffDoodad = new ManagedShipQuad(Ship.Renderer.GetLayerQuads(Rules.ToggleOffDoodad.Layer), null, Rules.ToggleOffDoodad.RandomUVRotation ? _GetRandomRot() : 0, flipX, loc, Rules.ToggleOffDoodad.Offset, rot, shipScale, color, Ship.Rules.RenderLayers[Rules.ToggleOffDoodad.Layer].Inflate, animSpeedFactor, clock);
		}
		if (Rules.OperationalLighting != null)
		{
			_operationalLighting = new ManagedShipQuad(Ship.Renderer.GetLayerQuads(Rules.OperationalLighting.Layer), null, Rules.OperationalLighting.RandomUVRotation ? _GetRandomRot() : 0, flipX, loc, Rules.OperationalLighting.Offset, rot, shipScale, color, Ship.Rules.RenderLayers[Rules.OperationalLighting.Layer].Inflate, animSpeedFactor, clock);
		}
		if (Rules.Walls != null)
		{
			_walls = new ManagedShipQuad(Ship.Renderer.GetLayerQuads(Rules.Walls.Layer), null, Rules.Walls.RandomUVRotation ? _GetRandomRot() : 0, flipX, loc, Rules.Walls.Offset, rot, shipScale, color, Ship.Rules.RenderLayers[Rules.Walls.Layer].Inflate, animSpeedFactor, clock);
		}
		if (Rules.WallsStencil != null)
		{
			_wallsStencil = new ManagedShipQuad(Ship.Renderer.GetLayerQuads(Rules.WallsStencil.Layer), null, Rules.WallsStencil.RandomUVRotation ? _GetRandomRot() : 0, flipX, loc, Rules.WallsStencil.Offset, rot, shipScale, color, Ship.Rules.RenderLayers[Rules.WallsStencil.Layer].Inflate, animSpeedFactor, clock);
		}
		if (Rules.Roof != null)
		{
			_roof = new ManagedShipQuad(Ship.Renderer.GetLayerQuads(Rules.Roof.Layer), null, Rules.Roof.RandomUVRotation ? _GetRandomRot() : 0, flipX, loc, Rules.Roof.Offset, rot, shipScale, color, Ship.Rules.RenderLayers[Rules.Roof.Layer].Inflate, animSpeedFactor, clock);
		}
		if (Rules.OperationalRoofDoodad != null)
		{
			_operationalRoofDoodad = new ManagedShipQuad(Ship.Renderer.GetLayerQuads(Rules.OperationalRoofDoodad.Layer), null, Rules.OperationalRoofDoodad.RandomUVRotation ? _GetRandomRot() : 0, flipX, loc, Rules.OperationalRoofDoodad.Offset, rot, shipScale, color, Ship.Rules.RenderLayers[Rules.OperationalRoofDoodad.Layer].Inflate, animSpeedFactor, clock);
		}
		if (Rules.NonOperationalRoofDoodad != null)
		{
			_nonOperationalRoofDoodad = new ManagedShipQuad(Ship.Renderer.GetLayerQuads(Rules.NonOperationalRoofDoodad.Layer), null, Rules.NonOperationalRoofDoodad.RandomUVRotation ? _GetRandomRot() : 0, flipX, loc, Rules.NonOperationalRoofDoodad.Offset, rot, shipScale, color, Ship.Rules.RenderLayers[Rules.NonOperationalRoofDoodad.Layer].Inflate, animSpeedFactor, clock);
		}
		if (Rules.OperationalRoofLighting != null)
		{
			_operationalRoofLighting = new ManagedShipQuad(Ship.Renderer.GetLayerQuads(Rules.OperationalRoofLighting.Layer), null, Rules.OperationalRoofLighting.RandomUVRotation ? _GetRandomRot() : 0, flipX, loc, Rules.OperationalRoofLighting.Offset, rot, shipScale, color, Ship.Rules.RenderLayers[Rules.OperationalRoofLighting.Layer].Inflate, animSpeedFactor, clock);
		}
		int _GetRandomRot()
		{
			int valueOrDefault = randomRot.GetValueOrDefault();
			if (!randomRot.HasValue)
			{
				valueOrDefault = Mathx.Abs(GetShipCellHash(Part.Location) % 4);
				randomRot = valueOrDefault;
				return valueOrDefault;
			}
			return valueOrDefault;
		}
	}

	/// <summary>
	/// Updates all sprites based on the current state of the part.
	/// </summary>
	private void UpdateSprites()
	{
		float damageFraction = (Rules.UseConstructionProgressAsDamage ? PartConstructionTracker.GetConstructionTracker(Part).Color.R : Part.DamageFraction);
		Clock clock = Part.Sim?.Clock;
		_floor?.SetSprite(Rules.Floor.GetAtlasSpriteForDamage(damageFraction), clock);
		if (_operationalDoodad != null)
		{
			if (IsOperational)
			{
				_operationalDoodad.SetSprite(Rules.OperationalDoodad.GetAtlasSpriteForDamage(damageFraction), clock);
			}
			else
			{
				_operationalDoodad.Sprite = null;
			}
		}
		if (_nonOperationalDoodad != null)
		{
			if (!IsOperational)
			{
				_nonOperationalDoodad.SetSprite(Rules.NonOperationalDoodad.GetAtlasSpriteForDamage(damageFraction), clock);
			}
			else
			{
				_nonOperationalDoodad.Sprite = null;
			}
		}
		if (_toggleOnDoodad != null)
		{
			if (_doodadToggle.IsToggleOn && (Rules.ShowToggledDoodadsWhenNotOperational || IsOperational))
			{
				_toggleOnDoodad.SetSprite(Rules.ToggleOnDoodad.GetAtlasSpriteForDamage(damageFraction), clock);
			}
			else
			{
				_toggleOnDoodad.Sprite = null;
			}
		}
		if (_toggleOffDoodad != null)
		{
			if (!_doodadToggle.IsToggleOn && (Rules.ShowToggledDoodadsWhenNotOperational || IsOperational))
			{
				_toggleOffDoodad.SetSprite(Rules.ToggleOffDoodad.GetAtlasSpriteForDamage(damageFraction), clock);
			}
			else
			{
				_toggleOffDoodad.Sprite = null;
			}
		}
		if (_operationalLighting != null)
		{
			if (IsOperational)
			{
				_operationalLighting.SetSprite(Rules.OperationalLighting.GetAtlasSpriteForDamage(damageFraction), clock);
			}
			else
			{
				_operationalLighting.Sprite = null;
			}
		}
		_walls?.SetSprite(Rules.Walls.GetAtlasSpriteForDamage(damageFraction), clock);
		_wallsStencil?.SetSprite(Rules.WallsStencil.GetAtlasSpriteForDamage(damageFraction), clock);
		_roof?.SetSprite(Rules.Roof.GetAtlasSpriteForDamage(damageFraction), clock);
		if (_operationalRoofDoodad != null)
		{
			if (IsOperational)
			{
				_operationalRoofDoodad.SetSprite(Rules.OperationalRoofDoodad.GetAtlasSpriteForDamage(damageFraction), clock);
			}
			else
			{
				_operationalRoofDoodad.Sprite = null;
			}
		}
		if (_nonOperationalRoofDoodad != null)
		{
			if (!IsOperational)
			{
				_nonOperationalRoofDoodad.SetSprite(Rules.NonOperationalRoofDoodad.GetAtlasSpriteForDamage(damageFraction), clock);
			}
			else
			{
				_nonOperationalRoofDoodad.Sprite = null;
			}
		}
		if (_operationalRoofLighting != null)
		{
			if (IsOperational)
			{
				_operationalRoofLighting.SetSprite(Rules.OperationalRoofLighting.GetAtlasSpriteForDamage(damageFraction), clock);
			}
			else
			{
				_operationalRoofLighting.Sprite = null;
			}
		}
	}

	private void UpdateColor(object? sender, DrawEventArgs e)
	{
		if (!_colorUpdateStatus.HasFlag(ColorUpdateFlags.Dirty))
		{
			Ship.Renderer.BeforeDraw -= UpdateColor;
			_colorUpdateStatus &= ~ColorUpdateFlags.Registered;
			return;
		}
		Color color = _getColorFrom.Color;
		if (_floor != null)
		{
			_floor.Color = color;
		}
		if (_operationalDoodad != null)
		{
			_operationalDoodad.Color = color;
		}
		if (_nonOperationalDoodad != null)
		{
			_nonOperationalDoodad.Color = color;
		}
		if (_toggleOnDoodad != null)
		{
			_toggleOnDoodad.Color = color;
		}
		if (_toggleOffDoodad != null)
		{
			_toggleOffDoodad.Color = color;
		}
		if (_operationalLighting != null)
		{
			_operationalLighting.Color = color;
		}
		if (_walls != null)
		{
			_walls.Color = color;
		}
		if (_wallsStencil != null)
		{
			_wallsStencil.Color = color;
		}
		if (_roof != null)
		{
			_roof.Color = color;
		}
		if (_operationalRoofDoodad != null)
		{
			_operationalRoofDoodad.Color = color;
		}
		if (_nonOperationalRoofDoodad != null)
		{
			_nonOperationalRoofDoodad.Color = color;
		}
		if (_operationalRoofLighting != null)
		{
			_operationalRoofLighting.Color = color;
		}
		_colorUpdateStatus &= ~ColorUpdateFlags.Dirty;
	}

	/// <summary>
	/// Called when the animation start time should be reset to the current time.
	/// </summary>
	private void OnResetAnimation(object? sender, EventArgs e)
	{
		if (Part?.Sim != null)
		{
			Time now = Part.Sim.Clock.Time;
			if (_floor != null)
			{
				_floor.AnimationStartTime = now;
			}
			if (_operationalDoodad != null)
			{
				_operationalDoodad.AnimationStartTime = now;
			}
			if (_nonOperationalDoodad != null)
			{
				_nonOperationalDoodad.AnimationStartTime = now;
			}
			if (_toggleOnDoodad != null)
			{
				_toggleOnDoodad.AnimationStartTime = now;
			}
			if (_toggleOffDoodad != null)
			{
				_toggleOffDoodad.AnimationStartTime = now;
			}
			if (_operationalLighting != null)
			{
				_operationalLighting.AnimationStartTime = now;
			}
			if (_walls != null)
			{
				_walls.AnimationStartTime = now;
			}
			if (_wallsStencil != null)
			{
				_wallsStencil.AnimationStartTime = now;
			}
			if (_roof != null)
			{
				_roof.AnimationStartTime = now;
			}
			if (_operationalRoofDoodad != null)
			{
				_operationalRoofDoodad.AnimationStartTime = now;
			}
			if (_nonOperationalRoofDoodad != null)
			{
				_nonOperationalRoofDoodad.AnimationStartTime = now;
			}
			if (_operationalRoofLighting != null)
			{
				_operationalRoofLighting.AnimationStartTime = now;
			}
		}
	}

	/// <summary>
	/// Returns the current animation speed factor.
	/// </summary>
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
