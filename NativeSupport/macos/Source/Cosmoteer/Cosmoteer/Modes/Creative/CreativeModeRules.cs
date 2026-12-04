using Cosmoteer.Generators.Simulation;
using Halfling.Graphics;
using Halfling.PortableHashing;
using Halfling.Serialization;

namespace Cosmoteer.Modes.Creative;

/// <summary>
/// Stores rules for the creative mode.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[ReflectivePortableHashing(Explicit = true)]
internal class CreativeModeRules
{
	[Serialize]
	public ISprite Icon;

	[Serialize]
	public ISprite LargeIcon;

	[Serialize]
	public CreativeModeGuiRules Gui;

	[Serialize]
	[PortableHash]
	public int StartingMoney;

	[Serialize]
	[PortableHash]
	public MapSize[] MapSizes;

	[Serialize]
	[PortableHash]
	public SimulationGenerator PlanetsGenerator;

	[Serialize]
	[PortableHash]
	public SimulationGenerator NebulasGenerator;

	[Serialize]
	[PortableHash]
	public SimulationGenerator FtlGatesGenerator;
}
