using System;

namespace Halfling.Graphics;

/// <summary>
/// Allows access to a single primitive managed by a PrimitiveManager.
/// </summary>
public abstract class ManagedPrimitive<T> : IDisposable where T : unmanaged
{
	/// <summary>
	/// Gets the PrimitiveManager that is managing this ManagedPrimitive,
	/// or null if it is no longer being managed.
	/// </summary>
	public abstract PrimitiveManager<T> Manager { get; }

	/// <summary>
	/// Gets or sets the actual primitive data.
	/// </summary>
	public abstract T Data { get; set; }

	/// <summary>
	/// Destroys this ManagedPrimitive, removing it from the PrimitiveManager.
	/// This is equivalent to calling Manager.DestroyPrimitive on this primitive.
	/// </summary>
	public abstract void Dispose();
}
