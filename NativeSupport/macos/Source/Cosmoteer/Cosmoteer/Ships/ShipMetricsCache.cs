using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.IO;
using Halfling;
using Halfling.IO;
using Halfling.Logging;
using Halfling.ObjectBits;
using Halfling.Serialization;

namespace Cosmoteer.Ships;

/// <summary>
/// Handles loading and caching of ship metrics data for a single folder.
/// </summary>
internal class ShipMetricsCache : IDisposable
{
	/// <summary>
	/// Stores cached metrics for a single ship.
	/// </summary>
	[ReflectiveSerialization(Explicit = true)]
	private class CachedMetrics
	{
		[Serialize]
		public DateTime Date;

		[Serialize]
		public int BaseCost;

		[Serialize]
		public int TotalCost;

		[Serialize]
		public int TechsCost;

		[Serialize]
		public int Crew;

		[Serialize]
		public string Author;

		[Serialize]
		public string Description;

		/// <summary>
		/// Creates a CachedMetrics object for the specified ship.
		/// </summary>
		public CachedMetrics(AbsolutePath path, DateTime date)
		{
			Date = date;
			Ship.LoadMetrics(path, out ShipRules _, out BaseCost, out TotalCost, out TechsCost, out Crew, out Author, out Description);
		}
	}

	private readonly ConcurrentDictionary<string, CachedMetrics> _cache = new ConcurrentDictionary<string, CachedMetrics>();

	private bool _needsSave;

	/// <summary>
	/// Gets the folder whose ship metrics are contained by this ShipMetricsCache object.
	/// </summary>
	public AbsolutePath Folder { get; }

	/// <summary>
	/// Creates a new ShipMetricsCache for the specified folder.
	/// </summary>
	public ShipMetricsCache(AbsolutePath folder)
	{
		if (folder == null)
		{
			throw new ArgumentNullException("folder");
		}
		Folder = folder;
		try
		{
			string cachePath = GetCachePath();
			if (!File.Exists(cachePath))
			{
				return;
			}
			using FileStream fs = File.OpenRead(cachePath);
			using BinaryReader reader = new BinaryReader(fs);
			int metricsCacheBuster = reader.ReadInt32();
			int rulesHash = reader.ReadInt32();
			if (metricsCacheBuster != 4 || rulesHash != GameApp.Rules.RulesHash)
			{
				return;
			}
			OBNode node = new OBNode(reader);
			Dictionary<string, CachedMetrics> cache = App.ObjectBitsSerializer.Read<Dictionary<string, CachedMetrics>>(node);
			foreach (var (filename, metrics) in cache)
			{
				AbsolutePath shipPath = Folder / filename;
				if (File.Exists(shipPath) && File.GetLastWriteTime(shipPath) == metrics.Date)
				{
					if (!_cache.TryAdd(filename, metrics))
					{
						throw new Exception("Couldn't add ship to cache.");
					}
				}
				else
				{
					_needsSave = true;
				}
			}
		}
		catch (Exception ex)
		{
			Logger.Log(ex.ToString());
		}
	}

	/// <summary>
	/// Saves the current in-memory cache of metrics to the ships.cache file.
	/// </summary>
	void IDisposable.Dispose()
	{
		SaveCacheFile();
	}

	/// <summary>
	/// Saves the current in-memory cache of metrics to the ships.cache file within the folder.
	/// </summary>
	public void SaveCacheFile()
	{
		if (!_needsSave)
		{
			return;
		}
		try
		{
			Dictionary<string, CachedMetrics> cache = new Dictionary<string, CachedMetrics>();
			foreach (var (filename, metrics) in _cache)
			{
				AbsolutePath shipPath = Folder / filename;
				if (File.Exists(shipPath) && File.GetLastWriteTime(shipPath) == metrics.Date)
				{
					cache.Add(filename, metrics);
				}
			}
			string cachePath = GetCachePath();
			Directory.CreateDirectory(Paths.ShipsCacheFolder);
			using FileStream fs = File.OpenWrite(cachePath);
			using BinaryWriter writer = new BinaryWriter(fs);
			writer.Write(4);
			writer.Write(GameApp.Rules.RulesHash);
			OBNode node = new OBNode();
			App.ObjectBitsSerializer.Write(node, cache);
			node.WriteTo(writer);
			_needsSave = false;
		}
		catch (Exception ex)
		{
			Logger.Log(ex.ToString());
		}
	}

	/// <summary>
	/// Outputs the cached metrics for the specified ship file.
	/// </summary>
	public void GetShipMetrics(string filename, out int baseCost, out int totalCost, out int techsCost, out int crew, out string author, out string description)
	{
		if (filename == null)
		{
			throw new ArgumentNullException("filename");
		}
		AbsolutePath shipPath = Folder / filename;
		DateTime date = File.GetLastWriteTime(shipPath);
		if (!_cache.TryGetValue(filename, out CachedMetrics metrics) || metrics.Date != date)
		{
			metrics = new CachedMetrics(shipPath, date);
			_cache[filename] = metrics;
			_needsSave = true;
		}
		baseCost = metrics.BaseCost;
		totalCost = metrics.TotalCost;
		techsCost = metrics.TechsCost;
		crew = metrics.Crew;
		author = metrics.Author;
		description = metrics.Description;
	}

	/// <summary>
	/// Returns the path of the cache file for this ShipMetricsCache.
	/// </summary>
	private string GetCachePath()
	{
		using HashWriter hash = new HashWriter();
		hash.Write(Folder);
		return Paths.ShipsCacheFolder / (hash.ComputeHashString() + ".cache");
	}
}
