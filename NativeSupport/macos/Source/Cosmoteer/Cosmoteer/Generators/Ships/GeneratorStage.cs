using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using Cosmoteer.Data;
using Cosmoteer.Ships;
using Cosmoteer.Ships.Blueprints;
using Cosmoteer.Ships.Doors;
using Cosmoteer.Ships.Parts;
using Halfling.Developer.Editing;
using Halfling.Geometry;
using Halfling.PortableHashing;
using Halfling.Random;
using Halfling.Serialization;
using Halfling.Serialization.Generic;

namespace Cosmoteer.Generators.Ships;

/// <summary>
/// The base class for a single stage of a ship generator.
/// Given an input ship, modifies it in preparation for the next stage.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[SerialBaseType(TypeFieldName = "Type", ValueFieldName = "")]
[ReflectivePortableHashing(Explicit = true)]
[ReflectiveEditing(Explicit = true)]
[EditorInstantiateSubclasses]
internal abstract class GeneratorStage
{
	private string p_name;

	/// <summary>
	/// Gets the ShipGenerator that contains this GeneratorStage.
	/// </summary>
	public ShipGenerator Generator { get; }

	/// <summary>
	/// Gets or sets the human-readable name of this GeneratorStage.
	/// </summary>
	[Serialize(Optional = true)]
	[Editable(MultiLine = false)]
	public string Name
	{
		get
		{
			return p_name;
		}
		[MemberNotNull("p_name")]
		set
		{
			if (value == null)
			{
				throw new ArgumentNullException("value");
			}
			if (p_name != value)
			{
				p_name = value;
				NameChanged?.Invoke(this, EventArgs.Empty);
			}
		}
	}

	/// <summary>
	/// Gets or sets whether this particular stage is enabled and will generate parts.
	/// </summary>
	[Serialize(Optional = true, DefaultValue = true)]
	[PortableHash]
	public bool IsEnabled { get; set; } = true;

	/// <summary>
	/// Invoked when this stage's Name property has been changed.
	/// </summary>
	public event EventHandler<EventArgs>? NameChanged;

	/// <summary>
	/// Creates a new GeneratorStage.
	/// </summary>
	protected GeneratorStage()
	{
		Name = GetType().Name;
		Generator = SerialState.CurrentOperation.GetCustomObject<ShipGenerator>();
	}

	/// <summary>
	/// Reads a new GeneratorStage from the specified GenericSerialReader.
	/// </summary>
	protected GeneratorStage(GenericSerialReader reader)
		: this()
	{
		reader.ReflectiveRead(this);
	}

	/// <summary>
	/// Given the specified current ship, returns a list of commands to execute on the ship.
	/// </summary>
	public abstract IEnumerable<GeneratorCommand> Generate(Ship currentShip, Rand rand);

	/// <summary>
	/// Returns a generator command to add a part to the ship.
	/// </summary>
	/// <param name="noError">If true, no exception will be thrown if a part cannot be added.</param>
	/// <param name="replaceExisting">If true, any existing parts in the specified location will be replaced.</param>
	/// <param name="autoDoors">Whether a door should be added to the part if it supports one.</param>
	protected GeneratorCommand.AddPart AddPart(PartRules part, IntVector2 loc, int rot, bool flipX, bool noError = false, bool replaceExisting = false, bool autoDoors = true)
	{
		return new GeneratorCommand.AddPart(part.ID, loc, rot, flipX, noError, replaceExisting, autoDoors);
	}

	/// <summary>
	/// Returns a generator command to add a part to the ship.
	/// </summary>
	/// <param name="noError">If true, no exception will be thrown if a part cannot be added.</param>
	/// <param name="replaceExisting">If true, any existing parts in the specified location will be replaced.</param>
	/// <param name="autoDoors">Whether a door should be added to the part if it supports one.</param>
	protected GeneratorCommand.AddPart AddPart(ID<PartRules> part, IntVector2 loc, int rot, bool flipX, bool noError = false, bool replaceExisting = false, bool autoDoors = true)
	{
		return new GeneratorCommand.AddPart(part, loc, rot, flipX, noError, replaceExisting, autoDoors);
	}

	/// <summary>
	/// Returns commands to add a hollow rectangle made out of parts to the ship.
	/// </summary>
	/// <param name="noError">If true, no exception will be thrown if a part cannot be added.</param>
	/// <param name="replaceExisting">If true, any existing parts in the specified location will be replaced.</param>
	/// <param name="addDoor">Whether a door should be added to the part if it supports one.</param>
	protected IEnumerable<GeneratorCommand.AddPart> AddHollowRect(int startX, int startY, int innerWidth, int innerHeight, PartRules part, int rot, bool flipX, bool noError = false, bool replaceExisting = false, bool addDoor = true)
	{
		IntVector2 partSize = part.GetSize(rot);
		for (int i = 0; i < innerWidth + 2; i++)
		{
			yield return AddPart(part, new IntVector2(startX + i * partSize.X, startY), rot, flipX, noError, replaceExisting, addDoor);
		}
		for (int i = 1; i < innerHeight + 2; i++)
		{
			yield return AddPart(part, new IntVector2(startX, startY + i * partSize.Y), rot, flipX, noError, replaceExisting, addDoor);
		}
		for (int i = 1; i < innerWidth + 2; i++)
		{
			yield return AddPart(part, new IntVector2(startX + i * partSize.X, startY + (innerHeight + 1) * partSize.Y), rot, flipX, noError, replaceExisting, addDoor);
		}
		for (int i = 1; i < innerHeight + 1; i++)
		{
			yield return AddPart(part, new IntVector2(startX + (innerWidth + 1) * partSize.X, startY + i * partSize.Y), rot, flipX, noError, replaceExisting, addDoor);
		}
	}

	/// <summary>
	/// Returns a generator command to remove a part from the ship.
	/// </summary>
	protected GeneratorCommand.RemovePart RemovePart(CommonBasePart part)
	{
		return new GeneratorCommand.RemovePart(part);
	}

	/// <summary>
	/// Returns a generator command to add a door to the ship.
	/// </summary>
	protected GeneratorCommand.AddDoor AddDoor(DoorRules door, DoorLocation doorLoc)
	{
		return new GeneratorCommand.AddDoor(door.ID, doorLoc);
	}

	/// <summary>
	/// Returns a generator command to add a door to the ship.
	/// </summary>
	protected GeneratorCommand.AddDoor AddDoor(ID<DoorRules> door, DoorLocation doorLoc)
	{
		return new GeneratorCommand.AddDoor(door, doorLoc);
	}

	/// <summary>
	/// Returns a generator command to remove a door from the ship.
	/// </summary>B
	protected GeneratorCommand.RemoveDoor RemoveDoor(DoorLocation doorLoc)
	{
		return new GeneratorCommand.RemoveDoor(doorLoc);
	}

	/// <summary>
	/// Returns whether the specified part matches any of the specified IDs.
	/// </summary>
	protected static bool MatchesAnyID(BlueprintPart part, ID<PartRules>[] ids)
	{
		foreach (ID<PartRules> id in ids)
		{
			if (part.Rules.MatchesID(id))
			{
				return true;
			}
		}
		return false;
	}
}
