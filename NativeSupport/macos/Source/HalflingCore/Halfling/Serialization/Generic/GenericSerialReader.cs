using System;
using System.Diagnostics.CodeAnalysis;
using System.Reflection;
using Halfling.Serialization.Base;

namespace Halfling.Serialization.Generic;

/// <summary>
/// An abstract base class that allows objects to be read from an arbitrary underlying data source.
/// </summary>
public abstract class GenericSerialReader
{
	/// <summary>
	/// Gets an object that can be used to track the current deserialization source location.
	/// This may change as the data is deserialized.
	/// </summary>
	public abstract object SourceKey { get; }

	/// <summary>
	/// Returns whether there exists a value to be read at the specified path.
	/// </summary>
	public abstract bool HasPath(string path);

	/// <summary>
	/// Reads an object of the specified type.
	/// </summary>
	/// <param name="flags">Bitwise-combined flags used to customize the deserialization of the object.</param>
	/// <param name="progressTracker">The ProgressTracker? object used to keep track of long-running deserialization tasks, or null to not track progress.</param>
	public abstract object? Read(Type type, ReadFlags flags = ReadFlags.None, ProgressTracker? progressTracker = null, MemberInfo? member = null);

	/// <summary>
	/// Reads an object of the specified type.
	/// </summary>
	/// <param name="flags">Bitwise-combined flags used to customize the deserialization of the object.</param>
	/// <param name="progressTracker">The ProgressTracker? object used to keep track of long-running deserialization tasks, or null to not track progress.</param>
	public T Read<T>(ReadFlags flags = ReadFlags.None, ProgressTracker? progressTracker = null, MemberInfo? member = null)
	{
		return (T)Read(typeof(T), flags, progressTracker, member);
	}

	/// <summary>
	/// Reads an object of the specified type from the specified path.
	/// </summary>
	/// <param name="flags">Bitwise-combined flags used to customize the deserialization of the object.</param>
	/// <param name="progressTracker">The ProgressTracker? object used to keep track of long-running deserialization tasks, or null to not track progress.</param>
	public abstract object? ReadFromPath(string path, Type type, ReadFlags flags = ReadFlags.None, ProgressTracker? progressTracker = null, MemberInfo? member = null);

	/// <summary>
	/// Reads an object of the specified type from the specified path if it exists.
	/// </summary>
	/// <param name="flags">Bitwise-combined flags used to customize the deserialization of the object.</param>
	/// <param name="progressTracker">The ProgressTracker? object used to keep track of long-running deserialization tasks, or null to not track progress.</param>
	public abstract bool TryReadFromPath(string path, Type type, out object? value, ReadFlags flags = ReadFlags.None, ProgressTracker? progressTracker = null, MemberInfo? member = null);

	/// <summary>
	/// Reads an object of the specified type from the specified path, or returns a default value if there is no value at the specified path.
	/// </summary>
	/// <param name="defaultValue">The value to return if there is no value at the specified path.</param>
	/// <param name="flags">Bitwise-combined flags used to customize the deserialization of the object.</param>
	/// <param name="progressTracker">The ProgressTracker? object used to keep track of long-running deserialization tasks, or null to not track progress.</param>
	public object? ReadOptionalFromPath(string path, Type type, object? defaultValue, ReadFlags flags = ReadFlags.None, ProgressTracker? progressTracker = null, MemberInfo? member = null)
	{
		if (TryReadFromPath(path, type, out object value, flags, progressTracker, member))
		{
			return value;
		}
		return defaultValue;
	}

	/// <summary>
	/// Reads an object of the specified type from the specified path.
	/// </summary>
	/// <param name="flags">Bitwise-combined flags used to customize the deserialization of the object.</param>
	/// <param name="progressTracker">The ProgressTracker? object used to keep track of long-running deserialization tasks, or null to not track progress.</param>
	public T ReadFromPath<T>(string path, ReadFlags flags = ReadFlags.None, ProgressTracker? progressTracker = null, MemberInfo? member = null)
	{
		return (T)ReadFromPath(path, typeof(T), flags, progressTracker, member);
	}

