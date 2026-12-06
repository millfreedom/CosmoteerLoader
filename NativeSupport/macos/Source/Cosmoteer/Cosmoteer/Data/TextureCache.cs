using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using Halfling;
using Halfling.Geometry;
using Halfling.Graphics;
using Halfling.IO;
using Halfling.Logging;

namespace Cosmoteer.Data;

/// <summary>
/// Manages caching of textures.
/// </summary>
internal static class TextureCache
{
	private static readonly HashSet<AbsolutePath> _usedCacheFiles = new HashSet<AbsolutePath>();

	/// <summary>
	/// Loads a texture from the texture cache.
	/// </summary>
	public static TextureData? LoadTexture(string filepath, PostProcessParams postProcessParams, out IntVector2 sourceSize)
	{
		return LoadTexture(filepath, postProcessParams, out sourceSize, false);
	}

	/// <summary>
	/// Loads a texture from the texture cache.
	/// </summary>
	public static TextureData? LoadTexture(string filepath, PostProcessParams postProcessParams, out IntVector2 sourceSize, bool forceLoadFromScratch = false)
	{
		string sourcePath = App.Platform?.ResolveAssetPath(filepath) ?? filepath;
		DataCleaner.MarkFileUsed(sourcePath);
		if (postProcessParams.Compression == CompressionFormat.None)
		{
			sourceSize = default;
			return null;
		}
		string cacheFile;
		using (HashWriter writer = new HashWriter())
		{
			writer.Write(2);
			writer.Write(filepath);
			writer.Write(File.GetLastWriteTimeUtc(sourcePath).Ticks);
			postProcessParams.WriteTo(writer);
			cacheFile = Paths.TextureCacheFolder / (writer.ComputeHashString() + ".cache");
		}
		if (!forceLoadFromScratch && !GameApp.IsCachingDisabled && File.Exists(cacheFile))
		{
			try
			{
				MarkCacheFileUsed(new AbsolutePath(cacheFile));
				using FileStream fs = File.OpenRead(cacheFile);
				using MemoryStream decompressed = fs.DecompressGzip();
				using BinaryReader reader = new BinaryReader(decompressed);
				sourceSize = reader.ReadIntVector2();
				return TextureData.ReadFromRaw(reader);
			}
			catch (Exception ex)
			{
				Logger.Log(ex.ToString());
				try
				{
					File.Delete(cacheFile);
				}
				catch (Exception ex2)
				{
					Logger.Log(ex2.ToString());
				}
				return LoadTexture(filepath, postProcessParams, out sourceSize, forceLoadFromScratch: true);
			}
		}
		GameApp.Assets.LoadingUncachedAssets = true;
		TextureData ret = TextureData.LoadFrom(sourcePath);
		sourceSize = postProcessParams.ResizeTo ?? ret.PixelSize;
		ret.ApplyPostProcessParams(postProcessParams);
		if (!GameApp.IsCachingDisabled)
		{
			try
			{
				Directory.CreateDirectory(Paths.TextureCacheFolder);
				using FileStream fs2 = File.Create(cacheFile);
				using GZipStream gz = new GZipStream(fs2, CompressionLevel.Optimal);
				using BinaryWriter writer2 = new BinaryWriter(gz);
				writer2.Write(sourceSize);
				ret.WriteToRaw(writer2);
				MarkCacheFileUsed(new AbsolutePath(cacheFile));
			}
			catch
			{
				if (File.Exists(cacheFile))
				{
					try
					{
						File.Delete(cacheFile);
					}
					catch (Exception ex3)
					{
						Logger.Log(ex3.ToString());
					}
				}
			}
		}
		return ret;
	}

	/// <summary>
	/// Marks the specified cache file as used so that it doesn't get deleted later.
	/// </summary>
	public static void MarkCacheFileUsed(AbsolutePath file)
	{
		lock (_usedCacheFiles)
		{
			_usedCacheFiles.Add(file);
		}
	}

	/// <summary>
	/// Deletes any cache files that weren't used during loading.
	/// </summary>
	public static void DeleteUnusedCacheFiles()
	{
		if (GameApp.IsCachingDisabled || !Directory.Exists(Paths.TextureCacheFolder))
		{
			return;
		}
		lock (_usedCacheFiles)
		{
			string[] files = Directory.GetFiles(Paths.TextureCacheFolder);
			foreach (string file in files)
			{
				if (!_usedCacheFiles.Contains(new AbsolutePath(file)))
				{
					try
					{
						File.Delete(file);
					}
					catch
					{
					}
				}
			}
		}
	}
}
