using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using Cosmoteer.GalaxyMap;
using Cosmoteer.Simulation;
using Halfling;
using Halfling.ObjectBits;
using Halfling.Serialization;
using Halfling.Serialization.Generic;

namespace Cosmoteer.Game;

/// <summary>
/// Stores archived (serialized and compressed) game simulations associated with map nodes.
/// </summary>
internal class GameSimArchive
{
	private readonly Dictionary<MapNode, byte[]> _archive = new Dictionary<MapNode, byte[]>();

	/// <summary>
	/// Gets the GameRoot containing all of the archived simulations.
	/// </summary>
	public GameRoot Game { get; }

	/// <summary>
	/// Creates a new GameSimArchive.
	/// </summary>
	public GameSimArchive(GameRoot game)
	{
		if (game == null)
		{
			throw new ArgumentNullException("game");
		}
		Game = game;
	}

	/// <summary>
	/// Saves the state of the specified simulation and associates the saved state with the specified map node.
	/// </summary>
	public void SaveSim(MapNode node, SimRoot sim)
	{
		if (node == null)
		{
			throw new ArgumentNullException("node");
		}
		if (sim == null)
		{
			throw new ArgumentNullException("sim");
		}
		using MemoryStream stream = new MemoryStream();
		using (GZipStream gz = new GZipStream(stream, CompressionMode.Compress))
		{
			OBNode ob = new OBNode();
			App.ObjectBitsSerializer.Write(ob, sim);
			ob.WriteTo(gz);
		}
		byte[] bytes = stream.ToArray();
		lock (_archive)
		{
			_archive.Add(node, bytes);
		}
	}

	/// <summary>
	/// Loads and returns the state of the simulation associated with the specified map node.
	/// </summary>
	/// <param name="deleteSaved">If true, the saved simulation state will be deleted from the archive.</param>
	public SimRoot LoadSim(MapNode node, bool deleteSaved)
	{
		if (node == null)
		{
			throw new ArgumentNullException("node");
		}
		byte[] bytes;
		lock (_archive)
		{
			bytes = _archive[node];
			if (deleteSaved)
			{
				_archive.Remove(node);
			}
		}
		using MemoryStream stream = new MemoryStream(bytes);
		using MemoryStream decompressed = stream.DecompressGzip();
		OBNode ob = new OBNode(decompressed);
		SavedSimUpgrader.Upgrade(ob);
		using SerialState state = SerialState.BeginOperation();
		state.SetCustomObject(Game);
		state.SetCustomObject(node);
		return App.ObjectBitsSerializer.Read<SimRoot>(ob);
	}

	/// <summary>
	/// Returns whether the archive contains a simulation associated with the specified map node.
	/// </summary>
	public bool ContainsSim(MapNode node)
	{
		if (node == null)
		{
			throw new ArgumentNullException("node");
		}
		lock (_archive)
		{
			return _archive.ContainsKey(node);
		}
	}

	/// <summary>
	/// Removes the simulation associated with the specified map node from the archive.
	/// </summary>
	public bool RemoveSim(MapNode node)
	{
		if (node == null)
		{
			throw new ArgumentNullException("node");
		}
		lock (_archive)
		{
			return _archive.Remove(node);
		}
	}

	/// <summary>
	/// Reads the contents of the simulation archive from the specified GenericSerialReader.
	/// </summary>
	public void ReadFrom(GenericSerialReader reader)
	{
		if (reader == null)
		{
			throw new ArgumentNullException("reader");
		}
		lock (_archive)
		{
			_archive.Clear();
			foreach (var (node, bytes) in reader.Read<Dictionary<MapNode, byte[]>>())
			{
				_archive.Add(node, bytes);
			}
		}
	}

	/// <summary>
	/// Writes the contents of the simulation archive to the specified GenericSerialWriter.
	/// </summary>
	public void WriteTo(GenericSerialWriter writer)
	{
		if (writer == null)
		{
			throw new ArgumentNullException("writer");
		}
		lock (_archive)
		{
			writer.Write(_archive);
		}
	}
}
