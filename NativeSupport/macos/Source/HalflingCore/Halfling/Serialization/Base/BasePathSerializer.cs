using System;
using System.Diagnostics.CodeAnalysis;
using System.Reflection;
using Halfling.Serialization.Generic;

namespace Halfling.Serialization.Base;

/// <summary>
/// Extends the BaseSerializeer abstract class to add method overloads that accept path parameters.
/// </summary>
/// <typeparam name="TSerializer">The type deriving from BaseSerializer.</typeparam>
/// <typeparam name="TSource">The type from which objects will be deserialized.</typeparam>
/// <typeparam name="TDest">The type to which objects will be serialized.</typeparam>
/// <typeparam name="TDestSymlink">The type that stores a symbolic link to a destination object.</typeparam>
/// <typeparam name="TIBaseSerializable">The interface that indicates a type can serialize itself.</typeparam>
/// <typeparam name="TIBaseSerializer">The interface implemented by objects that can serialize other objects.</typeparam>
/// <typeparam name="TIBaseDeserializer">The interface implemented by objects that can deserialize other objects.</typeparam>
/// <typeparam name="TIBaseContentDeserializable">The interface implemented by objects that can deserialize their own content.</typeparam>
/// <typeparam name="TIBaseContentDeserializer">The interface implemented by objects that can deserialize the content of other objects.</typeparam>
/// <typeparam name="TConstructorAttribute">The attribute attached to constructors and static methods of objects that can deserialize themselves.</typeparam>
/// <typeparam name="TReadContext">The context type passed through for reading.</typeparam>
/// <typeparam name="TWriteContext">The context type passed through for writing.</typeparam>
public abstract class BasePathSerializer<TSerializer, TSource, TDest, TDestSymlink, TIBaseSerializable, TIBaseSerializer, TIBaseDeserializer, TIBaseContentDeserializable, TIBaseContentDeserializer, TConstructorAttribute, TReadContext, TWriteContext> : BaseSerializer<TSerializer, TSource, TDest, TDestSymlink, TIBaseSerializable, TIBaseSerializer, TIBaseDeserializer, TIBaseContentDeserializable, TIBaseContentDeserializer, TConstructorAttribute, TReadContext, TWriteContext> where TSerializer : BasePathSerializer<TSerializer, TSource, TDest, TDestSymlink, TIBaseSerializable, TIBaseSerializer, TIBaseDeserializer, TIBaseContentDeserializable, TIBaseContentDeserializer, TConstructorAttribute, TReadContext, TWriteContext> where TIBaseSerializable : class, IBaseSerializable<TSerializer, TDest> where TIBaseSerializer : class, IBaseSerializer<TSerializer, TDest> where TIBaseDeserializer : class, IBaseDeserializer<TSerializer, TSource> where TIBaseContentDeserializable : class, IBaseContentDeserializable<TSerializer, TSource> where TIBaseContentDeserializer : class, IBaseContentDeserializer<TSerializer, TSource> where TConstructorAttribute : BaseConstructorAttribute where TReadContext : class where TWriteContext : class
{
	/// <summary>
	/// Initializes a new BasePathSerializer.
	/// </summary>
	/// <param name="registerDefaults">Whether the default custom serializers and deserializers should be automatically registered.</param>
	protected BasePathSerializer(bool registerDefaults)
		: base(registerDefaults)
	{
	}

	/// <summary>
	/// Initializes a new BasePathSerializer.
	/// </summary>
	/// <param name="baseSerializer">The serializer from which this serializer will inherit registered custom serializers, deserializers, and content deserializers.</param>
	protected BasePathSerializer(TSerializer baseSerializer)
		: base(baseSerializer)
	{
	}

	/// <summary>
	/// Writes the specified object to the specified path in the specified destination.
	/// </summary>
	/// <param name="obj">The ProgressTracker? object used to keep track of long-running serialization tasks, or null to not track progress.</param>
	/// <param name="flags">Bitwise-combined flags used to customize the serialization of the object.</param>
	public void WriteToPath(TDest dest, string path, object? obj, WriteFlags flags = WriteFlags.None, ProgressTracker? progressTracker = null, MemberInfo? member = null)
	{
		if (obj == null)
		{
			throw new ArgumentNullException("obj");
		}
		WriteToPath(dest, path, obj, obj.GetType(), flags, progressTracker, member);
	}

