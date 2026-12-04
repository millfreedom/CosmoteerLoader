using System;
using System.Collections.Generic;
using System.Reflection;
using Cosmoteer.Data;
using Cosmoteer.Game;
using Cosmoteer.Generators.Simulation;
using Cosmoteer.Simulation.Cameras;
using Halfling.Geometry;
using Halfling.Scene2D;
using Halfling.Serialization;
using Halfling.Serialization.Generic;

namespace Cosmoteer.Simulation.Doodads;

/// <summary>
/// The base node class for game simulation doodads.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[SerialBaseType(Explicit = true)]
internal class Doodad : SimObject, IGenericSerializable, IFocusTarget
{
	/// <summary>
	/// Gets the rules for this doodad.
	/// </summary>
	public DoodadRules Rules { get; protected set; }

	/// <summary>
	/// Gets the world-relative location of this object.
	/// </summary>
	Vector2 IFocusTarget.WorldCenter => WorldLocation;

	/// <summary>
	/// Gets the world-relative velocity of this object.
	/// </summary>
	Vector2 IFocusTarget.WorldVelocity => Vector2.Zero;

	/// <summary>
	/// Gets whether this object is "significant".
	/// Objects that were significant and become insignificant will automatically lose focus.
	/// </summary>
	bool IFocusTarget.IsSignificant => true;

	/// <summary>
	/// Gets or sets the tags for other spawners to use.
	/// </summary>
	public HashSet<ID<SimObjectSpawner>>? Tags { get; set; }

	/// <summary>
	/// Creates a new Doodad.
	/// </summary>
	public Doodad(DoodadRules rules, ObjectID id = default(ObjectID), HashSet<ID<SimObjectSpawner>>? spawnTags = null)
		: base(id)
	{
		if (rules == null)
		{
			throw new ArgumentNullException("rules");
		}
		Tags = rules.MergeExtraSpawnTags(spawnTags);
		Rules = rules;
	}

	/// <summary>
	/// Reads a Doodad from the specified reader.
	/// </summary>
	[GenericConstructor]
	public Doodad(GenericSerialReader reader)
		: base(reader.ReadFromPath<ObjectID>("ID"))
	{
		if (reader == null)
		{
			throw new ArgumentNullException("reader");
		}
		ID<DoodadRules> rulesID = reader.ReadFromPath<ID<DoodadRules>>("RulesID");
		if (!GameApp.Rules.TryGetDoodadRules(rulesID, out DoodadRules rules))
		{
			throw new DeserializeAsNullException();
		}
		Rules = rules;
		if (reader.TryReadFromPath<HashSet<ID<SimObjectSpawner>>>("Tags", out var tags))
		{
			Tags = tags;
		}
		Tags = rules.MergeExtraSpawnTags(Tags);
		reader.ReflectiveRead(this);
	}

	/// <summary>
	/// Writes this object to the specified GenericSerialWriter.
	/// </summary>
	void IGenericSerializable.WriteTo(GenericSerialWriter writer, ProgressTracker? progressTracker, MemberInfo? member)
	{
		WriteTo(writer);
	}

	/// <summary>
	/// Writes this doodad to the specified writer.
	/// </summary>
	public virtual void WriteTo(GenericSerialWriter writer)
	{
		writer.WriteToPath("ID", UniqueID);
		writer.WriteToPath("RulesID", Rules.ID);
		if (Tags != null)
		{
			writer.WriteToPath("Tags", Tags);
		}
		writer.ReflectiveWrite(this);
	}

	/// <summary>
	/// Focuses the player's camera on this doodad.
	/// </summary>
	public async void FocusCamera(bool playSound = true)
	{
		GameRoot game = Game;
		if (game != null && game.ShowMap)
		{
			if (Game.IsDoingNodeJump)
			{
				return;
			}
			Game.JumpToNode(Game.CurrentMapNode, doFtlAnimation: false);
			while (Game.MapDisplayFactor > 0f)
			{
				await Game.UntilInput();
			}
		}
		Sim.Camera.ViewController.FocusOn(this, append: false, playSound, cancelOnArrival: false, setFrameOfReference: false, setFrameOfRotation: false, zeroFRRotation: false, clearFrameOfReference: true, clearFrameOfRotation: true);
	}

	/// <summary>
	/// Returns whether this object currently exists in the specified scene and should be followed.
	/// </summary>
	bool IFocusTarget.ExistsInScene(SceneRoot scene)
	{
		return Root == scene;
	}
}
