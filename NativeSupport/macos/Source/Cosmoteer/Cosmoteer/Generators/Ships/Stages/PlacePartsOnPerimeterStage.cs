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
/// Places a particular type of part to cover all perimeter cells.
/// </summary>
internal class PlacePartsOnPerimeterStage : BasePlacePartsStage
{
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
	/// Creates a new PlacePartsOnPerimeterStage.
	/// </summary>
	public PlacePartsOnPerimeterStage()
	{
		Part = Generator.ShipRules.Parts[0].ID;
	}

	/// <summary>
	/// Reads a new PlacePartsOnPerimeterStage from the specified GenericSerialReader.
	/// </summary>
	[GenericConstructor]
	protected PlacePartsOnPerimeterStage(GenericSerialReader reader)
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
			foreach (IntVector2 cell in currentShip.Parts.BoundingRect.Value.Where((IntVector2 c) => BasePlacePartsStage.IsCellAdjacentToExterior(currentShip, c, includeDiagonals: true)))
			{
				if (BasePlacePartsStage.IsCellAdjacentToExterior(currentShip, cell, includeDiagonals: true) && IsNewPartLocationValid(currentShip, Part, cell, 0, flipX: false))
				{
					yield return AddPart(Part, cell, 0, flipX: false, noError: true, replaceExisting: true);
				}
			}
		}
	}
}
