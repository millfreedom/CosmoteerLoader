using System;
using System.Collections.Generic;
using System.Linq;
using Cosmoteer.Generators.Ships.Stages.Structural;
using Cosmoteer.Ships;
using Halfling.Collections;
using Halfling.Developer.Editing;
using Halfling.Geometry;
using Halfling.PortableHashing;
using Halfling.Random;
using Halfling.Serialization;
using Halfling.Serialization.Generic;

namespace Cosmoteer.Generators.Ships.Stages;

/// <summary>
/// Generates the basic structure of a ship by randomly assembling various structural modules together.
/// </summary>
internal class ModularStructureStage : GeneratorStage
{
	/// <summary>
	/// The minimum number of modules with which the create the ship.
	/// </summary>
	[Serialize(Optional = true)]
	[PortableHash]
	[Editable]
	[Ranged(1.0, 20.0, HasSlider = true, SliderInterval = 1.0)]
	public int MinModules = 1;

	/// <summary>
	/// The maximum number of modules with which to create the ship.
	/// </summary>
	[Serialize(Optional = true)]
	[PortableHash]
	[Editable]
	[Ranged(1.0, 20.0, HasSlider = true, SliderInterval = 1.0)]
	public int MaxModules = 1;

	/// <summary>
	/// The modules from which the ship may be built.
	/// </summary>
	[Serialize(Optional = true)]
	[PortableHash]
	[Editable(ElementsPolymorphic = true)]
	public StructureModule[] Modules = Array.Empty<StructureModule>();

	/// <summary>
	/// Creates a new ModularStructureStage.
	/// </summary>
	public ModularStructureStage()
	{
	}

	/// <summary>
	/// Reads a new ModularStructureStage from the specified GenericSerialReader.
	/// </summary>
	[GenericConstructor]
	protected ModularStructureStage(GenericSerialReader reader)
		: base(reader)
	{
	}

	/// <summary>
	/// Given the specified current ship, returns a list of commands to execute on the ship.
	/// </summary>
	public override IEnumerable<GeneratorCommand> Generate(Ship currentShip, Rand rand)
	{
		int numModules = rand.SafeRange(MinModules, MaxModules);
		FloatRouletteWheel<StructureModule> modules = new FloatRouletteWheel<StructureModule>();
		foreach (StructureModule module in Modules.Where((StructureModule m) => m != null))
		{
			modules.Add(module, module.RandomWeight);
		}
		OrderedSet<BuildPoint> buildPoints = new OrderedSet<BuildPoint>
		{
			new BuildPoint(IntVector2.Zero, BuildPointDirection.Center)
		};
		for (int i = 0; i < numModules; i++)
		{
			if (buildPoints.Count <= 0)
			{
				break;
			}
			BuildPoint bp = buildPoints[rand.Int32(0, buildPoints.Count - 1)];
			buildPoints.Remove(bp);
			StructureModule module2 = GetRandomModule(modules, bp.Direction, rand);
			List<BuildPoint> newBuildPoints = new List<BuildPoint>();
			yield return module2.GenerateStructure(currentShip, bp, newBuildPoints, rand).ToMultiple(executeAsOne: true);
			buildPoints.AddMany(newBuildPoints);
		}
	}

	/// <summary>
	/// Returns a random StructureModule that is compatible with the specified direction.
	/// </summary>
	private static StructureModule GetRandomModule(FloatRouletteWheel<StructureModule> modules, BuildPointDirection fromDirection, Rand rand)
	{
		StructureModule ret;
		do
		{
			ret = modules.PickRandom(rand).Object;
		}
		while (!ret.AllowsFromDirection(fromDirection));
		return ret;
	}
}
