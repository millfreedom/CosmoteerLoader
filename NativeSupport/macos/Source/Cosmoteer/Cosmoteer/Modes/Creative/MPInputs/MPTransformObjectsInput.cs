using System;
using System.Collections.Generic;
using Cosmoteer.Game;
using Cosmoteer.Game.Multiplayer;
using Cosmoteer.Ships;
using Cosmoteer.Simulation;
using Halfling.Geometry;
using Halfling.Network;
using Halfling.Physics2D.Dynamics;
using Halfling.Serialization;

namespace Cosmoteer.Modes.Creative.MPInputs;

/// <summary>
/// Instantly transforms a SimObject's location, rotation, and scale.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[SerialDerivedType(TypeName = "TransformObjects")]
internal class MPTransformObjectsInput : MPInput
{
	/// <summary>
	/// Gets a modifiable collection of objects and their intended destinations.
	/// </summary>
	[Serialize(ReadContentOnly = true)]
	public List<(SimObject? Obj, Vector2 Center, Direction Rotation, float Scale)> Objects { get; private set; } = new List<(SimObject, Vector2, Direction, float)>();

	/// <summary>
	/// Creates a new, empty MPTransformObjectsInput.
	/// </summary>
	public MPTransformObjectsInput()
	{
	}

	/// <summary>
	/// Creates a new MPTransformObjectsInput that moves the specified object to the specified world-relative location, rotation, and scale.
	/// The transform will be automatically converted to the object's preferred local coordinates.
	/// </summary>
	public MPTransformObjectsInput(SimObject obj, Vector2 worldCenter, Direction worldRot, float worldScale)
	{
		if (obj == null)
		{
			throw new ArgumentNullException("obj");
		}
		((ITransformableSimObject)obj).GetLocalTransform(worldCenter, worldRot, worldScale, out var localCenter, out var localRot, out var localScale);
		Objects.Add((obj, localCenter, localRot, localScale));
	}

	/// <summary>
	/// Executes this input on the specified game.
	/// </summary>
	/// <param name="playerIndex">The index of the player that made this input.</param>
	/// <param name="playerID">The ID of the player that made this input.</param>
	/// <param name="force">If true, the command will not check to see whether the source player is authorized to execute it.</param>
	public override void Execute(GameRoot game, int playerIndex, MessengerID playerID, bool force = false)
	{
		bool changed = true;
		while (changed && Objects.Count > 0)
		{
			changed = false;
			for (int i = Objects.Count - 1; i >= 0; i--)
			{
				if (Objects[i].Obj is ITransformableSimObject mobj)
				{
					if (mobj.SetLocalTransform(Objects[i].Center, Objects[i].Rotation, Objects[i].Scale))
					{
						Objects.RemoveAt(i);
						if (mobj is Ship ship)
						{
							ShipPhysics physics = ship.Physics;
							if (physics != null)
							{
								Body body = physics.Body;
								if (body != null)
								{
									body.Awake = true;
								}
							}
						}
						changed = true;
					}
				}
				else
				{
					Objects.RemoveAt(i);
				}
			}
		}
	}
}
