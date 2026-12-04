using System.Collections.Generic;
using Cosmoteer.Data;
using Halfling.PortableHashing;
using Halfling.Serialization;

namespace Cosmoteer.Ships.Parts.Logic;

/// <summary>
/// The base rules for <see cref="T:Cosmoteer.Ships.Parts.Logic.BaseTileScoreValue" /> components.
/// <i>(<inheritdoc cref="T:Cosmoteer.Ships.Parts.Logic.BaseTileScoreValue" />)</i>
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[ReflectivePortableHashing(Explicit = true)]
internal abstract class BaseTileScoreValueRules : OperationalPartComponentRules
{
	[Serialize(Optional = true)]
	[PortableHash]
	public PartRectType PartRectType;

	[Serialize(Optional = true)]
	[PortableHash]
	public Dictionary<ID<PartRules>, float>? PartIDTileScores;

	[Serialize(Optional = true)]
	[PortableHash]
	public Dictionary<ID<PartCategory>, float>? PartCategoryTileScores;

	[Serialize(Optional = true)]
	[PortableHash]
	public float EmptyTileScore;

	public abstract override PartComponent CreateComponent();

	public float GetScore(CommonBasePart? part)
	{
		return GetScore((PartInfo?)part);
	}

	public float GetScore(PartInfo? part)
	{
		if (!part.HasValue)
		{
			return EmptyTileScore;
		}
		if (PartIDTileScores != null && PartIDTileScores.TryGetValue(part.Value.Rules.ID, out var score))
		{
			return score;
		}
		if (PartCategoryTileScores == null)
		{
			return 0f;
		}
		foreach (var (category, value) in PartCategoryTileScores)
		{
			if (part.Value.Rules.TypeCategories.Contains(category))
			{
				return value;
			}
		}
		return 0f;
	}
}