	/// <summary>
	/// Reads an object of the specified type from the specified path if it exists.
	/// </summary>
	/// <param name="flags">Bitwise-combined flags used to customize the deserialization of the object.</param>
	/// <param name="progressTracker">The ProgressTracker? object used to keep track of long-running deserialization tasks, or null to not track progress.</param>
	public bool TryReadFromPath<T>(string path, [MaybeNullWhen(false)] out T value, ReadFlags flags = ReadFlags.None, ProgressTracker? progressTracker = null, MemberInfo? member = null)
	{
		if (TryReadFromPath(path, typeof(T), out object obj, flags, progressTracker, member))
		{
			value = (T)obj;
			return true;
		}
		value = default;
		return false;
	}

	/// <summary>
	/// Reads an object of the specified type from the specified path, or returns a default value if there is no value at the specified path.
	/// </summary>
	/// <param name="defaultValue">The value to return if there is no value at the specified path.</param>
	/// <param name="progressTracker">The ProgressTracker? object used to keep track of long-running deserialization tasks, or null to not track progress.</param>
	public T ReadOptionalFromPath<T>(string path, T defaultValue, ReadFlags flags = ReadFlags.None, ProgressTracker? progressTracker = null, MemberInfo? member = null)
	{
		if (TryReadFromPath<T>(path, out var value, flags, progressTracker, member))
		{
			return value;
		}
		return defaultValue;
	}

	/// <summary>
	/// Reads an existing object's content.
	/// </summary>
	/// <param name="progressTracker">The ProgressTracker? object used to keep track of long-running deserialization tasks, or null to not track progress.</param>
	public void ReadContent(object target, ReadFlags flags = ReadFlags.None, ProgressTracker? progressTracker = null, MemberInfo? member = null)
	{
		if (target == null)
		{
			throw new ArgumentNullException("target");
		}
		ReadContent(target, target.GetType(), flags, progressTracker, member);
	}

	/// <summary>
	/// Reads an existing object's content.
	/// </summary>
	/// <param name="progressTracker">The ProgressTracker? object used to keep track of long-running deserialization tasks, or null to not track progress.</param>
	public abstract void ReadContent(object target, Type type, ReadFlags flags = ReadFlags.None, ProgressTracker? progressTracker = null, MemberInfo? member = null);

	/// <summary>
	/// Reads an existing object's content from the specified path.
	/// </summary>
	/// <param name="progressTracker">The ProgressTracker? object used to keep track of long-running deserialization tasks, or null to not track progress.</param>
	public void ReadContentFromPath(string path, object target, ReadFlags flags = ReadFlags.None, ProgressTracker? progressTracker = null, MemberInfo? member = null)
	{
		if (target == null)
		{
			throw new ArgumentNullException("target");
		}
		ReadContentFromPath(path, target, target.GetType(), flags, progressTracker, member);
	}

	/// <summary>
	/// Reads an existing object's content from the specified path.
	/// </summary>
	/// <param name="progressTracker">The ProgressTracker? object used to keep track of long-running deserialization tasks, or null to not track progress.</param>
	public abstract void ReadContentFromPath(string path, object target, Type type, ReadFlags flags = ReadFlags.None, ProgressTracker? progressTracker = null, MemberInfo? member = null);

	/// <summary>
	/// Reads an existing object's content from the specified path if it exists.
	/// </summary>
	/// <param name="progressTracker">The ProgressTracker? object used to keep track of long-running deserialization tasks, or null to not track progress.</param>
	public bool TryReadContentFromPath(string path, object target, ReadFlags flags = ReadFlags.None, ProgressTracker? progressTracker = null, MemberInfo? member = null)
	{
		if (target == null)
		{
			throw new ArgumentNullException("target");
		}
		return TryReadContentFromPath(path, target, target.GetType(), flags, progressTracker, member);
	}

	/// <summary>
	/// Reads an existing object's content from the specified path if it exists.
	/// </summary>
	/// <param name="progressTracker">The ProgressTracker? object used to keep track of long-running deserialization tasks, or null to not track progress.</param>
	public abstract bool TryReadContentFromPath(string path, object target, Type type, ReadFlags flags = ReadFlags.None, ProgressTracker? progressTracker = null, MemberInfo? member = null);

	/// <summary>
	/// Uses reflection to read an object's serializable fields and properties.
	/// </summary>
	/// <param name="forceNoOption">If true, an exception will still be thrown when data isn't found even for optional fields and properties.</param>
	/// <param name="progressTracker">The ProgressTracker? object used to keep track of long-running deserialization tasks, or null to not track progress.</param>
	public void ReflectiveRead(object target, bool forceNoOption = false, ProgressTracker? progressTracker = null, MemberInfo? member = null)
	{
		if (target == null)
		{
			throw new ArgumentNullException("target");
		}
		ReflectiveRead(target, target.GetType(), forceNoOption, progressTracker, member);
	}

