using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using Halfling.Geometry;

namespace Cosmoteer.Ships.Parts.Logic;

internal abstract class BaseTileScoreValue : OperationalPartComponent, IPartComponentValue, IComponentValueProvider
{
	public new BaseTileScoreValueRules Rules
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return Unsafe.As<BaseTileScoreValueRules>(base.Rules);
		}
	}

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

	public event EventHandler<EventArgs>? ValueChanged;

	protected BaseTileScoreValue(BaseTileScoreValueRules rules)
		: base(rules)
	{
	}

	protected override void OnPartAttached()
	{
		Ship.Parts.PartAdded += OnPartAddedOrRemoved;
		Ship.Parts.PartRemoved += OnPartAddedOrRemoved;
		RecalculateScore();
	}

	protected override void OnPartDetaching()
	{
		Ship.Parts.PartAdded -= OnPartAddedOrRemoved;
		Ship.Parts.PartRemoved -= OnPartAddedOrRemoved;
	}

	protected abstract void OnPartAddedOrRemoved(Part part);

	protected abstract void RecalculateScore();

	protected float GetScore(IntVector2 cell)
	{
		return GetScore(Ship.Parts[cell, Rules.PartRectType]);
	}

	protected float GetScore(Part? part)
	{
		if (part == null)
		{
			return Rules.EmptyTileScore;
		}
		if (Rules.PartIDTileScores != null && Rules.PartIDTileScores.TryGetValue(part.Rules.ID, out var score))
		{
			return score;
		}
		if (Rules.PartCategoryTileScores == null)
		{
			return 0f;
		}
		foreach (var (category, value) in Rules.PartCategoryTileScores)
		{
			if (part.Rules.TypeCategories.Contains(category))
			{
				return value;
			}
		}
		return 0f;
	}
}
