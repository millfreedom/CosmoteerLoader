using System.Collections.Generic;
using System.Linq;
using Cosmoteer.Data;
using Cosmoteer.Ships;
using Cosmoteer.Ships.Parts;
using Halfling.Developer.Editing;
using Halfling.PortableHashing;
using Halfling.Random;
using Halfling.Serialization;
using Halfling.Serialization.Generic;

namespace Cosmoteer.Generators.Ships.Stages;

/// <summary>
/// Generates a grid of random size and random number of rows and columns, all of a particular part.
/// </summary>
internal class GridStage : GeneratorStage
{
	/// <summary>
	/// The type of part to add.
	/// </summary>
	[Serialize(Optional = true)]
	[PortableHash]
	[Editable]
	public ID<PartRules> Part;

	/// <summary>
	/// The minimum number of columns to generate.
	/// </summary>
	[Serialize(Optional = true)]
	[PortableHash]
	[Editable]
	[Ranged(1.0, 10.0, HasSlider = true, SliderInterval = 1.0)]
	public int MinColumns = 1;

	/// <summary>
	/// The maximum number of columns to generate.
	/// </summary>
	[Serialize(Optional = true)]
	[PortableHash]
	[Editable]
	[Ranged(1.0, 10.0, HasSlider = true, SliderInterval = 1.0)]
	public int MaxColumns = 2;

	/// <summary>
	/// The minimum number of rows to generate.
	/// </summary>
	[Serialize(Optional = true)]
	[PortableHash]
	[Editable]
	[Ranged(1.0, 10.0, HasSlider = true, SliderInterval = 1.0)]
	public int MinRows = 1;

	/// <summary>
	///             The maximum number of rows to generate.
	/// </summary>
	[Serialize(Optional = true)]
	[PortableHash]
	[Editable]
	[Ranged(1.0, 10.0, HasSlider = true, SliderInterval = 1.0)]
	public int MaxRows = 4;

	/// <summary>
	/// The minimum width of each cell.
	/// </summary>
	[Serialize(Optional = true)]
	[PortableHash]
	[Editable]
	[Ranged(0.0, 10.0, HasSlider = true, SliderInterval = 1.0)]
	public int MinWidth = 2;

	/// <summary>
	/// The maximum width of each cell.
	/// </summary>
	[Serialize(Optional = true)]
	[PortableHash]
	[Editable]
	[Ranged(0.0, 10.0, HasSlider = true, SliderInterval = 1.0)]
	public int MaxWidth = 6;

	/// <summary>
	/// The minimum height of each cell.
	/// </summary>
	[Serialize(Optional = true)]
	[PortableHash]
	[Editable]
	[Ranged(0.0, 10.0, HasSlider = true, SliderInterval = 1.0)]
	public int MinHeight = 4;

	/// <summary>
	/// The maximum height of each cell.
	/// </summary>
	[Serialize(Optional = true)]
	[PortableHash]
	[Editable]
	[Ranged(0.0, 10.0, HasSlider = true, SliderInterval = 1.0)]
	public int MaxHeight = 8;

	/// <summary>
	/// Whether or not each cell is of the same size.
	/// </summary>
	[Serialize(Optional = true)]
	[PortableHash]
	[Editable]
	public bool UniformCellSize;

	/// <summary>
	/// Creates a new GridStage.
	/// </summary>
	public GridStage()
	{
		Part = Generator.ShipRules.Parts[0].ID;
	}

	/// <summary>
	/// Reads a new GridStage from the specified GenericSerialReader.
	/// </summary>
	[GenericConstructor]
	protected GridStage(GenericSerialReader reader)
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
		int numColumns = rand.SafeRange(MinColumns, MaxColumns);
		int numRows = rand.SafeRange(MinRows, MaxRows);
		List<int> columnWidths = new List<int>(numColumns);
		List<int> rowHeights = new List<int>(numRows);
		if (UniformCellSize)
		{
			int width = rand.SafeRange(MinWidth, MaxWidth);
			int height = rand.SafeRange(MinHeight, MaxHeight);
			for (int i = 0; i < numColumns; i++)
			{
				columnWidths.Add(width);
			}
			for (int j = 0; j < numRows; j++)
			{
				rowHeights.Add(height);
			}
		}
		else
		{
			for (int k = 0; k < numColumns; k++)
			{
				columnWidths.Add(rand.SafeRange(MinWidth, MaxWidth));
			}
			for (int l = 0; l < numRows; l++)
			{
				rowHeights.Add(rand.SafeRange(MinHeight, MaxHeight));
			}
		}
		int totalWidth = columnWidths.Sum() + columnWidths.Count + 1;
		int totalHeight = rowHeights.Sum() + rowHeights.Count + 1;
		int startX = -totalWidth / 2;
		int startY = -totalHeight / 2;
		int x = startX;
		foreach (int width2 in columnWidths)
		{
			int y = startY;
			foreach (int height2 in rowHeights)
			{
				yield return AddHollowRect(x, y, width2, height2, currentShip.Rules.PartsByID[Part], 0, flipX: false, noError: true).ToMultiple(executeAsOne: true);
				y += height2 + 1;
			}
			x += width2 + 1;
		}
	}
}
