using System;

namespace Cosmoteer.Ships.Rendering;

/// <summary>
/// Allows access to a single primitive managed by a AtlasQuadManager.
/// </summary>
internal abstract class ManagedAtlasQuad : IDisposable
{
	/// <summary>
	/// Gets the PrimitiveManager that is managing this ManagedAtlasQuad,
	/// or null if it is no longer being managed.
	/// </summary>
	public abstract AtlasQuadManager? Manager { get; }

	/// <summary>
	/// Gets or sets the actual primitive data.
	/// </summary>
	public abstract AtlasQuad Data { get; set; }

	/// <summary>
	/// Destroys this ManagedAtlasQuad, removing it from the AtlasQuadManager.
	/// This is equivalent to calling Manager.DestroyQuad on this primitive.
	/// </summary>
	public abstract void Dispose();
}
