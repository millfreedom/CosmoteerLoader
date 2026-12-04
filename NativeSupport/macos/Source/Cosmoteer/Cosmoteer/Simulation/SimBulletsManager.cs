using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Cosmoteer.Bullets;
using Cosmoteer.Bullets.Targeting;
using Cosmoteer.Game;
using Cosmoteer.Game.Multiplayer;
using Halfling.Geometry;
using Halfling.Geometry.Containers2D;
using Halfling.Serialization.Generic;

namespace Cosmoteer.Simulation;

/// <summary>
/// Manages all of the bullets currently in the simulation.
/// </summary>
internal class SimBulletsManager : SimComponent, IReadOnlyCollection<Bullet>, IEnumerable<Bullet>, IEnumerable
{
	private readonly List<Bullet> _bullets = new List<Bullet>();

	/// <summary>
	/// Gets the number of bullets currently in the game.
	/// </summary>
	public int Count => _bullets.Count;

	/// <summary>
	/// Gets a geometric collection containing the targetable bullets in the game.
	/// </summary>
	public GeoTree<BulletTargetable, Vector2> TargetableBullets { get; } = new GeoTree<BulletTargetable, Vector2>();

	/// <summary>
	/// Creates the SimBulletsManager.
	/// </summary>
	public SimBulletsManager(SimRoot sim)
		: base(sim)
	{
		sim.Components.Add(this);
	}

	/// <summary>
	/// Generates the integrity hash for all the bullets in the simulation.
	/// </summary>
	public void GetIntegrityHash(IntegrityHash iHash)
	{
		_bullets.Count.GetIntegrityHash(iHash);
		GameRoot? game = Game;
		if (game != null && game.NetManager.DesyncDebuggingEnabled)
		{
			for (int i = 0; i < _bullets.Count; i++)
			{
				_bullets[i].GetIntegrityHash(iHash);
			}
		}
	}

	/// <summary>
	/// Writes the current state of the game's bullets to the specified GenericSerialWriter.
	/// </summary>
	public void WriteTo(GenericSerialWriter writer)
	{
		if (writer == null)
		{
			throw new ArgumentNullException("writer");
		}
		writer.Write(_bullets.Where((Bullet b) => !b.IsMarkedForDestruction).ToList());
	}

	/// <summary>
	/// Reads the current state of the game's bullets from the specified GenericSerialReader.
	/// </summary>
	public void ReadFrom(GenericSerialReader reader)
	{
		if (reader == null)
		{
			throw new ArgumentNullException("reader");
		}
		Bullet[] bullets = reader.Read<Bullet[]>();
		Bullet[] array = bullets;
		foreach (Bullet bullet in array)
		{
			if (bullet != null)
			{
				Add(bullet);
			}
		}
	}

	/// <summary>
	/// Adds the specified bullet to the game.
	/// </summary>
	public void Add(Bullet bullet)
	{
		if (bullet == null)
		{
			throw new ArgumentNullException("bullet");
		}
		if (bullet.Root != null)
		{
			throw new InvalidOperationException("The specified bullet is already part of another scene.");
		}
		_bullets.Add(bullet);
		bullet.Parent = Sim;
	}

	/// <summary>
	/// Removes the specified bullet from the game.
	/// </summary>
	public void Remove(Bullet bullet)
	{
		if (bullet == null)
		{
			throw new ArgumentNullException("bullet");
		}
		if (bullet.Root != Sim)
		{
			throw new InvalidOperationException("The specified bullet is not part of this scene.");
		}
		_bullets.Remove(bullet);
		bullet.Parent = null;
	}

	/// <summary>
	/// Returns an enumerator that iterates through all of the bullets currently in the game.
	/// </summary>
	IEnumerator IEnumerable.GetEnumerator()
	{
		return _bullets.GetEnumerator();
	}

	/// <summary>
	/// Returns an enumerator that iterates through all of the bullets currently in the game.
	/// </summary>
	public IEnumerator<Bullet> GetEnumerator()
	{
		return _bullets.GetEnumerator();
	}
}