	/// <summary>
	/// Writes the specified object of the specified type to the specified path in the specified destination.
	/// </summary>
	/// <param name="flags">Bitwise-combined flags used to customize the serialization of the object.</param>
	/// <param name="progressTracker">The ProgressTracker? object used to keep track of long-running serialization tasks, or null to not track progress.</param>
	public void WriteToPath(TDest dest, string path, object? obj, Type type, WriteFlags flags = WriteFlags.None, ProgressTracker? progressTracker = null, MemberInfo? member = null)
	{
		if (dest == null)
		{
			throw new ArgumentNullException("dest");
		}
		if (path == null)
		{
			throw new ArgumentNullException("path");
		}
		TWriteContext context = GetImplicitWriteContext(SerialState.CurrentOperation, dest);
		dest = MakeDestAtPath(ref dest, path, context, out context);
		Write(dest, context, obj, type, flags, progressTracker, member, 1f, null, null, null);
	}

	/// <summary>
	/// Uses reflection to write the specified object's fields and properties to the specified path in the specified destination.
	/// </summary>
	/// <param name="progressTracker">The ProgressTracker? object used to keep track of long-running serialization tasks, or null to not track progress.</param>
	public void ReflectiveWriteToPath(TDest dest, string path, object obj, ProgressTracker? progressTracker = null, MemberInfo? member = null)
	{
		if (dest == null)
		{
			throw new ArgumentNullException("dest");
		}
		if (path == null)
		{
			throw new ArgumentNullException("path");
		}
		if (obj == null)
		{
			throw new ArgumentNullException("obj");
		}
		ReflectiveWriteToPath(dest, path, obj, obj.GetType(), progressTracker, member);
	}

	/// <summary>
	/// Uses reflection to write the specified object's fields and properties to the specified path in the specified destination.
	/// </summary>
	/// <param name="progressTracker">The ProgressTracker? object used to keep track of long-running serialization tasks, or null to not track progress.</param>
	public void ReflectiveWriteToPath(TDest dest, string path, object obj, Type type, ProgressTracker? progressTracker = null, MemberInfo? member = null)
	{
		if (dest == null)
		{
			throw new ArgumentNullException("dest");
		}
		if (path == null)
		{
			throw new ArgumentNullException("path");
		}
		if (obj == null)
		{
			throw new ArgumentNullException("obj");
		}
		TWriteContext context = GetImplicitWriteContext(SerialState.CurrentOperation, dest);
		dest = MakeDestAtPath(ref dest, path, context, out context);
		ReflectiveWrite(dest, context, obj, GetSerializationReflectionInfo(type), progressTracker, member);
	}

	/// <summary>
	/// Returns whether there exists a value to be read at the specified path relative to the specified source.
	/// </summary>
	public bool HasPath(TSource source, string path)
	{
		TReadContext context = GetImplicitReadContext(SerialState.CurrentOperation, source);
		return SourceHasPath(source, path, context);
	}

	/// <summary>
	/// Reads an object of the specified type from the specified path in the specified source.
	/// </summary>
	/// <param name="flags">Bitwise-combined flags used to customize the deserialization of the object.</param>
	/// <param name="progressTracker">The ProgressTracker? object used to keep track of long-running deserialization tasks, or null to not track progress.</param>
	public object? ReadFromPath(TSource source, string path, Type type, ReadFlags flags = ReadFlags.None, ProgressTracker? progressTracker = null, MemberInfo? member = null)
	{
		if (source == null)
		{
			throw new ArgumentNullException("source");
		}
		if (path == null)
		{
			throw new ArgumentNullException("path");
		}
		TReadContext context = GetImplicitReadContext(SerialState.CurrentOperation, source);
		source = GetSourceAtPath(source, path, context, out context);
		return Read(source, context, type, flags, progressTracker, member, 1f, null, null, null, null, null);
	}

