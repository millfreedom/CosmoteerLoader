using System;
using System.Runtime.CompilerServices;
using Cosmoteer.Ships.Parts;
using Cosmoteer.Ships.Parts.Logic;
using Halfling.Geometry;

namespace Cosmoteer.Ships.Blueprints.Logic.Values;

internal class BlueprintPartTileLineScoreValue : BlueprintPartComponent, IPartComponentValue, IComponentValueProvider, ITileLineScorerOwner
{
	private class BlueprintTileLineScorer : TileLineScorer
	{
		private IntVector2? _blockingCell;

		public IntVector2? BlockingCell => _blockingCell;

		public BlueprintTileLineScorer(ITileLineScorerOwner owner)
			: base(owner)
		{
		}

		protected override LineData CalculateLineData(in PartTileLineScoreValueRules.TileLine lineRules)
		{
			(int, float) result = Rules.CalculateLineData(in lineRules, Owner.Part.Rules, Owner.Part.Location, Owner.Part.Rotation, Owner.Part.FlipX, Owner.GetPartAt, out _blockingCell);
			return new LineData(result.Item1, result.Item2);
		}
	}

	private readonly BlueprintTileLineScorer _scorer;

	public new PartTileLineScoreValueRules Rules
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return Unsafe.As<PartTileLineScoreValueRules>(base.Rules);
		}
	}

	public TileLineScorer.LineData LineData => _scorer.Line;

	public BlueprintPart? BlockingPart { get; private set; }

	public float Value
	{
		get;
		protected set
		{
			if (!value.Equals(field))
			{
				field = value;
				ValueChanged?.Invoke(this, EventArgs.Empty);
			}
		}
	}

	CommonBasePart? ITileLineScorerOwner.Part => Part;

	public event EventHandler<EventArgs>? ValueChanged;

	public BlueprintPartTileLineScoreValue(PartTileLineScoreValueRules rules)
		: base(rules)
	{
		_scorer = new BlueprintTileLineScorer(this);
	}

	void ITileLineScorerOwner.OnScoreUpdated(float newScore)
	{
		IntVector2? blockingCell = _scorer.BlockingCell;
		object blockingPart;
		if (blockingCell.HasValue)
		{
			IntVector2 cell = blockingCell.GetValueOrDefault();
			blockingPart = Ship.BlueprintParts[cell];
		}
		else
		{
			blockingPart = null;
		}
		BlockingPart = (BlueprintPart?)blockingPart;
		Value = newScore;
	}

	PartInfo? ITileLineScorerOwner.GetPartAt(IntVector2 cell, PartRectType rectType)
	{
		return Ship.BlueprintParts[cell, rectType];
	}

	protected override void OnPartAttached()
	{
		if (Ship.IsActive)
		{
			Initialize();
		}
		else
		{
			Ship.Activated += OnShipActivated;
		}
	}

	private void Initialize()
	{
		Ship.BlueprintParts.PartAdded += _scorer.OnPartAddedOrRemoved;
		Ship.BlueprintParts.PartRemoved += _scorer.OnPartAddedOrRemoved;
		_scorer.RecalculateScore();
	}

	private void OnShipActivated(object? _, EventArgs __)
	{
		Ship.Activated -= OnShipActivated;
		Initialize();
	}

	protected override void OnPartDetached(Ship ship)
	{
		ship.BlueprintParts.PartAdded -= _scorer.OnPartAddedOrRemoved;
		ship.BlueprintParts.PartRemoved -= _scorer.OnPartAddedOrRemoved;
	}
}
