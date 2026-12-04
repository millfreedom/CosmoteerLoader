using System.Collections.Generic;
using Cosmoteer.Ships;
using Halfling.Developer.Editing;
using Halfling.Geometry;
using Halfling.PortableHashing;
using Halfling.Random;
using Halfling.Serialization;
using Halfling.Serialization.Generic;

namespace Cosmoteer.Generators.Ships.Stages.Structural;

/// <summary>
/// A structural module generator that creates a rectangle.
/// </summary>
internal class RectangleModule : StructureModule
{
	/// <summary>
	/// The minimum width of the rectangle.
	/// </summary>
	[Serialize(Optional = true)]
	[PortableHash]
	[Editable]
	[Ranged(1.0, 40.0, HasSlider = true, SliderInterval = 1.0)]
	public int MinWidth = 1;

	/// <summary>
	/// The maximum width of the rectangle.
	/// </summary>
	[Serialize(Optional = true)]
	[PortableHash]
	[Editable]
	[Ranged(1.0, 40.0, HasSlider = true, SliderInterval = 1.0)]
	public int MaxWidth = 1;

	/// <summary>
	/// The minimum height of the rectangle.
	/// </summary>
	[Serialize(Optional = true)]
	[PortableHash]
	[Editable]
	[Ranged(1.0, 40.0, HasSlider = true, SliderInterval = 1.0)]
	public int MinHeight = 1;

	/// <summary>
	/// The maximum height of the rectangle.
	/// </summary>
	[Serialize(Optional = true)]
	[PortableHash]
	[Editable]
	[Ranged(1.0, 40.0, HasSlider = true, SliderInterval = 1.0)]
	public int MaxHeight = 1;

	/// <summary>
	/// Creates a new RectangleModule.
	/// </summary>
	public RectangleModule()
	{
	}

	/// <summary>
	/// Reads a new RectangleModule from the specified GenericSerialReader.
	/// </summary>
	[GenericConstructor]
	protected RectangleModule(GenericSerialReader reader)
		: base(reader)
	{
	}

	/// <summary>
	/// Generates structure starting from the specified build point.
	/// </summary>
	/// <param name="outBuildPoints">The additional build points from which additional structural modules may be spawned.</param>
	public override IEnumerable<GeneratorCommand> GenerateStructure(Ship ship, BuildPoint buildPoint, List<BuildPoint> outBuildPoints, Rand rand)
	{
		int width = rand.SafeRange(MinWidth, MaxWidth);
		int height = rand.SafeRange(MinHeight, MaxHeight);
		IntRect squareArea = GetModuleRect(new IntVector2(width, height), buildPoint);
		for (int y = squareArea.Top; y < squareArea.Bottom; y++)
		{
			for (int x = squareArea.Left; x < squareArea.Right; x++)
			{
				yield return AddPart(Part, new IntVector2(x, y), 0, flipX: false, noError: true);
			}
		}
		if (buildPoint.Direction != BuildPointDirection.Right)
		{
			outBuildPoints.Add(new BuildPoint(squareArea.Left, squareArea.IntCenter.Y, BuildPointDirection.Left));
		}
		if (buildPoint.Direction != BuildPointDirection.Left)
		{
			outBuildPoints.Add(new BuildPoint(squareArea.Right - 1, squareArea.IntCenter.Y, BuildPointDirection.Right));
		}
		if (buildPoint.Direction != BuildPointDirection.Down)
		{
			outBuildPoints.Add(new BuildPoint(squareArea.IntCenter.X, squareArea.Top, BuildPointDirection.Up));
		}
		if (buildPoint.Direction != BuildPointDirection.Up)
		{
			outBuildPoints.Add(new BuildPoint(squareArea.IntCenter.X, squareArea.Bottom - 1, BuildPointDirection.Down));
		}
	}
}