	/// <summary>
	/// Reads an object of the specified type from the specified path in the specified source.
	/// </summary>
	/// <param name="flags">Bitwise-combined flags used to customize the deserialization of the object.</param>
	/// <param name="progressTracker">The ProgressTracker? object used to keep track of long-running deserialization tasks, or null to not track progress.</param>
	public T ReadFromPath<T>(TSource source, string path, ReadFlags flags = ReadFlags.None, ProgressTracker? progressTracker = null, MemberInfo? member = null)
	{
		return (T)ReadFromPath(source, path, typeof(T), flags, progressTracker, member);
	}

	/// <summary>
	/// Reads an object of the specified type from the specified path in the specified source if it exists.
	/// </summary>
	/// <param name="flags">Bitwise-combined flags used to customize the deserialization of the object.</param>
	/// <param name="progressTracker">The ProgressTracker? object used to keep track of long-running deserialization tasks, or null to not track progress.</param>
	public bool TryReadFromPath(TSource source, string path, Type type, out object? value, ReadFlags flags = ReadFlags.None, ProgressTracker? progressTracker = null, MemberInfo? member = null)
	{
		if (source == null)
		{
			throw new ArgumentNullException("source");
		}
		if (path == null)
		{
			throw new ArgumentNullException("path");
		}
		TReadContext context = GetImplicitReadContext(SerialState.CurrentOperation, source);
		if (TryGetSourceAtPath(source, path, out TSource found, context, out TReadContext newContext))
		{
			value = Read(found, newContext, type, flags, progressTracker, member, 1f, null, null, null, null, null);
			return true;
		}
		value = null;
		return false;
	}

	/// <summary>
	/// Reads an object of the specified type from the specified path in the specified source if it exists.
	/// </summary>
	/// <param name="flags">Bitwise-combined flags used to customize the deserialization of the object.</param>
	/// <param name="progressTracker">The ProgressTracker? object used to keep track of long-running deserialization tasks, or null to not track progress.</param>
	public bool TryReadFromPath<T>(TSource source, string path, [MaybeNullWhen(false)] out T value, ReadFlags flags = ReadFlags.None, ProgressTracker? progressTracker = null, MemberInfo? member = null)
	{
		if (TryReadFromPath(source, path, typeof(T), out object obj, flags, progressTracker, member))
		{
			value = (T)obj;
			return true;
		}
		value = default;
		return false;
	}

	/// <summary>
	/// Reads an object of the specified type from the specified path in the specified source.
	/// </summary>
	/// <param name="defaultValue">The value to return if there is no value at the specified path.</param>
	/// <param name="flags">Bitwise-combined flags used to customize the deserialization of the object.</param>
	/// <param name="progressTracker">The ProgressTracker? object used to keep track of long-running deserialization tasks, or null to not track progress.</param>
	public object? ReadOptionalFromPath(TSource source, string path, Type type, object? defaultValue, ReadFlags flags = ReadFlags.None, ProgressTracker? progressTracker = null, MemberInfo? member = null)
	{
		if (source == null)
		{
			throw new ArgumentNullException("source");
		}
		if (path == null)
		{
			throw new ArgumentNullException("path");
		}
		if (TryReadFromPath(source, path, type, out object obj, flags, progressTracker, member))
		{
			return obj;
		}
		return defaultValue;
	}

	/// <summary>
	/// Reads an object of the specified type from the specified path in the specified source.
	/// </summary>
	/// <param name="defaultValue">The value to return if there is no value at the specified path.</param>
	/// <param name="flags">Bitwise-combined flags used to customize the deserialization of the object.</param>
	/// <param name="progressTracker">The ProgressTracker? object used to keep track of long-running deserialization tasks, or null to not track progress.</param>
	public T ReadOptionalFromPath<T>(TSource source, string path, T defaultValue, ReadFlags flags = ReadFlags.None, ProgressTracker? progressTracker = null, MemberInfo? member = null)
	{
		if (TryReadFromPath<T>(source, path, out var value, flags, progressTracker, member))
		{
			return value;
		}
		return defaultValue;
	}

