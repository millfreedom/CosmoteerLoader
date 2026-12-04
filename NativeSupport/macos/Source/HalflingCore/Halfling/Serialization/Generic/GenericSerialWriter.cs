using System;
using System.Reflection;

namespace Halfling.Serialization.Generic;

/// <summary>
/// An abstract base class that allows objects to be written to an arbitrary underlying data source.
/// </summary>
public abstract class GenericSerialWriter
{
	/// <summary>
	/// Gets an object that represents the current serialization destination location.
	/// This may change as data is serialized.
	/// </summary>
	public abstract object DestKey { get; }

	/// <summary>
	/// Writes the specified object.
	/// </summary>
	/// <param name="flags">Bitwise-combined flags used to customize the serialization of the object.</param>
	/// <param name="progressTracker">The ProgressTracker? object used to keep track of long-running serialization tasks, or null to not track progress.</param>
	public void Write(object obj, WriteFlags flags = WriteFlags.None, ProgressTracker? progressTracker = null, MemberInfo? member = null)
	{
		if (obj == null)
		{
			throw new ArgumentNullException("obj");
		}
		Write(obj, obj.GetType(), flags, progressTracker, member);
	}

	/// <summary>
	/// Writes the specified object of the specified type.
	/// </summary>
	/// <param name="flags">Bitwise-combined flags used to customize the serialization of the object.</param>
	/// <param name="progressTracker">The ProgressTracker? object used to keep track of long-running serialization tasks, or null to not track progress.</param>
	public abstract void Write(object? obj, Type type, WriteFlags flags = WriteFlags.None, ProgressTracker? progressTracker = null, MemberInfo? member = null);

	/// <summary>
	/// Writes the specified object to the specified path
	/// </summary>
	/// <param name="flags">Bitwise-combined flags used to customize the serialization of the object.</param>
	/// <param name="progressTracker">The ProgressTracker? object used to keep track of long-running serialization tasks, or null to not track progress.</param>
	public void WriteToPath(string path, object obj, WriteFlags flags = WriteFlags.None, ProgressTracker? progressTracker = null, MemberInfo? member = null)
	{
		if (obj == null)
		{
			throw new ArgumentNullException("obj");
		}
		WriteToPath(path, obj, obj.GetType(), flags, progressTracker, member);
	}

	/// <summary>
	/// Writes the specified object of the specified type to the specified path.
	/// </summary>
	/// <param name="flags">Bitwise-combined flags used to customize the serialization of the object.</param>
	/// <param name="progressTracker">The ProgressTracker? object used to keep track of long-running serialization tasks, or null to not track progress.</param>
	public abstract void WriteToPath(string path, object? obj, Type type, WriteFlags flags = WriteFlags.None, ProgressTracker? progressTracker = null, MemberInfo? member = null);

	/// <summary>
	/// Uses reflection to write the specified object's serializable fields and properties.
	/// </summary>
	public void ReflectiveWrite(object obj, ProgressTracker? progressTracker = null, MemberInfo? member = null)
	{
		if (obj == null)
		{
			throw new ArgumentNullException("obj");
		}
		ReflectiveWrite(obj, obj.GetType(), progressTracker, member);
	}

	/// <summary>
	/// Uses reflection to write the specified object's serializable fields and properties.
	/// </summary>
	public abstract void ReflectiveWrite(object obj, Type type, ProgressTracker? progressTracker = null, MemberInfo? member = null);

	/// <summary>
	/// Uses reflection to write the specified object's serializable fields and properties to the specified path.
	/// </summary>
	public void ReflectiveWriteToPath(string path, object obj, ProgressTracker? progressTracker = null, MemberInfo? member = null)
	{
		if (obj == null)
		{
			throw new ArgumentNullException("obj");
		}
		ReflectiveWriteToPath(path, obj, obj.GetType(), progressTracker, member);
	}

	/// <summary>
	/// Uses reflection to write the specified object's serializable fields and properties to the specified path.
	/// </summary>
	public abstract void ReflectiveWriteToPath(string path, object obj, Type type, ProgressTracker? progressTracker = null, MemberInfo? member = null);

	/// <summary>
	/// Returns a new GenericSerialWriter that writes to the specified path relative to this writer's path.
	/// </summary>
	public abstract GenericSerialWriter GetWriterForPath(string relativePath);

	/// <summary>
	/// Returns a new GenericSerialWriter that may use the specified custom serializers to serialize objects.
	/// </summary>
	public abstract GenericSerialWriter GetWriterWithCustomSerializers(params IGenericSerializer[] customSerializers);
}
