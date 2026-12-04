using System;
using System.Runtime.CompilerServices;
using Cosmoteer.Ships.Parts.Construction;
using Cosmoteer.Ships.Rendering;
using Halfling;
using Halfling.Geometry;
using Halfling.Graphics;
using Halfling.Gui.Quick;

namespace Cosmoteer.Ships.Parts.Graphics;

/// <summary>
/// A part sub-component that renders a sprite that blends with the surrounding parts.
/// </summary>
internal class PartBlendSprite : OperationalChainablePartComponent, IGeometryRefreshable
{
	private ManagedShipQuad? _quad;

	private byte _sitCode;

	private IPartComponentColor? _getColorFrom;

	/// <summary>
	/// Gets the rules for this part blend sprite.
	/// </summary>
	public new PartBlendSpriteRules Rules
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return Unsafe.As<PartBlendSpriteRules>(base.Rules);
		}
	}

	/// <summary>
	/// Creates a new part blend sprite component.
	/// </summary>
	public PartBlendSprite(PartBlendSpriteRules rules)
		: base(rules)
	{
	}

	/// <summary>
	/// Will be called before the ship is rendered to refresh this object's render geometry.
	/// </summary>
	void IGeometryRefreshable.RefreshGeometry(Ship callingShip)
	{
		_sitCode = Rules.CalculateSitCode(Part, Rules.CellOffset);
		UpdateSprite();
	}

	/// <summary>
	/// Will be called to display any additional expanded debugging UI for this component in the part debugger.
	/// </summary>
	public override void DoExpandedDebugGui(QuickGui gui)
	{
		base.DoExpandedDebugGui(gui);
		gui.Label("<white>Situation Code:</white> " + Convert.ToString(_sitCode, 2).PadLeft(8, '0'));
	}

	/// <summary>
	/// Called when this component is added to a part.
	/// </summary>
	protected sealed override void OnAddedToPart3(Part part)
	{
		part.AdjacentPartAdded += OnAdjacentPartAddedOrRemoved;
		part.AdjacentPartRemoved += OnAdjacentPartAddedOrRemoved;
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
		part.AdjacentPartAdded -= OnAdjacentPartAddedOrRemoved;
		part.AdjacentPartRemoved -= OnAdjacentPartAddedOrRemoved;
		if (_getColorFrom != null)
		{
			_getColorFrom.ColorChanged -= OnColorChanged;
			_getColorFrom = null;
		}
	}

	/// <summary>
	/// Called when this component becomes operational.
	/// </summary>
	protected override void OnOperational()
	{
		if (Rules.UseConstructionProgressAsDamage)
		{
			PartConstructionTracker.GetConstructionTracker(Part).ColorChanged += OnConstructionColorChanged;
		}
		else
		{
			Part.HealthChanged += OnPartHealthChanged;
		}
		CreateQuad();
		Ship.Renderer.RegisterGeometryRefresh(this);
	}

	/// <summary>
	/// Called when this component becomes non-operational.
	/// </summary>
	protected override void OnNonOperational()
	{
		Ship.Renderer.UnregisterGeometryRefresh(this);
		ClearQuad();
		if (Rules.UseConstructionProgressAsDamage)
		{
			PartConstructionTracker.GetConstructionTracker(Part).ColorChanged -= OnConstructionColorChanged;
		}
		else
		{
			Part.HealthChanged -= OnPartHealthChanged;
		}
	}

	/// <summary>
	/// Called when this part's operational or structural health has been changed.
	/// </summary>
	private void OnPartHealthChanged(Part part, int oldHealth, int newHealth, int oldSalvageDamage, int newSalvageDamage)
	{
		UpdateSprite();
	}

	/// <summary>
	/// Called when this part's construction color has changed.
	/// </summary>
	private void OnConstructionColorChanged(object? sender, EventArgs e)
	{
		UpdateSprite();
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

	/// <summary>
	/// Called when the provided color has changed.
	/// </summary>
	private void OnColorChanged(object? sender, EventArgs e)
	{
		if (_quad != null)
		{
			_quad.Color = _getColorFrom?.Color ?? Color.White;
		}
	}

	/// <summary>
	/// Called when an adjacent part has been added or removed.
	/// </summary>
	private void OnAdjacentPartAddedOrRemoved(CommonBasePart adjPart)
	{
		if (IsOperational)
		{
			Ship.Renderer.RegisterGeometryRefresh(this);
		}
	}

	/// <summary>
	/// Creates the managed ship quad.
	/// </summary>
	private void CreateQuad()
	{
		_quad = new ManagedShipQuad(Ship.Renderer.GetLayerQuads(Rules.Layer), null, 0, flipU: false, ShipLocation, Vector2.Zero, (Direction)ShipAngle, Ship.WorldUniformScale, _getColorFrom?.Color ?? Color.White, Ship.Rules.RenderLayers[Rules.Layer].Inflate, 1f, Part.Sim?.Clock);
	}

	/// <summary>
	/// Clears and nulls the quad.
	/// </summary>
	private void ClearQuad()
	{
		if (_quad != null)
		{
			_quad.Sprite = null;
			_quad = null;
		}
	}

	/// <summary>
	/// Updates the sprite based on the current state of the part.
	/// </summary>
	private void UpdateSprite()
	{
		UnambiguousBlendSprite blendSprite = Rules.GetUnambiguousSprite(_sitCode);
		int spriteIndex = Mathx.Abs(GetShipCellHash(Part.Location) % (blendSprite.RandomDamageLevelSprites?.Length ?? 1));
		float damage = (Rules.UseConstructionProgressAsDamage ? PartConstructionTracker.GetConstructionTracker(Part).Color.R : Part.DamageFraction);
		_quad?.SetSprite(blendSprite.GetAtlasSpriteForDamage(spriteIndex, damage), Part.Sim?.Clock);
	}
}
