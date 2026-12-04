using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.IO;
using Halfling.Graphics;
using Halfling.IO;

namespace Cosmoteer.Data;

/// <summary>
/// Manages caching of compiled shaders.
/// </summary>
internal class ShaderCache : IShaderCache
{
	public static readonly ShaderCache Instance = new ShaderCache();

	private static readonly HashSet<AbsolutePath> _usedCacheFiles = new HashSet<AbsolutePath>();

	private ShaderCache()
	{
	}

	/// <summary>
	/// Deletes any cache files that weren't used during loading.
	/// </summary>
	public static void DeleteUnusedCacheFiles()
	{
		if (GameApp.IsCachingDisabled || !Directory.Exists(Paths.ShaderCacheFolder))
		{
			return;
		}
		lock (_usedCacheFiles)
		{
			string[] files = Directory.GetFiles(Paths.ShaderCacheFolder);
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

	/// <summary>
	/// Attempts to load a shader from the shader cache.
	/// </summary>
	/// <param name="filepaths">The location(s) of the shader source code. May be null if the shader isn't being loaded from a source file, in which case the 'cacheBuster' parameter should be relied on to identify the shader.</param>
	/// <param name="cacheBuster">Any additional information that, if different from the cached shader, should cause loading to fail.</param>
	/// <param name="data">The compiled shader data, or null if loading a cached shader failed.</param>
	/// <returns>Whether a cached shader was successfully loaded from the cache.</returns>
	public bool TryGetCachedShader(IEnumerable<AbsolutePath>? filepaths, string cacheBuster, [MaybeNullWhen(false)] out byte[] data)
	{
		if (GameApp.IsDeveloperMode && filepaths != null)
		{
			foreach (AbsolutePath path in filepaths)
			{
				DataCleaner.MarkFileUsed(path);
			}
		}
		if (GameApp.IsCachingDisabled)
		{
			data = null;
			return false;
		}
		AbsolutePath cacheFile = GetCacheFile(filepaths, cacheBuster);
		if (File.Exists(cacheFile))
		{
			try
			{
				data = File.ReadAllBytes(cacheFile);
				lock (_usedCacheFiles)
				{
					_usedCacheFiles.Add(cacheFile);
				}
				return true;
			}
			catch
			{
			}
		}
		GameApp.Assets.LoadingUncachedAssets = true;
		data = null;
		return false;
	}

	/// <summary>
	/// Puts a compiled shader into the shader cache.
	/// </summary>
	/// <param name="filepaths">The location(s) of the shader source code. May be null if the shader isn't being loaded from a source file, in which case the 'cacheBuster' parameter should be relied on to identify the shader.</param>
	/// <param name="cacheBuster">Any additional information that, if different from the cached shader, should cause loading to fail.</param>
	/// <param name="data">The compiled shader data.</param>
	public void PutCachedShader(IEnumerable<AbsolutePath>? filepaths, string cacheBuster, byte[] data)
	{
		if (GameApp.IsCachingDisabled)
		{
			return;
		}
		AbsolutePath cacheFile = GetCacheFile(filepaths, cacheBuster);
		try
		{
			Directory.CreateDirectory(cacheFile.Directory);
			File.WriteAllBytes(cacheFile, data);
			lock (_usedCacheFiles)
			{
				_usedCacheFiles.Add(cacheFile);
			}
		}
		catch
		{
		}
	}

	/// <summary>
	/// Deletes a compiled shader from the shader cache, if it exists.
	/// </summary>
	public void DeleteCachedShader(IEnumerable<AbsolutePath>? filepaths, string cacheBuster)
	{
		if (GameApp.IsCachingDisabled)
		{
			return;
		}
		AbsolutePath cacheFile = GetCacheFile(filepaths, cacheBuster);
		try
		{
			File.Delete(cacheFile);
		}
		catch
		{
		}
	}

	/// <summary>
	/// Returns the name of the cache file for the specified shader.
	/// </summary>
	private static AbsolutePath GetCacheFile(IEnumerable<AbsolutePath>? filepaths, string cacheBuster)
	{
		using HashWriter writer = new HashWriter();
		writer.Write(0);
		if (filepaths != null)
		{
			foreach (AbsolutePath filepath in filepaths)
			{
				writer.Write(filepath);
				writer.Write(File.GetLastWriteTimeUtc(filepath).Ticks);
			}
		}
		writer.Write(cacheBuster);
		return Paths.ShaderCacheFolder / (writer.ComputeHashString() + ".cache");
	}
}
