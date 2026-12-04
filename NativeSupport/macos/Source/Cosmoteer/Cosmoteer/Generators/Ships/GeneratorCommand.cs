using System;
using System.Collections.Generic;
using Cosmoteer.Data;
using Cosmoteer.Ships.Doors;
using Cosmoteer.Ships.Parts;
using Halfling.Geometry;

namespace Cosmoteer.Generators.Ships;

/// <summary>
/// The base class for a single command given by a generator stage to the ShipGenerator class.
/// </summary>
internal abstract class GeneratorCommand
{
	/// <summary>
	/// Contains multiple generator commands that are executed in sequence.
	/// </summary>
	public class Multiple : GeneratorCommand
	{
		private readonly IEnumerable<GeneratorCommand> _commands;

		private readonly bool _executeAsOne;

		public Multiple(IEnumerable<GeneratorCommand> commands, bool executeAsOne = false)
		{
			_commands = commands;
			_executeAsOne = executeAsOne;
		}

		/// <summary>
		/// Recursively returns all nested commands within this command.
		/// </summary>
		public override IEnumerable<GeneratorCommand> GetAllCommands()
		{
			if (_executeAsOne)
			{
				yield return this;
				yield break;
			}
			foreach (GeneratorCommand cmd in _commands)
			{
				foreach (GeneratorCommand allCommand in cmd.GetAllCommands())
				{
					yield return allCommand;
				}
			}
		}

		/// <summary>
		/// Uses the specified executor to execute this command.
		/// </summary>
		public override void Execute(ICommandExecutor executor)
		{
			foreach (GeneratorCommand cmd in _commands)
			{
				cmd.Execute(executor);
			}
		}
	}

	/// <summary>
	/// A generator command to add a part to the ship.
	/// </summary>
	public class AddPart : GeneratorCommand
	{
		public readonly ID<PartRules> Part;

		public readonly IntVector2 Location;

		public readonly int Rotation;

		public readonly bool FlipX;

		public readonly bool NoError;

		public readonly bool ReplaceExisting;

		public readonly bool AutoDoors;

		/// <summary>
		/// Creates a new AddPart command.
		/// </summary>
		/// <param name="noError">If true, no exception will be thrown if a part cannot be added.</param>
		/// <param name="replaceExisting">If true, any existing parts in the specified location will be replaced.</param>
		/// <param name="autoDoors">Whether a door should be added to the part if it supports one.</param>
		public AddPart(ID<PartRules> part, IntVector2 location, int rotation, bool flipX, bool noError, bool replaceExisting, bool autoDoors = true)
		{
			Part = part;
			Location = location;
			Rotation = rotation;
			FlipX = flipX;
			NoError = noError;
			ReplaceExisting = replaceExisting;
			AutoDoors = autoDoors;
		}

		/// <summary>
		/// Uses the specified executor to execute this command.
		/// </summary>
		public override void Execute(ICommandExecutor executor)
		{
			if (executor == null)
			{
				throw new ArgumentNullException("executor");
			}
			executor.ExecuteCommand(this);
		}
	}

	/// <summary>
	/// A generator command to remove a part from the ship.
	/// </summary>
	public class RemovePart : GeneratorCommand
	{
		public readonly IntVector2 PartLoc;

		public RemovePart(CommonBasePart part)
		{
			if (part == null)
			{
				throw new ArgumentNullException("part");
			}
			PartLoc = part.Location;
		}

		/// <summary>
		/// Uses the specified executor to execute this command.
		/// </summary>
		public override void Execute(ICommandExecutor executor)
		{
			if (executor == null)
			{
				throw new ArgumentNullException("executor");
			}
			executor.ExecuteCommand(this);
		}
	}

	/// <summary>
	/// A generator command to add a door to the ship.
	/// </summary>
	public class AddDoor : GeneratorCommand
	{
		public readonly ID<DoorRules> Door;

		public readonly DoorLocation DoorLoc;

		public AddDoor(ID<DoorRules> door, DoorLocation doorLoc)
		{
			Door = door;
			DoorLoc = doorLoc;
		}

		/// <summary>
		/// Uses the specified executor to execute this command.
		/// </summary>
		public override void Execute(ICommandExecutor executor)
		{
			if (executor == null)
			{
				throw new ArgumentNullException("executor");
			}
			executor.ExecuteCommand(this);
		}
	}

	/// <summary>
	/// A generator command to remove a door from the ship.
	/// </summary>
	public class RemoveDoor : GeneratorCommand
	{
		public readonly DoorLocation DoorLoc;

		public RemoveDoor(DoorLocation doorLoc)
		{
			DoorLoc = doorLoc;
		}

		/// <summary>
		/// Uses the specified executor to execute this command.
		/// </summary>
		public override void Execute(ICommandExecutor executor)
		{
			if (executor == null)
			{
				throw new ArgumentNullException("executor");
			}
			executor.ExecuteCommand(this);
		}
	}

	/// <summary>
	/// Implements the visitor pattern for commands. Contains one callback method
	/// to execute each type of command.
	/// </summary>
	public interface ICommandExecutor
	{
		void ExecuteCommand(AddPart cmd);

		void ExecuteCommand(RemovePart cmd);

		void ExecuteCommand(AddDoor cmd);

		void ExecuteCommand(RemoveDoor cmd);
	}

	/// <summary>
	/// Private constructor to enforce subclasses to be defined as inner classes.
	/// </summary>
	private GeneratorCommand()
	{
	}

	/// <summary>
	/// Uses the specified executor to execute this command.
	/// </summary>
	public abstract void Execute(ICommandExecutor executor);

	/// <summary>
	/// Recursively returns all nested commands within this command.
	/// </summary>
	public virtual IEnumerable<GeneratorCommand> GetAllCommands()
	{
		yield return this;
	}
}
