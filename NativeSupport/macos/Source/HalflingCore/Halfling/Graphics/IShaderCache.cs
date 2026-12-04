using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using Halfling.IO;

namespace Halfling.Graphics;

/// <summary>
/// The interface for objects that implement a shader cache.
/// </summary>
public interface IShaderCache
{
	/// <summary>
	/// Attempts to load a shader from the shader cache.
	/// </summary>
	/// <param name="filepaths">The location(s) of the shader source code. May be null if the shader isn't being loaded from a source file, in which case the 'cacheBuster' parameter should be relied on to identify the shader.</param>
	/// <param name="cacheBuster">Any additional information that, if different from the cached shader, should cause loading to fail.</param>
	/// <param name="data">The compiled shader data, or null if loading a cached shader failed.</param>
	/// <returns>Whether a cached shader was successfully loaded from the cache.</returns>
	bool TryGetCachedShader(IEnumerable<AbsolutePath>? filepaths, string cacheBuster, [MaybeNullWhen(false)] out byte[] data);

	/// <summary>
	/// Puts a compiled shader into the shader cache.
	/// </summary>
	/// <param name="filepaths">The location(s) of the shader source code. May be null if the shader isn't being loaded from a source file, in which case the 'cacheBuster' parameter should be relied on to identify the shader.</param>
	/// <param name="cacheBuster">Any additional information that, if different from the cached shader, should cause loading to fail.</param>
	/// <param name="data">The compiled shader data.</param>
	void PutCachedShader(IEnumerable<AbsolutePath>? filepaths, string cacheBuster, byte[] data);

	/// <summary>
	/// Deletes a compiled shader from the shader cache, if it exists.
	/// </summary>
	void DeleteCachedShader(IEnumerable<AbsolutePath>? filepaths, string cacheBuster);
}
