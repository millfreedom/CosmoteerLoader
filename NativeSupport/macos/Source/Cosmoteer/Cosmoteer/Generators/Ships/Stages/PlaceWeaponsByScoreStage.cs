using System.Linq;
using Cosmoteer.Ships;
using Cosmoteer.Ships.Parts;
using Halfling.Developer.Editing;
using Halfling.Geometry;
using Halfling.PortableHashing;
using Halfling.Random;
using Halfling.Serialization;
using Halfling.Serialization.Generic;

namespace Cosmoteer.Generators.Ships.Stages;

/// <summary>
/// A stage that places multiple types of weapons, making sure that they
/// their line of sight isn't blocked by other parts of the ship.
/// </summary>
internal class PlaceWeaponsByScoreStage : PlacePartsByScoreStage
{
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
	/// Creates a new PlaceWeaponsByScoreStage.
	/// </summary>
	public PlaceWeaponsByScoreStage()
	{
	}

	/// <summary>
	/// Reads a new PlaceWeaponsByScoreStage from the specified GenericSerialReader.
	/// </summary>
	[GenericConstructor]
	protected PlaceWeaponsByScoreStage(GenericSerialReader reader)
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
		return WeaponComparison;
	}

	/// <summary>
	/// Compares two possible weapon locations.
	/// </summary>
	protected static int WeaponComparison(Ship ship, IntRect aLoc, int aRot, bool aFlipX, IntRect bLoc, int bRot, bool bFlipX)
	{
		if (aRot != bRot || aFlipX != bFlipX)
		{
			return 0;
		}
		return aRot switch
		{
			0 => bLoc.Top.CompareTo(aLoc.Top), 
			1 => aLoc.Right.CompareTo(bLoc.Right), 
			2 => aLoc.Bottom.CompareTo(bLoc.Bottom), 
			3 => bLoc.Left.CompareTo(aLoc.Left), 
			_ => 0, 
		};
	}

	/// <summary>
	/// Returns whether the specified location is valid for a new part to be added.
	/// </summary>
	protected override bool IsNewPartLocationValid(Ship ship, PartRules part, IntVector2 loc, int rot, bool flipX)
	{
		if (!base.IsNewPartLocationValid(ship, part, loc, rot, flipX))
		{
			return false;
		}
		IntRect shipBounds = ship.Parts.BoundingRect.Value;
		IntRect partRect = part.GetRect(loc, rot);
		IntRect rectToCheck;
		switch (rot)
		{
		case 0:
			rectToCheck = IntRect.FromEdges(partRect.Left, shipBounds.Top, partRect.Right, partRect.Top);
			break;
		case 1:
			rectToCheck = IntRect.FromEdges(partRect.Right, partRect.Top, shipBounds.Right, partRect.Bottom);
			break;
		case 2:
			rectToCheck = IntRect.FromEdges(partRect.Left, partRect.Bottom, partRect.Right, shipBounds.Bottom);
			break;
		case 3:
			rectToCheck = IntRect.FromEdges(shipBounds.Left, partRect.Top, partRect.Left, partRect.Bottom);
			break;
		default:
			return false;
		}
		return !rectToCheck.Any((IntVector2 cell) => ship.Parts.HasPartAt(cell));
	}
}
