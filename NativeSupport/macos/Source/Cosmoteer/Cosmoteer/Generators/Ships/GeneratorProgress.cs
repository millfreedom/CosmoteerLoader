using System;
using System.Collections.Generic;
using System.Linq;
using Cosmoteer.Modes;
using Cosmoteer.Ships;
using Cosmoteer.Ships.Blueprints;
using Cosmoteer.Ships.Doors;
using Cosmoteer.Ships.Parts;
using Halfling.Random;

namespace Cosmoteer.Generators.Ships;

/// <summary>
/// Generates a ship either instantly or over time given a ShipGenerator.
/// </summary>
internal class GeneratorProgress
{
	/// <summary>
	/// Executes commands on behalf of a GeneratorProgress object.
	/// </summary>
	private class CommandExecutor : GeneratorCommand.ICommandExecutor
	{
		private readonly Ship _ship;

		private readonly bool _builtByPlayer;

		/// <summary>
		/// Creates a new CommandExecutor.
		/// </summary>
		public CommandExecutor(Ship ship, bool builtByPlayer)
		{
			_ship = ship;
			_builtByPlayer = builtByPlayer;
		}

		/// <summary>
		/// Executes an AddPart command.
		/// </summary>
		public void ExecuteCommand(GeneratorCommand.AddPart cmd)
		{
			PartRules pr = _ship.Rules.PartsByID[cmd.Part];
			if (cmd.NoError && !cmd.ReplaceExisting && !cmd.AutoDoors)
			{
				_ship.BlueprintParts.CreateBlueprintPart(pr, cmd.Location, cmd.Rotation, cmd.FlipX);
				return;
			}
			using ShipUpdateInfo sui = ShipUpdateInfo.Alloc(_ship);
			if (sui.TryAddBlueprintPart(pr, cmd.Location, cmd.Rotation, cmd.FlipX, mirrorPhysical: false, cmd.ReplaceExisting, cmd.AutoDoors, hireCrew: false, out var _, cmd.NoError))
			{
				sui.Apply(ConstructionMode.InstantFree, destroyBlocking: false, _builtByPlayer);
			}
		}

		/// <summary>
		/// Executes a RemovePart command.
		/// </summary>
		public void ExecuteCommand(GeneratorCommand.RemovePart cmd)
		{
			BlueprintPart part = _ship.BlueprintParts[cmd.PartLoc];
			_ship.BlueprintParts.RemoveBlueprintPart(part, removeDoors: true);
		}

		/// <summary>
		/// Executes an AddDoor command.
		/// </summary>
		public void ExecuteCommand(GeneratorCommand.AddDoor cmd)
		{
			DoorRules dr = _ship.Rules.DoorsByID[cmd.Door];
			_ship.BlueprintDoors.CreateBlueprintDoor(dr, cmd.DoorLoc);
		}

		/// <summary>
		/// Executes a RemoveDoor command.
		/// </summary>
		public void ExecuteCommand(GeneratorCommand.RemoveDoor cmd)
		{
			BlueprintDoor door = _ship.BlueprintDoors[cmd.DoorLoc];
			_ship.BlueprintDoors.RemoveBlueprintDoor(door);
		}
	}

	private readonly IEnumerator<GeneratorCommand> _commands;

	private readonly CommandExecutor _executor;

	private readonly bool _createPhysical;

	private readonly bool _initToMax;

	private readonly bool _builtByPlayer;

	private bool _hasMoreCommands;

	/// <summary>
	/// Gets the Ship that is being generated.
	/// </summary>
	public Ship Ship { get; }

	/// <summary>
	/// Gets the number of steps performed so far.
	/// </summary>
	public int StepsPerformed { get; private set; }

	/// <summary>
	/// Gets whether ship generation has finished.
	/// </summary>
	public bool IsFinished => !_hasMoreCommands;

	/// <summary>
	/// Creates a new GeneratorProgress that generates a ship according to the specified ShipGenerator.
	/// </summary>
	public GeneratorProgress(ShipGenerator generator, Ship ship, Rand rand, bool createPhysical = true, bool initializeToMax = false, bool builtByPlayer = false)
	{
		if (generator == null)
		{
			throw new ArgumentNullException("generator");
		}
		if (ship == null)
		{
			throw new ArgumentNullException("ship");
		}
		if (rand == null)
		{
			throw new ArgumentNullException("rand");
		}
		if (ship.Parts.Count != 0 || ship.Doors.Count != 0)
		{
			throw new ArgumentException("Can only generate a ship from an empty Ship object.", "ship");
		}
		Ship = ship;
		_createPhysical = createPhysical;
		_initToMax = initializeToMax;
		_builtByPlayer = builtByPlayer;
		_commands = GetCommands(generator, ship, rand);
		_hasMoreCommands = _commands.MoveNext();
		_executor = new CommandExecutor(ship, builtByPlayer);
	}

	/// <summary>
	/// Generates the ship for the given number of steps.
	/// </summary>
	/// <returns>Whether there are any more steps to generate.</returns>
	public bool Generate(int steps)
	{
		for (int i = 0; i < steps; i++)
		{
			if (!_hasMoreCommands)
			{
				break;
			}
			if (_commands.Current == null)
			{
				throw new Exception("A null GeneratorCommand was returned.");
			}
			_commands.Current.Execute(_executor);
			StepsPerformed++;
			_hasMoreCommands = _commands.MoveNext();
		}
		if (_createPhysical)
		{
			Ship.MatchPhysicalToBlueprints(adjustCrew: true, _builtByPlayer);
			if (!_hasMoreCommands && _initToMax)
			{
				Ship.InitializeToMax();
			}
		}
		return _hasMoreCommands;
	}

	/// <summary>
	/// Generates a ship until generation has finished.
	/// </summary>
	public void GenerateToFinish()
	{
		Generate(int.MaxValue);
	}

	/// <summary>
	/// Returns a lazily-evaluated enumerator containing the sequence of generation commands to perform on the specified ship.
	/// </summary>
	private static IEnumerator<GeneratorCommand> GetCommands(ShipGenerator generator, Ship ship, Rand rand)
	{
		foreach (GeneratorStage stage in generator.Stages.Where((GeneratorStage s) => s.IsEnabled))
		{
			foreach (GeneratorCommand cmd in stage.Generate(ship, rand))
			{
				foreach (GeneratorCommand allCommand in cmd.GetAllCommands())
				{
					yield return allCommand;
				}
			}
		}
	}
}
