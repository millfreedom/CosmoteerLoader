using System;
using System.Runtime.CompilerServices;
using Cosmoteer.Ships.Parts.Construction;
using Cosmoteer.Ships.Parts.Logic;
using Cosmoteer.Ships.Rendering;
using Halfling;
using Halfling.Geometry;
using Halfling.Graphics;
using Halfling.Performance;

namespace Cosmoteer.Ships.Parts.Graphics;

/// <summary>
/// A part sub-component that renders a grid of sprites.
/// </summary>
internal class PartSpriteGrid : OperationalChainablePartComponent
{
	/// <summary>
	/// Stores the info for a single sprite in the grid.
	/// </summary>
	private struct SpriteInfo
	{
		public ManagedAtlasQuad? Quad;

		public float AnimStartTime;
	}

	private readonly Fast2DArray<SpriteInfo> _grid;

	private IComponentTriggerProvider? _resetAnimationTrigger;

	private IPartComponentColor? _getColorFrom;

	/// <summary>
	/// Gets the rules for this part sprite grid.
	/// </summary>
	public new PartSpriteGridRules Rules
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return Unsafe.As<PartSpriteGridRules>(base.Rules);
		}
	}

	/// <summary>
	/// Creates a new PartSpriteGrid component.
	/// </summary>
	public PartSpriteGrid(PartSpriteGridRules rules)
		: base(rules)
	{
		IntVector2 size = rules.GridSize;
		_grid = new Fast2DArray<SpriteInfo>(size.X, size.Y);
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
		Color color = _getColorFrom?.Color ?? Color.White;
		for (int y = 0; y < _grid.Height; y++)
		{
			for (int x = 0; x < _grid.Width; x++)
			{
				ref SpriteInfo info = ref _grid[x, y];
				int cellHash = GetRulesCellHash(x, y);
				int spriteIndex = Mathx.Abs(cellHash % Rules.RandomDamageLevelSprites.Length);
				float damage = (Rules.UseConstructionProgressAsDamage ? (1f - PartConstructionTracker.GetConstructionTracker(Part).Color.R) : Part.DamageFraction);
				AtlasSprite sprite = Rules.GetAtlasSpriteForDamage(spriteIndex, damage);
				info.AnimStartTime = sprite.GetAnimationStartTime(Part.Sim?.Clock);
				info.Quad = Ship.Renderer.GetLayerQuads(Rules.Layer).CreateQuad(MakeQuad(sprite, in info, x, y, cellHash, color), sprite.SubLayerIndex);
			}
		}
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
		for (int y = 0; y < _grid.Height; y++)
		{
			for (int x = 0; x < _grid.Width; x++)
			{
				ref SpriteInfo info = ref _grid[x, y];
				if (info.Quad != null)
				{
					info.Quad.Dispose();
					info.Quad = null;
				}
			}
		}
	}

	/// <summary>
	/// Called when this part component's location has changed.
	/// </summary>
	protected override void OnLocationChanged()
	{
		RefreshQuads();
	}

	/// <summary>
	/// Called when this part component's rotation has changed.
	/// </summary>
	protected override void OnRotationChanged()
	{
		RefreshQuads();
	}

	/// <summary>
	/// Called when the provided color has changed.
	/// </summary>
	private void OnColorChanged(object? sender, EventArgs e)
	{
		RefreshQuads();
	}

	/// <summary>
	/// Called when the animation start time should be reset to the current time.
	/// </summary>
	private void OnResetAnimation(object? sender, EventArgs e)
	{
		if (Part == null)
		{
			return;
		}
		for (int y = 0; y < _grid.Height; y++)
		{
			for (int x = 0; x < _grid.Width; x++)
			{
				_grid[x, y].AnimStartTime = Part.Sim.Clock.Time;
			}
		}
		RefreshQuads();
	}

	/// <summary>
	/// Called when the part's health has changed.
	/// </summary>
	private void OnHealthChanged(Part part, int oldHealth, int newHealth, int oldSalvageDamage, int newSalvageDamage)
	{
		RefreshQuads();
	}

	/// <summary>
	/// Called when this part's construction color has changed.
	/// </summary>
	private void OnConstructionColorChanged(object? sender, EventArgs e)
	{
		RefreshQuads();
	}

	/// <summary>
	/// Refreshes the rendered quads.
	/// </summary>
	private void RefreshQuads()
	{
		Color color = _getColorFrom?.Color ?? Color.White;
		for (int y = 0; y < _grid.Height; y++)
		{
			for (int x = 0; x < _grid.Width; x++)
			{
				ref SpriteInfo info = ref _grid[x, y];
				if (info.Quad != null)
				{
					int cellHash = GetRulesCellHash(x, y);
					int spriteIndex = Mathx.Abs(cellHash % Rules.RandomDamageLevelSprites.Length);
					float damage = (Rules.UseConstructionProgressAsDamage ? (1f - PartConstructionTracker.GetConstructionTracker(Part).Color.R) : Part.DamageFraction);
					AtlasSprite sprite = Rules.GetAtlasSpriteForDamage(spriteIndex, damage);
					info.Quad.Data = MakeQuad(sprite, in info, x, y, cellHash, color);
				}
			}
		}
	}

	/// <summary>
	/// Returns the current quad for the sprite at the specified grid coordinate.
	/// </summary>
	private AtlasQuad MakeQuad(AtlasSprite sprite, in SpriteInfo info, int x, int y, int cellHash, Color color)
	{
		Vector2 size = sprite.Size;
		Vector2 spacingOffset = Part.TransformOffsetFromRules(new Vector2((float)x * Rules.GridSpacing.X, (float)y * Rules.GridSpacing.Y));
		Rect rect = new Rect(ShipLocation + spacingOffset - size / 2f + sprite.Offset, in size);
		int uvRot = (Rules.RandomUVRotation ? Mathx.Abs(cellHash % 4) : 0);
		return new AtlasQuad(rect, color, ShipAngle, info.AnimStartTime, 1f, sprite, Ship.WorldUniformScale, uvRot, Part.FlipX);
	}
}