	/// <summary>
	/// Reads an existing object's content from the specified path in the specified source.
	/// </summary>
	public void ReadContentFromPath(TSource source, string path, object target, ReadFlags flags = ReadFlags.None, ProgressTracker? progressTracker = null, MemberInfo? member = null)
	{
		if (source == null)
		{
			throw new ArgumentNullException("source");
		}
		if (target == null)
		{
			throw new ArgumentNullException("target");
		}
		if (path == null)
		{
			throw new ArgumentNullException("path");
		}
		ReadContentFromPath(source, path, target, target.GetType(), flags, progressTracker, member);
	}

	/// <summary>
	/// Reads an existing object's content from the specified path in the specified source.
	/// </summary>
	public void ReadContentFromPath(TSource source, string path, object target, Type type, ReadFlags flags = ReadFlags.None, ProgressTracker? progressTracker = null, MemberInfo? member = null)
	{
		if (source == null)
		{
			throw new ArgumentNullException("source");
		}
		if (target == null)
		{
			throw new ArgumentNullException("target");
		}
		if (path == null)
		{
			throw new ArgumentNullException("path");
		}
		TReadContext context = GetImplicitReadContext(SerialState.CurrentOperation, source);
		source = GetSourceAtPath(source, path, context, out context);
		ReadContent(source, context, target, type, flags, progressTracker, member, 1f, null, null, null);
	}

	/// <summary>
	/// Reads an existing object's content from the specified path in the specified source if it exists.
	/// </summary>
	public bool TryReadContentFromPath(TSource source, string path, object target, ReadFlags flags = ReadFlags.None, ProgressTracker? progressTracker = null, MemberInfo? member = null)
	{
		if (source == null)
		{
			throw new ArgumentNullException("source");
		}
		if (target == null)
		{
			throw new ArgumentNullException("target");
		}
		if (path == null)
		{
			throw new ArgumentNullException("path");
		}
		return TryReadContentFromPath(source, path, target, target.GetType(), flags, progressTracker, member);
	}

	/// <summary>
	/// Reads an existing object's content from the specified path in the specified source if it exists.
	/// </summary>
	public bool TryReadContentFromPath(TSource source, string path, object target, Type type, ReadFlags flags = ReadFlags.None, ProgressTracker? progressTracker = null, MemberInfo? member = null)
	{
		if (source == null)
		{
			throw new ArgumentNullException("source");
		}
		if (target == null)
		{
			throw new ArgumentNullException("target");
		}
		if (path == null)
		{
			throw new ArgumentNullException("path");
		}
		TReadContext context = GetImplicitReadContext(SerialState.CurrentOperation, source);
		if (TryGetSourceAtPath(source, path, out TSource found, context, out TReadContext newContext))
		{
			ReadContent(found, newContext, target, type, flags, progressTracker, member, 1f, null, null, null);
			return true;
		}
		return false;
	}

	/// <summary>
	/// Uses reflection to read an object's fields and properties from the specified path in the specified source.
	/// </summary>
	public void ReflectiveReadFromPath(TSource source, string path, object target, bool forceNoOption = false, ProgressTracker? progressTracker = null, MemberInfo? member = null)
	{
		if (source == null)
		{
			throw new ArgumentNullException("source");
		}
		if (target == null)
		{
			throw new ArgumentNullException("target");
		}
		if (path == null)
		{
			throw new ArgumentNullException("path");
		}
		ReflectiveReadFromPath(source, path, target, target.GetType(), forceNoOption, progressTracker, member);
	}

	/// <summary>
	/// Uses reflection to read an object's fields and properties from the specified path in the specified source.
	/// </summary>
	public void ReflectiveReadFromPath(TSource source, string path, object target, Type type, bool forceNoOption = false, ProgressTracker? progressTracker = null, MemberInfo? member = null)
	{
		if (source == null)
		{
			throw new ArgumentNullException("source");
		}
		if (target == null)
		{
			throw new ArgumentNullException("target");
		}
		if (path == null)
		{
			throw new ArgumentNullException("path");
		}
		TReadContext context = GetImplicitReadContext(SerialState.CurrentOperation, source);
		source = GetSourceAtPath(source, path, context, out context);
		ReflectiveRead(source, context, target, GetDeserializationReflectionInfo(type), forceNoOption, progressTracker, member);
	}

