using System.Collections.Generic;
using System.Linq;
using Cosmoteer.Data;
using Cosmoteer.Ships;
using Cosmoteer.Ships.Blueprints;
using Cosmoteer.Ships.Parts;
using Halfling;
using Halfling.Developer.Editing;
using Halfling.Geometry;
using Halfling.PortableHashing;
using Halfling.Random;
using Halfling.Serialization;
using Halfling.Serialization.Generic;

namespace Cosmoteer.Generators.Ships.Stages;

/// <summary>
/// Surrounds all occurrences of a particular type of part with another type of part.
/// </summary>
internal class SurroundWithPartsStage : BasePlacePartsStage
{
	/// <summary>
	/// The type of part to place.
	/// </summary>
	[Serialize(Optional = true)]
	[PortableHash]
	[Editable]
	public ID<PartRules> PartToAdd;

	/// <summary>
	/// The type of part to surround.
	/// </summary>
	[Serialize(Optional = true)]
	[PortableHash]
	[Editable]
	public ID<PartRules> PartToSurround;

	/// <summary>
	/// The number of layers to surround the parts with.
	/// </summary>
	[Serialize(Optional = true)]
	[PortableHash]
	[Editable]
	[Ranged(1.0, 10.0)]
	public int Layers = 1;

	/// <summary>
	/// Creates a new SurroundWithPartsStage.
	/// </summary>
	public SurroundWithPartsStage()
	{
		PartToAdd = Generator.ShipRules.Parts[0].ID;
		PartToSurround = Generator.ShipRules.Parts[0].ID;
	}

	/// <summary>
	/// Reads a new SurroundWithPartsStage from the specified GenericSerialReader.
	/// </summary>
	[GenericConstructor]
	protected SurroundWithPartsStage(GenericSerialReader reader)
		: base(reader)
	{
		if (PartToAdd == default(ID<PartRules>))
		{
			PartToAdd = Generator.ShipRules.Parts[0].ID;
		}
		if (PartToSurround == default(ID<PartRules>))
		{
			PartToSurround = Generator.ShipRules.Parts[0].ID;
		}
	}

	/// <summary>
	/// Given the specified current ship, returns a list of commands to execute on the ship.
	/// </summary>
	public override IEnumerable<GeneratorCommand> Generate(Ship currentShip, Rand rand)
	{
		List<BlueprintPart> allParts = new List<BlueprintPart>(currentShip.BlueprintParts.Where((BlueprintPart p) => p.Rules.MatchesID(PartToSurround)));
		foreach (BlueprintPart partToSurround in allParts)
		{
			foreach (GeneratorCommand item in SurroundPart(partToSurround))
			{
				yield return item;
			}
		}
	}

	/// <summary>
	/// Surrounds the specified part with the desired type of part.
	/// </summary>
	private IEnumerable<GeneratorCommand> SurroundPart(BlueprintPart partToSurround)
	{
		IntRect rect = partToSurround.Rect;
		HashSet<IntVector2> processedCells = new HashSet<IntVector2>(rect.Union(rect.GetAdjacentCells(includeCorners: true)));
		Queue<IntVector2> cellsToAdd = new Queue<IntVector2>(rect.GetAdjacentCells(includeCorners: true));
		Queue<IntVector2> nextCellsToAdd = new Queue<IntVector2>();
		for (int i = 0; i < Layers; i++)
		{
			while (cellsToAdd.Count > 0)
			{
				IntVector2 cell = cellsToAdd.Dequeue();
				if (IsNewPartLocationValid(partToSurround.Ship, PartToAdd, cell, 0, flipX: false))
				{
					yield return AddPart(PartToAdd, cell, 0, flipX: false, noError: true, replaceExisting: true);
				}
				foreach (IntVector2 adjCell in new IntRect(in cell, in IntVector2.One).GetAdjacentCells(includeCorners: true))
				{
					if (!processedCells.Contains(adjCell))
					{
						processedCells.Add(adjCell);
						nextCellsToAdd.Enqueue(adjCell);
					}
				}
			}
			Util.Swap(ref cellsToAdd, ref nextCellsToAdd);
		}
	}
}
