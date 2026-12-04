using System;
using System.Runtime.CompilerServices;
using Cosmoteer.Ships.Parts.Construction;
using Cosmoteer.Ships.Rendering;
using Halfling;
using Halfling.Geometry;
using Halfling.Graphics;
using Halfling.Performance;

namespace Cosmoteer.Ships.Parts.Graphics;

/// <summary>
/// A part sub-component that renders a grid of blendable sprites.
/// </summary>
internal class PartBlendSpriteGrid : OperationalChainablePartComponent, IGeometryRefreshable
{
	/// <summary>
	/// Stores info for a single sprite in the grid.
	/// </summary>
	private struct SpriteInfo
	{
		public ManagedShipQuad? Quad;

		public byte SitCode;
	}

	private readonly Fast2DArray<SpriteInfo> _grid;

	private IPartComponentColor? _getColorFrom;

	/// <summary>
	/// Gets the rules for this PartBlendSpriteGrid.
	/// </summary>
	public new PartBlendSpriteGridRules Rules
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return Unsafe.As<PartBlendSpriteGridRules>(base.Rules);
		}
	}

	/// <summary>
	/// Creates a new PartBlendSpriteGrid component.
	/// </summary>
	public PartBlendSpriteGrid(PartBlendSpriteGridRules rules)
		: base(rules)
	{
		IntVector2 size = rules.GridSize;
		_grid = new Fast2DArray<SpriteInfo>(size.X, size.Y);
	}

	/// <summary>
	/// Will be called before the ship is rendered to refresh this object's render geometry.
	/// </summary>
	void IGeometryRefreshable.RefreshGeometry(Ship callingShip)
	{
		for (int y = 0; y < _grid.Height; y++)
		{
			for (int x = 0; x < _grid.Width; x++)
			{
				_grid[x, y].SitCode = Rules.CalculateSitCode(Part, new IntVector2(x, y) + Rules.CellOffset);
			}
		}
		UpdateSprites();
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
		CreateQuads();
		Ship.Renderer.RegisterGeometryRefresh(this);
	}

	/// <summary>
	/// Called when this component becomes non-operational.
	/// </summary>
	protected override void OnNonOperational()
	{
		Ship.Renderer.UnregisterGeometryRefresh(this);
		ClearQuads();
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
		UpdateSprites();
	}

	/// <summary>
	/// Called when this part's construction color has changed.
	/// </summary>
	private void OnConstructionColorChanged(object? sender, EventArgs e)
	{
		UpdateSprites();
	}

	/// <summary>
	/// Called when this part component's location has changed.
	/// </summary>
	protected override void OnLocationChanged()
	{
		for (int y = 0; y < _grid.Height; y++)
		{
			for (int x = 0; x < _grid.Width; x++)
			{
				ref SpriteInfo info = ref _grid[x, y];
				if (info.Quad != null)
				{
					info.Quad.Location = GetSpriteLocation(x, y);
				}
			}
		}
	}

	/// <summary>
	/// Called when this part component's rotation has changed.
	/// </summary>
	protected override void OnRotationChanged()
	{
		Direction rot = (Direction)ShipAngle;
		for (int y = 0; y < _grid.Height; y++)
		{
			for (int x = 0; x < _grid.Width; x++)
			{
				ref SpriteInfo info = ref _grid[x, y];
				if (info.Quad != null)
				{
					info.Quad.Rotation = rot;
				}
			}
		}
	}

	/// <summary>
	/// Called when the provided color has changed.
	/// </summary>
	private void OnColorChanged(object? sender, EventArgs e)
	{
		Color color = _getColorFrom?.Color ?? Color.White;
		for (int y = 0; y < _grid.Height; y++)
		{
			for (int x = 0; x < _grid.Width; x++)
			{
				ref SpriteInfo info = ref _grid[x, y];
				if (info.Quad != null)
				{
					info.Quad.Color = color;
				}
			}
		}
	}

	/// <summary>
	/// Called when an adjacent part has been added or removed.
	/// </summary>
	private void OnAdjacentPartAddedOrRemoved(CommonBasePart adjPart)
	{
		Ship.Renderer.RegisterGeometryRefresh(this);
	}

	/// <summary>
	/// Creates the managed ship quads.
	/// </summary>
	private void CreateQuads()
	{
		Color color = _getColorFrom?.Color ?? Color.White;
		for (int y = 0; y < _grid.Height; y++)
		{
			for (int x = 0; x < _grid.Width; x++)
			{
				_grid[x, y].Quad = new ManagedShipQuad(Ship.Renderer.GetLayerQuads(Rules.Layer), null, 0, flipU: false, GetSpriteLocation(x, y), Vector2.Zero, (Direction)ShipAngle, Ship.WorldUniformScale, color, Ship.Rules.RenderLayers[Rules.Layer].Inflate, 1f, Part.Sim?.Clock);
			}
		}
	}

	/// <summary>
	/// Clears and nulls the quads.
	/// </summary>
	private void ClearQuads()
	{
		for (int y = 0; y < _grid.Height; y++)
		{
			for (int x = 0; x < _grid.Width; x++)
			{
				ref SpriteInfo info = ref _grid[x, y];
				if (info.Quad != null)
				{
					info.Quad.Sprite = null;
					info.Quad = null;
				}
			}
		}
	}

	/// <summary>
	/// Updates the sprites based on the current state of the part.
	/// </summary>
	private void UpdateSprites()
	{
		Color color = _getColorFrom?.Color ?? Color.White;
		for (int y = 0; y < _grid.Height; y++)
		{
			for (int x = 0; x < _grid.Width; x++)
			{
				ref SpriteInfo info = ref _grid[x, y];
				if (info.Quad != null)
				{
					UnambiguousBlendSprite blendSprite = Rules.GetUnambiguousSprite(info.SitCode);
					int spriteIndex = Mathx.Abs(GetRulesCellHash(x, y) % (blendSprite.RandomDamageLevelSprites?.Length ?? 1));
					float damage = (Rules.UseConstructionProgressAsDamage ? PartConstructionTracker.GetConstructionTracker(Part).Color.R : Part.DamageFraction);
					info.Quad.SetSprite(blendSprite.GetAtlasSpriteForDamage(spriteIndex, damage), Part.Sim?.Clock);
					info.Quad.Color = color;
				}
			}
		}
	}

	/// <summary>
	/// Gets the ship-relative location of the sprite at the specified grid coordinates.
	/// </summary>
	private Vector2 GetSpriteLocation(int x, int y)
	{
		Vector2 spacingOffset = Part.TransformOffsetFromRules(new Vector2((float)x * Rules.GridSpacing.X, (float)y * Rules.GridSpacing.Y));
		return ShipLocation + spacingOffset;
	}
}
