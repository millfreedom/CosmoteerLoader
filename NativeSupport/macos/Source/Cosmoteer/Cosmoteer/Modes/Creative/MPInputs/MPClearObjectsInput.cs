using System;
using System.Linq;
using Cosmoteer.Bullets;
using Cosmoteer.Crew;
using Cosmoteer.Game;
using Cosmoteer.Game.Multiplayer;
using Cosmoteer.Ships;
using Cosmoteer.Simulation.Doodads;
using Halfling.Network;
using Halfling.Pooling;
using Halfling.Scene2D.Particles;
using Halfling.Serialization;

namespace Cosmoteer.Modes.Creative.MPInputs;

/// <summary>
/// Clears objects from the game simulation.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[SerialDerivedType(TypeName = "ClearSimulation")]
internal class MPClearObjectsInput : MPInput
{
	[Flags]
	public enum ObjectTypes
	{
		None = 0,
		JunkShips = 1,
		NonJunkShips = 2,
		Asteroids = 4,
		HomelessSpaceCrew = 8,
		Nuggets = 0x10,
		Bullets = 0x20,
		Planets = 0x40,
		Nebulas = 0x80,
		POIs = 0x100,
		Particles = 0x200,
		All = JunkShips | NonJunkShips | Asteroids | HomelessSpaceCrew | Nuggets | Bullets | Planets | Nebulas | POIs | Particles
	}

	/// <summary>
	/// Gets the types of objects to remove.
	/// </summary>
	[Serialize]
	public ObjectTypes Types { get; private set; }

	/// <summary>
	/// Creates a new MPClearObjectsInput.
	/// </summary>
	public MPClearObjectsInput(ObjectTypes types)
	{
		Types = types;
	}

	/// <summary>
	/// Executes this input on the specified game.
	/// </summary>
	/// <param name="playerIndex">The index of the player that made this input.</param>
	/// <param name="playerID">The ID of the player that made this input.</param>
	/// <param name="force">If true, the command will not check to see whether the source player is authorized to execute it.</param>
	public override void Execute(GameRoot game, int playerIndex, MessengerID playerID, bool force = false)
	{
		if ((Types & (ObjectTypes.JunkShips | ObjectTypes.NonJunkShips | ObjectTypes.Asteroids)) != 0)
		{
			using TempList<Ship> ships = TempList<Ship>.Alloc();
			foreach (Ship ship in game.Sim.Ships)
			{
				if (!game.Sim.Mode.AllowCullShip(ship))
				{
					continue;
				}
				if (ship.Rules.IsAsteroid)
				{
					if ((Types & ObjectTypes.Asteroids) != 0)
					{
						ships.Add(ship);
					}
				}
				else if (ship.IsJunk)
				{
					if ((Types & ObjectTypes.JunkShips) != 0)
					{
						ships.Add(ship);
					}
				}
				else if ((Types & ObjectTypes.NonJunkShips) != 0)
				{
					ships.Add(ship);
				}
			}
			foreach (Ship ship2 in ships)
			{
				game.Sim.Ships.Remove(ship2, dispose: true, handleLostShip: true);
			}
		}
		if ((Types & ObjectTypes.Bullets) != 0)
		{
			using TempList<Bullet> bullets = TempList<Bullet>.Alloc(game.Sim.Bullets);
			foreach (Bullet b in bullets)
			{
				game.Sim.Bullets.Remove(b);
			}
		}
		if ((Types & ObjectTypes.Planets) != 0)
		{
			using TempList<Doodad> doodads = TempList<Doodad>.Alloc(game.Sim.Doodads);
			foreach (Doodad d in doodads)
			{
				if (d is PlanetDoodad)
				{
					game.Sim.Doodads.Remove(d, dispose: true);
				}
			}
		}
		if ((Types & ObjectTypes.POIs) != 0)
		{
			using TempList<Doodad> doodads2 = TempList<Doodad>.Alloc(game.Sim.Doodads);
			foreach (Doodad d2 in doodads2)
			{
				if (d2 is POIDoodad)
				{
					game.Sim.Doodads.Remove(d2, dispose: true);
				}
			}
		}
		if ((Types & ObjectTypes.Nebulas) != 0)
		{
			game.Sim.Nebulas.Clear();
		}
		if ((Types & ObjectTypes.HomelessSpaceCrew) != 0)
		{
			using TempList<SpaceCrew> crew = TempList<SpaceCrew>.Alloc(game.Sim.Crew.InSpace);
			foreach (SpaceCrew c in crew)
			{
				Ship? homeShip = c.Soul.HomeShip;
				if (homeShip == null || !homeShip.ExistsInSim(game.Sim))
				{
					game.Sim.Crew.RemoveSpaceCrew(c);
				}
			}
		}
		if ((Types & ObjectTypes.Nuggets) != 0)
		{
			game.Sim.Nuggets.Clear();
		}
		if ((Types & ObjectTypes.Particles) == 0)
		{
			return;
		}
		foreach (SceneParticleSystem sps in game.Sim.DescendantComponents.OfType<SceneParticleSystem>())
		{
			sps.Clear();
		}
	}
}
