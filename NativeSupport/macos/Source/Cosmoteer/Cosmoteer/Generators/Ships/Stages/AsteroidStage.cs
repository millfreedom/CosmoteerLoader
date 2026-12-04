using System;
using System.Collections.Generic;
using System.Linq;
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
/// Places random parts in the shape of an asteroid.
/// </summary>
internal class AsteroidStage : GeneratorStage
{
	/// <summary>
	/// The type of parts to place.
	/// </summary>
	[Serialize(Optional = true)]
	[PortableHash]
	[Editable]
	public ID<PartRules>[] Parts;

	/// <summary>
	/// The minimum number of parts to add.
	/// </summary>
	[Serialize(Optional = true)]
	[PortableHash]
	[Editable]
	public int MinParts = 10;

	/// <summary>
	/// The maximum number of parts to add.
	/// </summary>
	[Serialize(Optional = true)]
	[PortableHash]
	[Editable]
	public int MaxParts = 10;

	/// <summary>
	/// Creates a new AsteroidStage.
	/// </summary>
	public AsteroidStage()
	{
		Parts = new ID<PartRules>[1] { Generator.ShipRules.Parts[0].ID };
	}

	/// <summary>
	/// Reads a new AsteroidStage from the specified GenericSerialReader.
	/// </summary>
	[GenericConstructor]
	protected AsteroidStage(GenericSerialReader reader)
		: base(reader)
	{
		if (Parts == null)
		{
			Parts = new ID<PartRules>[1] { Generator.ShipRules.Parts[0].ID };
		}
	}

	/// <summary>
	/// Given the specified current ship, returns a list of commands to execute on the ship.
	/// </summary>
	public override IEnumerable<GeneratorCommand> Generate(Ship currentShip, Rand rand)
	{
		foreach (PartRules partRules in Parts.Select((ID<PartRules> id) => currentShip.Rules.PartsByID[id]))
		{
			if (partRules.Size != IntVector2.One)
			{
				throw new InvalidOperationException($"Asteroid part type '{partRules.ID}' must be size 1x1.");
			}
		}
		bool isFirst = currentShip.BlueprintParts.Count == 0;
		int numParts = rand.Int32(MinParts, MaxParts);
		List<IntVector2> availableCells = new List<IntVector2>();
		HashSet<IntVector2> addedCells = new HashSet<IntVector2>();
		availableCells.Add(IntVector2.Zero);
		for (int i = 0; i < numParts; i++)
		{
			int index = rand.Int32(0, availableCells.Count - 1);
			IntVector2 cell = availableCells[index];
			_RemoveCell(index);
			PartRules partRules2 = currentShip.Rules.PartsByID[rand.SelectElement(Parts)];
			int rot = (partRules2.IsRotateable ? rand.Int32(0, 3) : 0);
			bool flipX = partRules2.IsFlippable && rand.Boolean();
			yield return AddPart(partRules2, cell, rot, flipX, isFirst, replaceExisting: false, autoDoors: false);
			addedCells.Add(cell);
			_AddAdjacentCell(cell.X - 1, cell.Y);
			_AddAdjacentCell(cell.X + 1, cell.Y);
			_AddAdjacentCell(cell.X, cell.Y - 1);
			_AddAdjacentCell(cell.X, cell.Y + 1);
		}
		void _AddAdjacentCell(int x, int y)
		{
			IntVector2 adjCell = new IntVector2(x, y);
			if (!addedCells.Contains(adjCell))
			{
				int insertIndex = availableCells.BinarySearch(adjCell);
				if (insertIndex < 0)
				{
					insertIndex = ~insertIndex;
				}
				availableCells.Insert(insertIndex, adjCell);
			}
		}
		void _RemoveCell(int num)
		{
			IntVector2 cell2 = availableCells[num];
			int low = num;
			while (low > 0 && availableCells[low - 1] == cell2)
			{
				low--;
			}
			int high;
			for (high = num; high < availableCells.Count - 1 && availableCells[high + 1] == cell2; high++)
			{
			}
			availableCells.RemoveRange(low, high - low + 1);
		}
	}
}
