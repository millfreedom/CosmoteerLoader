using System.Collections.Generic;
using Cosmoteer.Data;
using Cosmoteer.Ships;
using Cosmoteer.Ships.Blueprints;
using Cosmoteer.Ships.Parts;
using Halfling.Developer.Editing;
using Halfling.Geometry;
using Halfling.PortableHashing;
using Halfling.Random;
using Halfling.Serialization;
using Halfling.Serialization.Generic;

namespace Cosmoteer.Generators.Ships.Stages;

/// <summary>
/// A simple stage that places some number of a single type of part.
/// May be extended to optimize the parts' locations.
/// </summary>
internal class PlacePartStage : BasePlacePartsStage
{
	/// <summary>
	/// The type of part to place.
	/// </summary>
	[Serialize(Optional = true)]
	[PortableHash]
	[Editable]
	public ID<PartRules> Part;

	/// <summary>
	/// The minimum number of parts to place.
	/// </summary>
	[Serialize(Optional = true)]
	[PortableHash]
	[Editable]
	[Ranged(0.0, 100.0, HasSlider = true, SliderInterval = 1.0)]
	public int MinParts = 1;

	/// <summary>
	/// The maximum number of parts to place.
	/// </summary>
	[Serialize(Optional = true)]
	[PortableHash]
	[Editable]
	[Ranged(1.0, 100.0, HasSlider = true, SliderInterval = 1.0)]
	public int MaxParts = 1;

	/// <summary>
	/// Creates a new PlacePartStage.
	/// </summary>
	public PlacePartStage()
	{
		Part = Generator.ShipRules.Parts[0].ID;
	}

	/// <summary>
	/// Reads a new PlacePartStage from the specified GenericSerialReader.
	/// </summary>
	[GenericConstructor]
	protected PlacePartStage(GenericSerialReader reader)
		: base(reader)
	{
		if (Part == default(ID<PartRules>))
		{
			Part = Generator.ShipRules.Parts[0].ID;
		}
	}

	/// <summary>
	/// Given the specified current ship, returns a list of commands to execute on the ship.
	/// </summary>
	public override IEnumerable<GeneratorCommand> Generate(Ship currentShip, Rand rand)
	{
		int numParts = rand.SafeRange(MinParts, MaxParts);
		for (int i = 0; i < numParts; i++)
		{
			(int, bool)[] allowedRotFlips = GetAllowedRotationsFlipsInPreferenceOrder(currentShip, rand);
			LocationComparison comparison = GetLocationComparison(currentShip, rand);
			PartRules pr = currentShip.Rules.PartsByID[Part];
			if (TryFindBestPartLocation(currentShip, pr, allowedRotFlips, comparison, rand, out var loc, out var rot, out var flipX))
			{
				OnPlacingPart(currentShip, pr, loc, rot, flipX);
				yield return AddPart(Part, loc.Location, rot, flipX, noError: false, replaceExisting: true);
				OnPartPlaced(currentShip.BlueprintParts[loc.Location]);
				continue;
			}
			break;
		}
	}

	/// <summary>
	/// Called before a single part is placed.
	/// </summary>
	protected virtual void OnPlacingPart(Ship ship, PartRules part, IntRect loc, int rot, bool flipX)
	{
	}

	/// <summary>
	/// Called after a single part has been placed.
	/// </summary>
	protected virtual void OnPartPlaced(BlueprintPart part)
	{
	}

	/// <summary>
	/// Returns the allowed rotations for the added parts in preference order, or null if any rotation is allowed with no preference.
	/// The default if not overridden is to allow any rotation.
	/// </summary>
	protected virtual (int Rot, bool FlipX)[]? GetAllowedRotationsFlipsInPreferenceOrder(Ship ship, Rand rand)
	{
		return null;
	}

	/// <summary>
	/// Returns a function that compares two possible part locations.
	/// The default if not overridden is to have no preference between locations.
	/// </summary>
	protected virtual LocationComparison GetLocationComparison(Ship ship, Rand rand)
	{
		return BasePlacePartsStage.DefaultComparison;
	}
}
