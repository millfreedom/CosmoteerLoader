using System.Collections.Generic;
using Cosmoteer.Ships;
using Halfling;
using Halfling.Developer.Editing;
using Halfling.Geometry;
using Halfling.PortableHashing;
using Halfling.Random;
using Halfling.Serialization;
using Halfling.Serialization.Generic;

namespace Cosmoteer.Generators.Ships.Stages.Structural;

/// <summary>
/// A structural module generator that creates a circle.
/// </summary>
internal class CircleModule : StructureModule
{
	/// <summary>
	/// The minimum radius of the circle.
	/// </summary>
	[Serialize(Optional = true)]
	[PortableHash]
	[Editable]
	[Ranged(1.0, 20.0, HasSlider = true, SliderInterval = 1.0)]
	public float MinRadius = 1f;

	/// <summary>
	/// The maximum radius of the circle.
	/// </summary>
	[Serialize(Optional = true)]
	[PortableHash]
	[Editable]
	[Ranged(1.0, 20.0, HasSlider = true, SliderInterval = 1.0)]
	public float MaxRadius = 1f;

	/// <summary>
	/// Creates a new CircleModule.
	/// </summary>
	public CircleModule()
	{
	}

	/// <summary>
	/// Reads a new CircleModule from the specified GenericSerialReader.
	/// </summary>
	[GenericConstructor]
	protected CircleModule(GenericSerialReader reader)
		: base(reader)
	{
	}

	/// <summary>
	/// Generates structure starting from the specified build point.
	/// </summary>
	/// <param name="outBuildPoints">The additional build points from which additional structural modules may be spawned.</param>
	public override IEnumerable<GeneratorCommand> GenerateStructure(Ship ship, BuildPoint buildPoint, List<BuildPoint> outBuildPoints, Rand rand)
	{
		float radius = rand.Single(MinRadius, MaxRadius);
		int radiusFloor = (int)Mathx.Floor(radius);
		IntVector2 center = GetModuleCenter(new IntVector2(radiusFloor * 2, radiusFloor * 2), buildPoint);
		IntRect squareArea = new IntRect
		{
			Left = (int)Mathx.Ceiling((float)center.X - radius),
			Right = (int)Mathx.Floor((float)center.X + radius),
			Top = (int)Mathx.Ceiling((float)center.Y - radius),
			Bottom = (int)Mathx.Floor((float)center.Y + radius)
		};
		for (int y = squareArea.Top; y <= squareArea.Bottom; y++)
		{
			for (int x = squareArea.Left; x <= squareArea.Right; x++)
			{
				if (new Vector2(x, y).DistanceSquaredTo((Vector2)center) <= radius * radius)
				{
					yield return AddPart(Part, new IntVector2(x, y), 0, flipX: false, noError: true);
				}
			}
		}
		if (buildPoint.Direction != BuildPointDirection.Right)
		{
			outBuildPoints.Add(new BuildPoint(squareArea.Left, center.Y, BuildPointDirection.Left));
		}
		if (buildPoint.Direction != BuildPointDirection.Left)
		{
			outBuildPoints.Add(new BuildPoint(squareArea.Right, center.Y, BuildPointDirection.Right));
		}
		if (buildPoint.Direction != BuildPointDirection.Down)
		{
			outBuildPoints.Add(new BuildPoint(center.X, squareArea.Top, BuildPointDirection.Up));
		}
		if (buildPoint.Direction != BuildPointDirection.Up)
		{
			outBuildPoints.Add(new BuildPoint(center.X, squareArea.Bottom, BuildPointDirection.Down));
		}
	}
}