	/// <summary>
	/// Uses reflection to read an object's fields and properties from the specified path in the specified source if it exists.
	/// </summary>
	public bool TryReflectiveReadFromPath(TSource source, string path, object target, bool forceNoOption = false, ProgressTracker? progressTracker = null, MemberInfo? member = null)
	{
		if (source == null)
		{
			throw new ArgumentNullException("source");
		}
		if (target == null)
		{
			throw new ArgumentNullException("target");
		}
		if (path == null)
		{
			throw new ArgumentNullException("path");
		}
		return TryReflectiveReadFromPath(source, path, target, target.GetType(), forceNoOption, progressTracker, member);
	}

	/// <summary>
	/// Uses reflection to read an object's fields and properties from the specified path in the specified source if it exists.
	/// </summary>
	public bool TryReflectiveReadFromPath(TSource source, string path, object target, Type type, bool forceNoOption = false, ProgressTracker? progressTracker = null, MemberInfo? member = null)
	{
		if (source == null)
		{
			throw new ArgumentNullException("source");
		}
		if (target == null)
		{
			throw new ArgumentNullException("target");
		}
		if (path == null)
		{
			throw new ArgumentNullException("path");
		}
		TReadContext context = GetImplicitReadContext(SerialState.CurrentOperation, source);
		if (TryGetSourceAtPath(source, path, out TSource found, context, out TReadContext newContext))
		{
			ReflectiveRead(found, newContext, target, GetDeserializationReflectionInfo(type), forceNoOption, progressTracker, member);
			return true;
		}
		return false;
	}

	/// <summary>
	/// Returns a new GenericSerialWriter that writes to the specified path relative to the specified destination.
	/// </summary>
	public GenericSerialWriter GetGenericWriterForPath(TDest dest, string path)
	{
		if (dest == null)
		{
			throw new ArgumentNullException("dest");
		}
		TWriteContext context = GetImplicitWriteContext(SerialState.CurrentOperation, dest);
		dest = MakeDestAtPath(ref dest, path, context, out context);
		return new BaseSerializer<TSerializer, TSource, TDest, TDestSymlink, TIBaseSerializable, TIBaseSerializer, TIBaseDeserializer, TIBaseContentDeserializable, TIBaseContentDeserializer, TConstructorAttribute, TReadContext, TWriteContext>.GenericSerialWriterImpl(_self, dest, context);
	}

	/// <summary>
	/// Returns a new GenericSerialReader that reads from the specified path relative to the specified source.
	/// </summary>
	public GenericSerialReader GetGenericReaderForPath(TSource source, string path)
	{
		if (source == null)
		{
			throw new ArgumentNullException("source");
		}
		TReadContext context = GetImplicitReadContext(SerialState.CurrentOperation, source);
		source = GetSourceAtPath(source, path, context, out context);
		return new BaseSerializer<TSerializer, TSource, TDest, TDestSymlink, TIBaseSerializable, TIBaseSerializer, TIBaseDeserializer, TIBaseContentDeserializable, TIBaseContentDeserializer, TConstructorAttribute, TReadContext, TWriteContext>.GenericSerialReaderImpl(_self, source, context);
	}

	/// <summary>
	/// Returns a new GenericSerialReader that reads from the specified path relative to the specified source if it exists.
	/// </summary>
	public bool TryGetGenericReaderForPath(TSource source, string path, [MaybeNullWhen(false)] out GenericSerialReader reader)
	{
		if (source == null)
		{
			throw new ArgumentNullException("source");
		}
		TReadContext context = GetImplicitReadContext(SerialState.CurrentOperation, source);
		if (TryGetSourceAtPath(source, path, out TSource found, context, out TReadContext newContext))
		{
			reader = new BaseSerializer<TSerializer, TSource, TDest, TDestSymlink, TIBaseSerializable, TIBaseSerializer, TIBaseDeserializer, TIBaseContentDeserializable, TIBaseContentDeserializer, TConstructorAttribute, TReadContext, TWriteContext>.GenericSerialReaderImpl(_self, found, newContext);
			return true;
		}
		reader = null;
		return false;
	}
}
