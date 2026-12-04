using System;
using System.Collections.Generic;
using Cosmoteer.Data;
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
/// Fills all available cells of the ship with a particular type of part.
/// </summary>
internal class FillWithPartsStage : BasePlacePartsStage
{
	/// <summary>
	/// Specifies the order in which cells are filled with the part.
	/// </summary>
	public enum FillOrderMode
	{
		LineScan,
		Random,
		SixBySix
	}

	/// <summary>
	/// The type of part to place.
	/// </summary>
	[Serialize(Optional = true)]
	[PortableHash]
	[Editable]
	public ID<PartRules> Part;

	/// <summary>
	/// The number of iterations of the algorithm to run.
	/// </summary>
	[Serialize(Optional = true)]
	[PortableHash]
	[Editable]
	[Ranged(1.0, 10.0)]
	public int Iterations = 2;

	/// <summary>
	/// The order in which the cells are filled.
	/// </summary>
	[Serialize(Optional = true)]
	[PortableHash]
	[Editable]
	public FillOrderMode FillOrder;

	/// <summary>
	/// Creates a new FillWithPartsStage.
	/// </summary>
	public FillWithPartsStage()
	{
		Part = Generator.ShipRules.Parts[0].ID;
	}

	/// <summary>
	/// Reads a new FillWithPartsStage from the specified GenericSerialReader.
	/// </summary>
	[GenericConstructor]
	protected FillWithPartsStage(GenericSerialReader reader)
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
		for (int i = 0; i < Iterations; i++)
		{
			foreach (IntVector2 cell in GetCellsInFillOrder(currentShip, rand))
			{
				if (IsNewPartLocationValid(currentShip, Part, cell, 0, flipX: false))
				{
					yield return AddPart(Part, cell, 0, flipX: false, noError: true, replaceExisting: true);
				}
			}
		}
	}

	/// <summary>
	/// Returns the ship's cells in the order according to the fill order.
	/// </summary>
	private IEnumerable<IntVector2> GetCellsInFillOrder(Ship ship, Rand rand)
	{
		return FillOrder switch
		{
			FillOrderMode.LineScan => GetCellsInLineScanOrder(ship), 
			FillOrderMode.Random => GetCellsInRandomOrder(ship, rand), 
			FillOrderMode.SixBySix => GetCellsInSixBySixOrder(ship), 
			_ => throw new NotSupportedException($"Unknown FillOrderMode '{FillOrder}'."), 
		};
	}

	/// <summary>
	/// Returns the ship's cells in line-scan order.
	/// </summary>
	private static IEnumerable<IntVector2> GetCellsInLineScanOrder(Ship ship)
	{
		return ship.Parts.BoundingRect.Value;
	}

	/// <summary>
	/// Returns the ship's cells in random order.
	/// </summary>
	private static IEnumerable<IntVector2> GetCellsInRandomOrder(Ship ship, Rand rand)
	{
		List<IntVector2> ret = new List<IntVector2>(ship.Parts.BoundingRect.Value);
		rand.RandomizeOrder(ret);
		return ret;
	}

	/// <summary>
	/// Returns the ship's cells in 6x6 order.
	/// </summary>
	private static IEnumerable<IntVector2> GetCellsInSixBySixOrder(Ship ship)
	{
		IntRect bounds = ship.Parts.BoundingRect.Value;
		for (int minorX = 5; minorX >= 0; minorX--)
		{
			for (int minorY = 5; minorY >= 0; minorY--)
			{
				for (int majorY = bounds.Top; majorY < bounds.Bottom; majorY += 6)
				{
					for (int majorX = bounds.Left; majorX < bounds.Right; majorX += 6)
					{
						yield return new IntVector2(majorX + minorX, majorY + minorY);
					}
				}
			}
		}
	}
}