	/// <summary>
	/// Uses reflection to read an object's serializable fields and properties.
	/// </summary>
	/// <param name="forceNoOption">If true, an exception will still be thrown when data isn't found even for optional fields and properties.</param>
	/// <param name="progressTracker">The ProgressTracker? object used to keep track of long-running deserialization tasks, or null to not track progress.</param>
	public abstract void ReflectiveRead(object target, Type type, bool forceNoOption = false, ProgressTracker? progressTracker = null, MemberInfo? member = null);

	/// <summary>
	/// Uses reflection to read an object's serializable fields and properties from the specified path.
	/// </summary>
	/// <param name="forceNoOption">If true, an exception will still be thrown when data isn't found even for optional fields and properties.</param>
	/// <param name="progressTracker">The ProgressTracker? object used to keep track of long-running deserialization tasks, or null to not track progress.</param>
	public void ReflectiveReadFromPath(string path, object target, bool forceNoOption = false, ProgressTracker? progressTracker = null, MemberInfo? member = null)
	{
		if (target == null)
		{
			throw new ArgumentNullException("target");
		}
		ReflectiveReadFromPath(path, target, target.GetType(), forceNoOption, progressTracker, member);
	}

	/// <summary>
	/// Uses reflection to read an object's serializable fields and properties from the specified path.
	/// </summary>
	/// <param name="forceNoOption">If true, an exception will still be thrown when data isn't found even for optional fields and properties.</param>
	/// <param name="progressTracker">The ProgressTracker? object used to keep track of long-running deserialization tasks, or null to not track progress.</param>
	public abstract void ReflectiveReadFromPath(string path, object target, Type type, bool forceNoOption = false, ProgressTracker? progressTracker = null, MemberInfo? member = null);

	/// <summary>
	/// Uses reflection to read an object's serializable fields and properties from the specified path if it exists.
	/// </summary>
	/// <param name="forceNoOption">If true, an exception will still be thrown when data isn't found even for optional fields and properties.</param>
	/// <param name="progressTracker">The ProgressTracker? object used to keep track of long-running deserialization tasks, or null to not track progress.</param>
	public bool TryReflectiveReadFromPath(string path, object target, bool forceNoOption = false, ProgressTracker? progressTracker = null, MemberInfo? member = null)
	{
		if (target == null)
		{
			throw new ArgumentNullException("target");
		}
		return TryReflectiveReadFromPath(path, target, target.GetType(), forceNoOption, progressTracker, member);
	}

	/// <summary>
	/// Uses reflection to read an object's serializable fields and properties from the specified path if it exists.
	/// </summary>
	/// <param name="forceNoOption">If true, an exception will still be thrown when data isn't found even for optional fields and properties.</param>
	/// <param name="progressTracker">The ProgressTracker? object used to keep track of long-running deserialization tasks, or null to not track progress.</param>
	public abstract bool TryReflectiveReadFromPath(string path, object target, Type type, bool forceNoOption = false, ProgressTracker? progressTracker = null, MemberInfo? member = null);

	/// <summary>
	/// Returns a new GenericSerialReader that reads from the specified path relative to this reader's path.
	/// </summary>
	public abstract GenericSerialReader GetReaderForPath(string relativePath);

	/// <summary>
	/// Returns a new GenericSerialReader that reads from the specified path relative to this reader's path if it exists.
	/// </summary>
	public abstract bool TryGetReaderForPath(string relativePath, [MaybeNullWhen(false)] out GenericSerialReader reader);

	/// <summary>
	/// Returns a new GenericSerialReader that may use the specified custom deserializers to deserialize objects.
	/// </summary>
	public abstract GenericSerialReader GetReaderWithCustomDeserializers(params IGenericDeserializer[] customDeserializers);

	/// <summary>
	/// Returns a new GenericSerialReader that may use the specified custom content deserializers to deserialize objects.
	/// </summary>
	public abstract GenericSerialReader GetReaderWithCustomContentDeserializers(params IGenericContentDeserializer[] customContentDeserializers);

	/// <summary>
	/// Creates and returns a new tracking context used to disambiguate tracked objects read from the same source.
	/// May return null if there is no relevant tracking context.
	/// </summary>
	public abstract ITrackingContext? CreateTrackingContext();
}
