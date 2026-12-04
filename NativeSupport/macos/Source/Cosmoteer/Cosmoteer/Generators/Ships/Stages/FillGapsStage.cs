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
/// Fills in small gaps of the ship's structure.
/// </summary>
internal class FillGapsStage : GeneratorStage
{
	/// <summary>
	/// Specifies the logic used to determine which cells should be filled.
	/// </summary>
	public enum GapFillMode
	{
		TwoSides,
		ThreeSides
	}

	/// <summary>
	/// The type of part to fill the gaps with.
	/// </summary>
	[Serialize(Optional = true)]
	[PortableHash]
	[Editable]
	public ID<PartRules> Part;

	/// <summary>
	/// The logic used to determine which cells should be filled.
	/// </summary>
	[Serialize(Optional = true)]
	[PortableHash]
	[Editable]
	public GapFillMode FillMode;

	/// <summary>
	/// The distance in each direction to scan when determining whether an empty cell should be filled.
	/// </summary>
	[Serialize(Optional = true)]
	[PortableHash]
	[Editable]
	[Ranged(1.0, 10.0)]
	public int ScanRange = 1;

	/// <summary>
	/// The number of iterations of the algorithm to run.
	/// </summary>
	[Serialize(Optional = true)]
	[PortableHash]
	[Editable]
	[Ranged(1.0, 10.0)]
	public int Iterations = 1;

	/// <summary>
	/// Creates a new FillGapsStage.
	/// </summary>
	public FillGapsStage()
	{
		Part = Generator.ShipRules.Parts[0].ID;
	}

	/// <summary>
	/// Reads a new FillGapsStage from the specified GenericSerialReader.
	/// </summary>
	[GenericConstructor]
	protected FillGapsStage(GenericSerialReader reader)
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
			List<IntVector2> cellsToFill = new List<IntVector2>();
			foreach (IntVector2 cell in currentShip.Parts.BoundingRect.Value)
			{
				if (!currentShip.Parts.HasPartAt(cell) && ShouldFillCell(currentShip, cell))
				{
					cellsToFill.Add(cell);
				}
			}
			foreach (IntVector2 cell2 in cellsToFill)
			{
				yield return AddPart(Part, cell2, 0, flipX: false, noError: true);
			}
		}
	}

	/// <summary>
	/// Returns whether the specified cell should be filled in.
	/// </summary>
	private bool ShouldFillCell(Ship ship, IntVector2 cell)
	{
		switch (FillMode)
		{
		case GapFillMode.TwoSides:
			if (!ScanLeft(ship, cell) || !ScanRight(ship, cell))
			{
				if (ScanUp(ship, cell))
				{
					return ScanDown(ship, cell);
				}
				return false;
			}
			return true;
		case GapFillMode.ThreeSides:
		{
			int numSides = 0;
			if (ScanLeft(ship, cell))
			{
				numSides++;
			}
			if (ScanRight(ship, cell))
			{
				numSides++;
			}
			if (ScanUp(ship, cell))
			{
				numSides++;
			}
			if (ScanDown(ship, cell))
			{
				numSides++;
			}
			return numSides >= 3;
		}
		default:
			throw new NotSupportedException($"Unknown GapFillMode '{FillMode}'.");
		}
	}

	/// <summary>
	/// Returns whether there are any existing cells to the left of the specified cell within the specified range.
	/// </summary>
	private bool ScanLeft(Ship ship, IntVector2 cell)
	{
		for (int i = 1; i <= ScanRange; i++)
		{
			if (ship.Parts.HasPartAt(new IntVector2(cell.X - i, cell.Y)))
			{
				return true;
			}
		}
		return false;
	}

	/// <summary>
	/// Returns whether there are any existing cells to the right of the specified cell within the specified range.
	/// </summary>
	private bool ScanRight(Ship ship, IntVector2 cell)
	{
		for (int i = 1; i <= ScanRange; i++)
		{
			if (ship.Parts.HasPartAt(new IntVector2(cell.X + i, cell.Y)))
			{
				return true;
			}
		}
		return false;
	}

	/// <summary>
	/// Returns whether there are any existing cells to the top of the specified cell within the specified range.
	/// </summary>
	private bool ScanUp(Ship ship, IntVector2 cell)
	{
		for (int i = 1; i <= ScanRange; i++)
		{
			if (ship.Parts.HasPartAt(new IntVector2(cell.X, cell.Y - i)))
			{
				return true;
			}
		}
		return false;
	}

	/// <summary>
	/// Returns whether there are any existing cells to the bottom of the specified cell within the specified range.
	/// </summary>
	private bool ScanDown(Ship ship, IntVector2 cell)
	{
		for (int i = 1; i <= ScanRange; i++)
		{
			if (ship.Parts.HasPartAt(new IntVector2(cell.X, cell.Y + i)))
			{
				return true;
			}
		}
		return false;
	}
}
