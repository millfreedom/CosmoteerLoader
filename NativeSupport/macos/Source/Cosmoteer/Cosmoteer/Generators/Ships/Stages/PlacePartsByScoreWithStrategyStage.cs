using Cosmoteer.Ships;
using Halfling.Developer.Editing;
using Halfling.PortableHashing;
using Halfling.Random;
using Halfling.Serialization;
using Halfling.Serialization.Generic;

namespace Cosmoteer.Generators.Ships.Stages;

/// <summary>
/// A stage that places multiple types of parts, each with a defined score, up to a maximum score.
/// Optimizes the parts' locations according to a specified strategy.
/// </summary>
internal class PlacePartsByScoreWithStrategyStage : PlacePartsByScoreStage
{
	/// <summary>
	/// The strategy to use when picking an optimal location for the part.
	/// </summary>
	[Serialize(Optional = true)]
	[PortableHash]
	[Editable]
	public PartPlacementStrategy PlacementStrategy;

	/// <summary>
	/// Whether to pick a desired rotation based on weight.
	/// </summary>
	[Serialize(Optional = true)]
	[PortableHash]
	[Editable]
	public bool UseWeightedRotationFlips;

	/// <summary>
	/// The weights by which to pick the desired rotation/flip, if UseWeightedRotationFlips is true.
	/// </summary>
	[Serialize(Optional = true)]
	[PortableHash]
	[Editable]
	public RotationFlipWeightValues RotationFlipWeights = new RotationFlipWeightValues();

	/// <summary>
	/// Creates a new PlacePartsByScoreWithStrategyStage.
	/// </summary>
	public PlacePartsByScoreWithStrategyStage()
	{
	}

	/// <summary>
	/// Reads a new PlacePartsByScoreWithStrategyStage from the specified GenericSerialReader.
	/// </summary>
	[GenericConstructor]
	protected PlacePartsByScoreWithStrategyStage(GenericSerialReader reader)
		: base(reader)
	{
	}

	/// <summary>
	/// Returns the allowed rotations for the added parts in preference order, or null if any rotation is allowed with no preference.
	/// The default if not overridden is to allow any rotation.
	/// </summary>
	protected override (int Rot, bool FlipX)[]? GetAllowedRotationFlipsInPreferenceOrder(Ship ship, Rand rand)
	{
		if (!UseWeightedRotationFlips)
		{
			return null;
		}
		return RotationFlipWeights.PickRotationFlipSequence(rand);
	}

	/// <summary>
	/// Returns a function that compares two possible part locations.
	/// The default if not overridden is to have no preference between locations.
	/// </summary>
	protected override LocationComparison GetLocationComparison(Ship ship, Rand rand)
	{
		return BasePlacePartsStage.GetComparisonForStrategy(PlacementStrategy);
	}
}
