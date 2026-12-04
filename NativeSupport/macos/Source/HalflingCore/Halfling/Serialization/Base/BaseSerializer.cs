using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;
using System.Runtime.CompilerServices;
using System.Threading;
using Halfling.Collections;
using Halfling.Events;
using Halfling.Logging;
using Halfling.Pooling;
using Halfling.Serialization.Generic;

namespace Halfling.Serialization.Base;

/// <summary>
/// A generic base class that provides foundation functionality for serialization of all formats.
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
public abstract class BaseSerializer<TSerializer, TSource, TDest, TDestSymlink, TIBaseSerializable, TIBaseSerializer, TIBaseDeserializer, TIBaseContentDeserializable, TIBaseContentDeserializer, TConstructorAttribute, TReadContext, TWriteContext> where TSerializer : BaseSerializer<TSerializer, TSource, TDest, TDestSymlink, TIBaseSerializable, TIBaseSerializer, TIBaseDeserializer, TIBaseContentDeserializable, TIBaseContentDeserializer, TConstructorAttribute, TReadContext, TWriteContext> where TIBaseSerializable : class, IBaseSerializable<TSerializer, TDest> where TIBaseSerializer : class, IBaseSerializer<TSerializer, TDest> where TIBaseDeserializer : class, IBaseDeserializer<TSerializer, TSource> where TIBaseContentDeserializable : class, IBaseContentDeserializable<TSerializer, TSource> where TIBaseContentDeserializer : class, IBaseContentDeserializer<TSerializer, TSource> where TConstructorAttribute : BaseConstructorAttribute where TReadContext : class where TWriteContext : class
{
	/// <summary>
	/// Stores the serialization properties for a particular type.
	/// </summary>
	protected class SerializationInfo
	{
		public readonly bool TrackMultipleReferences;

		public readonly bool DisableNullSerialization;

		public readonly FieldInfo? ObjectSaverField;

		public readonly SerializationMethod[] SerializationMethods;

		/// <summary>
		/// Creates a SerializationInfo for the specified type.
		/// </summary>
		public SerializationInfo(Type type, TSerializer serializer)
		{
			TrackMultipleReferences = BaseSerializer<TSerializer, TSource, TDest, TDestSymlink, TIBaseSerializable, TIBaseSerializer, TIBaseDeserializer, TIBaseContentDeserializable, TIBaseContentDeserializer, TConstructorAttribute, TReadContext, TWriteContext>.GetAttribute<TrackMultipleReferencesAttribute>((MemberInfo)type) != null;
			DisableNullSerialization = BaseSerializer<TSerializer, TSource, TDest, TDestSymlink, TIBaseSerializable, TIBaseSerializer, TIBaseDeserializer, TIBaseContentDeserializable, TIBaseContentDeserializer, TConstructorAttribute, TReadContext, TWriteContext>.GetAttribute<DisableNullSerializationAttribute>((MemberInfo)type) != null;
			ObjectSaverField = ObjectSaverAttribute.GetObjectSaverField(type);
			List<SerializationMethod> methods = new List<SerializationMethod>();
			TSerializer s = serializer;
			SerializationMethod sm;
			do
			{
				if (SpecificSerializerSerializationMethod.TryCreate(s, type, out sm))
				{
					methods.Add(sm);
					break;
				}
				if (GenericSerializerSerializationMethod.TryCreate(s, type, out sm))
				{
					methods.Add(sm);
					break;
				}
				s = s._base;
			}
			while (s != null);
			if (DerivedTypeSerializationMethod.TryCreate(type, out sm))
			{
				methods.Add(sm);
			}
			if (DeserializeAsSerializationMethod.TryCreate(type, out sm))
			{
				methods.Add(sm);
			}
			if (SpecificSelfSerializationMethod.TryCreate(type, out sm))
			{
				methods.Add(sm);
			}
			else if (GenericSelfSerializationMethod.TryCreate(type, out sm))
			{
				methods.Add(sm);
			}
			if (ReflectionSerializationMethod.TryCreate(serializer, type, out sm))
			{
				methods.Add(sm);
			}
			SerializationMethods = methods.ToArray();
		}
	}

	/// <summary>
	/// Stores data about how to serialize a type's fields and properties using reflection.
	/// </summary>
	protected class SerializationReflectionInfo
	{
		public readonly bool CanReflectiveWrite;

		public readonly FieldSerializationInfo[] ReflectiveSerialFields;

		public readonly PropertySerializationInfo[] ReflectiveSerialProperties;

		/// <summary>
		/// Creates a SerializationReflectionInfo for the specified type.
		/// </summary>
		public SerializationReflectionInfo(Type type)
		{
			ReflectiveSerializationAttribute sca = type.GetCustomAttribute<ReflectiveSerializationAttribute>();
			bool onlyExplicit = sca?.Explicit ?? false;
			List<Type> allTypes = BaseSerializer<TSerializer, TSource, TDest, TDestSymlink, TIBaseSerializable, TIBaseSerializer, TIBaseDeserializer, TIBaseContentDeserializable, TIBaseContentDeserializer, TConstructorAttribute, TReadContext, TWriteContext>.GetAllTypes(type, sca?.IncludeInterfaces ?? type.IsInterface);
			List<FieldSerializationInfo> reflectiveFields = new List<FieldSerializationInfo>();
			foreach (FieldInfo fi in allTypes.SelectMany((Type t) => t.GetFields(BindingFlags.DeclaredOnly | BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)))
			{
				SerializeAttribute attr = BaseSerializer<TSerializer, TSource, TDest, TDestSymlink, TIBaseSerializable, TIBaseSerializer, TIBaseDeserializer, TIBaseContentDeserializable, TIBaseContentDeserializer, TConstructorAttribute, TReadContext, TWriteContext>.GetAttribute<SerializeAttribute>((MemberInfo)fi);
				if (attr != null)
				{
					if (attr.Write)
					{
						reflectiveFields.Add(new FieldSerializationInfo(type, fi, attr));
					}
				}
				else if (!onlyExplicit && fi.IsPublic)
				{
					reflectiveFields.Add(new FieldSerializationInfo(type, fi, null));
				}
			}
			ReflectiveSerialFields = reflectiveFields.ToArray();
			List<PropertySerializationInfo> reflectiveProps = new List<PropertySerializationInfo>();
			foreach (PropertyInfo pi in allTypes.SelectMany((Type t) => t.GetProperties(BindingFlags.DeclaredOnly | BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)))
			{
				if (pi.GetIndexParameters().Length != 0)
				{
					continue;
				}
				SerializeAttribute attr2 = BaseSerializer<TSerializer, TSource, TDest, TDestSymlink, TIBaseSerializable, TIBaseSerializer, TIBaseDeserializer, TIBaseContentDeserializable, TIBaseContentDeserializer, TConstructorAttribute, TReadContext, TWriteContext>.GetAttribute<SerializeAttribute>((MemberInfo)pi);
				if (attr2 != null)
				{
					if (attr2.Write)
					{
						reflectiveProps.Add(new PropertySerializationInfo(type, pi, attr2));
					}
				}
				else if (!onlyExplicit && pi.CanRead && pi.CanWrite && pi.GetMethod.IsPublic && pi.SetMethod.IsPublic)
				{
					reflectiveProps.Add(new PropertySerializationInfo(type, pi, null));
				}
			}
			ReflectiveSerialProperties = reflectiveProps.ToArray();
			CanReflectiveWrite = sca != null || ReflectiveSerialFields.Length != 0 || ReflectiveSerialProperties.Length != 0;
		}
	}

	/// <summary>
	/// Stores serialization properties for a particular field.
	/// </summary>
	protected class FieldSerializationInfo
	{
		public readonly MemberInfo Member;

		public readonly bool InheritMember;

		public readonly Type FieldType;

		public readonly Func<object, object?> GetValue;

		public readonly WriteFlags WriteFlags;

		public readonly string Alias;

		public readonly float Weight;

		public readonly TIBaseSerializer? OverrideSpecificSerializer;

		public readonly IGenericSerializer? OverrideGenericSerializer;

		/// <summary>
		/// Creates a FieldSerializationInfo for the specified field.
		/// </summary>
		public FieldSerializationInfo(Type ownerType, FieldInfo fi, SerializeAttribute? attr)
		{
			Member = fi;
			InheritMember = attr?.InheritMember ?? false;
			FieldType = fi.FieldType;
			GetValue = BaseSerializer<TSerializer, TSource, TDest, TDestSymlink, TIBaseSerializable, TIBaseSerializer, TIBaseDeserializer, TIBaseContentDeserializable, TIBaseContentDeserializer, TConstructorAttribute, TReadContext, TWriteContext>.MakeGetValueFunc(ownerType, fi);
			WriteFlags = attr?.WriteFlags ?? WriteFlags.None;
			Alias = attr?.Alias ?? fi.Name;
			Weight = attr?.ProgressWeight ?? 1f;
			object overrideSerializer = ((attr?.OverrideSerializer != null) ? SerializerCache.Get(attr.OverrideSerializer) : null);
			OverrideSpecificSerializer = overrideSerializer as TIBaseSerializer;
			OverrideGenericSerializer = overrideSerializer as IGenericSerializer;
		}
	}

	/// <summary>
	/// Stores serialization properties for a particular property.
	/// </summary>
	protected class PropertySerializationInfo
	{
		public readonly MemberInfo Member;

		public readonly bool InheritMember;

		public readonly Type PropertyType;

		public readonly Func<object, object?>? GetValue;

		public readonly WriteFlags WriteFlags;

		public readonly string Alias;

		public readonly float Weight;

		public readonly TIBaseSerializer? OverrideSpecificSerializer;

		public readonly IGenericSerializer? OverrideGenericSerializer;

		/// <summary>
		/// Creates a new PropertySerializationInfo for the specified property.
		/// </summary>
		public PropertySerializationInfo(Type ownerType, PropertyInfo pi, SerializeAttribute? attr)
		{
			Member = pi;
			InheritMember = attr?.InheritMember ?? false;
			PropertyType = pi.PropertyType;
			GetValue = BaseSerializer<TSerializer, TSource, TDest, TDestSymlink, TIBaseSerializable, TIBaseSerializer, TIBaseDeserializer, TIBaseContentDeserializable, TIBaseContentDeserializer, TConstructorAttribute, TReadContext, TWriteContext>.MakeGetValueFunc(ownerType, pi);
			WriteFlags = attr?.WriteFlags ?? WriteFlags.None;
			Alias = attr?.Alias ?? pi.Name;
			Weight = attr?.ProgressWeight ?? 1f;
			object overrideSerializer = ((attr?.OverrideSerializer != null) ? SerializerCache.Get(attr.OverrideSerializer) : null);
			OverrideSpecificSerializer = overrideSerializer as TIBaseSerializer;
			OverrideGenericSerializer = overrideSerializer as IGenericSerializer;
		}
	}

	/// <summary>
	/// Stores the deserialization properties for a particular type.
	/// </summary>
	protected class DeserializationInfo
	{
		public readonly ConstructorInfo? DefaultConstructor;

		public readonly bool TrackMultipleReferences;

		public readonly bool DisableNullSerialization;

		public readonly FieldInfo? ObjectSaverField;

		public readonly DeserializationMethod[] DeserializationMethods;

		public readonly ContentDeserializationMethod[] ContentDeserializationMethods;

		/// <summary>
		/// Creates a DeserializationInfo for the specified type.
		/// </summary>
		public DeserializationInfo(Type type, TSerializer serializer)
		{
			TrackMultipleReferences = BaseSerializer<TSerializer, TSource, TDest, TDestSymlink, TIBaseSerializable, TIBaseSerializer, TIBaseDeserializer, TIBaseContentDeserializable, TIBaseContentDeserializer, TConstructorAttribute, TReadContext, TWriteContext>.GetAttribute<TrackMultipleReferencesAttribute>((MemberInfo)type) != null;
			DisableNullSerialization = BaseSerializer<TSerializer, TSource, TDest, TDestSymlink, TIBaseSerializable, TIBaseSerializer, TIBaseDeserializer, TIBaseContentDeserializable, TIBaseContentDeserializer, TConstructorAttribute, TReadContext, TWriteContext>.GetAttribute<DisableNullSerializationAttribute>((MemberInfo)type) != null;
			ObjectSaverField = ObjectSaverAttribute.GetObjectSaverField(type);
			ReflectiveSerializationAttribute sca = type.GetCustomAttribute<ReflectiveSerializationAttribute>();
			if (sca == null || sca.InvokeDefaultConstructor)
			{
				DefaultConstructor = type.GetConstructor(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, Type.EmptyTypes, null);
			}
			List<DeserializationMethod> methods = new List<DeserializationMethod>();
			TSerializer s = serializer;
			DeserializationMethod dm;
			do
			{
				if (SpecificDeserializerDeserializationMethod.TryCreate(s, type, out dm))
				{
					methods.Add(dm);
					break;
				}
				if (GenericDeserializerDeserializationMethod.TryCreate(s, type, out dm))
				{
					methods.Add(dm);
					break;
				}
				s = s._base;
			}
			while (s != null);
			if (DerivedTypeDeserializationMethod.TryCreate(type, out dm))
			{
				methods.Add(dm);
			}
			if (DeserializeAsDeserializationMethod.TryCreate(type, out dm))
			{
				methods.Add(dm);
			}
			if (SpecificConstructorDeserializationMethod.TryCreate(serializer, type, out dm))
			{
				methods.Add(dm);
			}
			else if (GenericConstructorDeserializationMethod.TryCreate(type, out dm))
			{
				methods.Add(dm);
			}
			DeserializationMethods = methods.ToArray();
			List<ContentDeserializationMethod> methods2 = new List<ContentDeserializationMethod>();
			TSerializer s2 = serializer;
			ContentDeserializationMethod cdm;
			do
			{
				if (SpecificDeserializerContentDeserializationMethod.TryCreate(s2, type, out cdm))
				{
					methods2.Add(cdm);
					break;
				}
				if (GenericDeserializerContentDeserializationMethod.TryCreate(s2, type, out cdm))
				{
					methods2.Add(cdm);
					break;
				}
				s2 = s2._base;
			}
			while (s2 != null);
			if (SpecificSelfContentDeserializationMethod.TryCreate(type, out cdm))
			{
				methods2.Add(cdm);
			}
			else if (GenericSelfContentDeserializationMethod.TryCreate(type, out cdm))
			{
				methods2.Add(cdm);
			}
			if (ReflectionContentDeserializationMethod.TryCreate(serializer, type, out cdm))
			{
				methods2.Add(cdm);
			}
			ContentDeserializationMethods = methods2.ToArray();
		}
	}

	/// <summary>
	/// Stores data about how to deserialize a type's fields and properties using reflection.
	/// </summary>
	protected class DeserializationReflectionInfo
	{
		public readonly bool CanReflectiveRead;

		public readonly FieldDeserializationInfo[] ReflectiveSerialFields;

		public readonly PropertyDeserializationInfo[] ReflectiveSerialProperties;

		/// <summary>
		/// Creates a new DeserializationReflectionInfo for the specified type.
		/// </summary>
		public DeserializationReflectionInfo(Type type)
		{
			ReflectiveSerializationAttribute sca = type.GetCustomAttribute<ReflectiveSerializationAttribute>();
			bool onlyExplicit = sca?.Explicit ?? false;
			List<Type> allTypes = BaseSerializer<TSerializer, TSource, TDest, TDestSymlink, TIBaseSerializable, TIBaseSerializer, TIBaseDeserializer, TIBaseContentDeserializable, TIBaseContentDeserializer, TConstructorAttribute, TReadContext, TWriteContext>.GetAllTypes(type, sca?.IncludeInterfaces ?? type.IsInterface);
			List<FieldDeserializationInfo> reflectiveFields = new List<FieldDeserializationInfo>();
			foreach (FieldInfo fi in allTypes.SelectMany((Type t) => t.GetFields(BindingFlags.DeclaredOnly | BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)))
			{
				SerializeAttribute attr = BaseSerializer<TSerializer, TSource, TDest, TDestSymlink, TIBaseSerializable, TIBaseSerializer, TIBaseDeserializer, TIBaseContentDeserializable, TIBaseContentDeserializer, TConstructorAttribute, TReadContext, TWriteContext>.GetAttribute<SerializeAttribute>((MemberInfo)fi);
				if (attr != null && attr.AppliesToSerializer(typeof(TSerializer)))
				{
					if (attr.Read)
					{
						reflectiveFields.Add(new FieldDeserializationInfo(type, fi, attr));
					}
				}
				else if (!onlyExplicit && fi.IsPublic)
				{
					reflectiveFields.Add(new FieldDeserializationInfo(type, fi, null));
				}
			}
			ReflectiveSerialFields = reflectiveFields.ToArray();
			List<PropertyDeserializationInfo> reflectiveProps = new List<PropertyDeserializationInfo>();
			foreach (PropertyInfo pi in allTypes.SelectMany((Type t) => t.GetProperties(BindingFlags.DeclaredOnly | BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)))
			{
				if (pi.GetIndexParameters().Length != 0)
				{
					continue;
				}
				SerializeAttribute attr2 = BaseSerializer<TSerializer, TSource, TDest, TDestSymlink, TIBaseSerializable, TIBaseSerializer, TIBaseDeserializer, TIBaseContentDeserializable, TIBaseContentDeserializer, TConstructorAttribute, TReadContext, TWriteContext>.GetAttribute<SerializeAttribute>((MemberInfo)pi);
				if (attr2 != null && attr2.AppliesToSerializer(typeof(TSerializer)))
				{
					if (attr2.Read)
					{
						reflectiveProps.Add(new PropertyDeserializationInfo(type, pi, attr2));
					}
				}
				else if (!onlyExplicit && pi.CanRead && pi.CanWrite && pi.GetMethod.IsPublic && pi.SetMethod.IsPublic)
				{
					reflectiveProps.Add(new PropertyDeserializationInfo(type, pi, null));
				}
			}
			ReflectiveSerialProperties = reflectiveProps.ToArray();
			CanReflectiveRead = sca != null || ReflectiveSerialFields.Length != 0 || ReflectiveSerialProperties.Length != 0;
		}
	}

	/// <summary>
	/// Stores deserialization properties for a particular field.
	/// </summary>
	protected class FieldDeserializationInfo
	{
		public readonly MemberInfo Member;

		public readonly bool InheritMember;

		public readonly Type FieldType;

		public readonly bool IsValueType;

		public readonly Func<object, object?> GetValue;

		public readonly Action<object, object?> SetValue;

		public readonly ReadFlags ReadFlags;

		public readonly List<string> Aliases;

		public readonly bool Optional;

		public readonly bool ReadContentOnly;

		public readonly object? DefaultValue;

		public readonly float Weight;

		public readonly TIBaseDeserializer? OverrideSpecificDeserializer;

		public readonly IGenericDeserializer? OverrideGenericDeserializer;

		public readonly TIBaseContentDeserializer? OverrideSpecificContentDeserializer;

		public readonly IGenericContentDeserializer? OverrideGenericContentDeserializer;

		/// <summary>
		/// Creates a new FieldDeserializationInfo for the specified field.
		/// </summary>
		public FieldDeserializationInfo(Type ownerType, FieldInfo fi, SerializeAttribute? attr)
		{
			Member = fi;
			InheritMember = attr?.InheritMember ?? false;
			FieldType = fi.FieldType;
			IsValueType = FieldType.IsValueType;
			GetValue = BaseSerializer<TSerializer, TSource, TDest, TDestSymlink, TIBaseSerializable, TIBaseSerializer, TIBaseDeserializer, TIBaseContentDeserializable, TIBaseContentDeserializer, TConstructorAttribute, TReadContext, TWriteContext>.MakeGetValueFunc(ownerType, fi);
			SetValue = BaseSerializer<TSerializer, TSource, TDest, TDestSymlink, TIBaseSerializable, TIBaseSerializer, TIBaseDeserializer, TIBaseContentDeserializable, TIBaseContentDeserializer, TConstructorAttribute, TReadContext, TWriteContext>.MakeSetValueAction(ownerType, fi);
			ReadFlags = attr?.ReadFlags ?? ReadFlags.None;
			Aliases = BaseSerializer<TSerializer, TSource, TDest, TDestSymlink, TIBaseSerializable, TIBaseSerializer, TIBaseDeserializer, TIBaseContentDeserializable, TIBaseContentDeserializer, TConstructorAttribute, TReadContext, TWriteContext>.GetAliasList(attr?.Alias, fi.Name, attr?.AlternateAliases);
			Optional = attr?.Optional ?? true;
			ReadContentOnly = attr?.ReadContentOnly ?? false;
			DefaultValue = attr?.DefaultValue;
			Weight = attr?.ProgressWeight ?? 1f;
			object overrideDeserializer = ((attr?.OverrideDeserializer != null) ? SerializerCache.Get(attr.OverrideDeserializer) : null);
			OverrideSpecificDeserializer = overrideDeserializer as TIBaseDeserializer;
			OverrideGenericDeserializer = overrideDeserializer as IGenericDeserializer;
			object overrideContentDeserializer = ((attr?.OverrideContentDeserializer != null) ? SerializerCache.Get(attr.OverrideContentDeserializer) : null);
			OverrideSpecificContentDeserializer = overrideContentDeserializer as TIBaseContentDeserializer;
			OverrideGenericContentDeserializer = overrideContentDeserializer as IGenericContentDeserializer;
		}
	}

	/// <summary>
	/// Stores deserialization properties for a particular property.
	/// </summary>
	protected class PropertyDeserializationInfo
	{
		public readonly MemberInfo Member;

		public readonly bool InheritMember;

		public readonly Type PropertyType;

		public readonly bool IsValueType;

		public readonly Func<object, object?>? GetValue;

		public readonly Action<object, object?>? SetValue;

		public readonly ReadFlags ReadFlags;

		public readonly List<string> Aliases;

		public readonly bool Optional;

		public readonly bool ReadContentOnly;

		public readonly object? DefaultValue;

		public readonly float Weight;

		public readonly TIBaseDeserializer? OverrideSpecificDeserializer;

		public readonly IGenericDeserializer? OverrideGenericDeserializer;

		public readonly TIBaseContentDeserializer? OverrideSpecificContentDeserializer;

		public readonly IGenericContentDeserializer? OverrideGenericContentDeserializer;

		/// <summary>
		/// Creates a new PropertyDeserializationInfo for the specified property.
		/// </summary>
		public PropertyDeserializationInfo(Type ownerType, PropertyInfo pi, SerializeAttribute? attr)
		{
			Member = pi;
			InheritMember = attr?.InheritMember ?? false;
			PropertyType = pi.PropertyType;
			IsValueType = PropertyType.IsValueType;
			GetValue = BaseSerializer<TSerializer, TSource, TDest, TDestSymlink, TIBaseSerializable, TIBaseSerializer, TIBaseDeserializer, TIBaseContentDeserializable, TIBaseContentDeserializer, TConstructorAttribute, TReadContext, TWriteContext>.MakeGetValueFunc(ownerType, pi);
			SetValue = BaseSerializer<TSerializer, TSource, TDest, TDestSymlink, TIBaseSerializable, TIBaseSerializer, TIBaseDeserializer, TIBaseContentDeserializable, TIBaseContentDeserializer, TConstructorAttribute, TReadContext, TWriteContext>.MakeSetValueAction(ownerType, pi);
			ReadFlags = attr?.ReadFlags ?? ReadFlags.None;
			Aliases = BaseSerializer<TSerializer, TSource, TDest, TDestSymlink, TIBaseSerializable, TIBaseSerializer, TIBaseDeserializer, TIBaseContentDeserializable, TIBaseContentDeserializer, TConstructorAttribute, TReadContext, TWriteContext>.GetAliasList(attr?.Alias, pi.Name, attr?.AlternateAliases);
			Optional = attr?.Optional ?? true;
			ReadContentOnly = attr?.ReadContentOnly ?? false;
			DefaultValue = attr?.DefaultValue;
			Weight = attr?.ProgressWeight ?? 1f;
			object overrideDeserializer = ((attr?.OverrideDeserializer != null) ? SerializerCache.Get(attr.OverrideDeserializer) : null);
			OverrideSpecificDeserializer = overrideDeserializer as TIBaseDeserializer;
			OverrideGenericDeserializer = overrideDeserializer as IGenericDeserializer;
			object overrideContentDeserializer = ((attr?.OverrideContentDeserializer != null) ? SerializerCache.Get(attr.OverrideContentDeserializer) : null);
			OverrideSpecificContentDeserializer = overrideContentDeserializer as TIBaseContentDeserializer;
			OverrideGenericContentDeserializer = overrideContentDeserializer as IGenericContentDeserializer;
		}
	}

	/// <summary>
	/// The base class for a particular method of serializing an object.
	/// </summary>
	protected abstract class SerializationMethod
	{
		/// <summary>
		/// Attempts to serialize the specified object to the specified destination.
		/// </summary>
		public abstract bool TrySerialize(TSerializer s, TDest dest, TWriteContext? context, object? obj, Type type, WriteFlags flags, ProgressTracker? progressTracker, MemberInfo? member);
	}

	/// <summary>
	/// Serializes an object using another object that can handle serialization to the specific format.
	/// </summary>
	private class SpecificSerializerSerializationMethod : SerializationMethod
	{
		private readonly TIBaseSerializer _serializer;

		private SpecificSerializerSerializationMethod(TIBaseSerializer serializer)
		{
			_serializer = serializer;
		}

		public static bool TryCreate(TSerializer s, Type type, [MaybeNullWhen(false)] out SerializationMethod sm)
		{
			TIBaseSerializer serializer = s.GetSpecificSerializer(type);
			if (serializer != null)
			{
				sm = new SpecificSerializerSerializationMethod(serializer);
				return true;
			}
			sm = null;
			return false;
		}

		public override bool TrySerialize(TSerializer s, TDest dest, TWriteContext? context, object? obj, Type type, WriteFlags flags, ProgressTracker? progressTracker, MemberInfo? member)
		{
			if ((flags & WriteFlags.SkipCustomSerializer) != 0)
			{
				return false;
			}
			_serializer.Write(s, dest, obj, type, progressTracker, member);
			return true;
		}
	}

	/// <summary>
	/// Serializes an object using another object that can handle serialization to a GenericSerialWriter.
	/// </summary>
	private class GenericSerializerSerializationMethod : SerializationMethod
	{
		private readonly IGenericSerializer _serializer;

		private GenericSerializerSerializationMethod(IGenericSerializer serializer)
		{
			_serializer = serializer;
		}

		public static bool TryCreate(TSerializer s, Type type, [MaybeNullWhen(false)] out SerializationMethod sm)
		{
			IGenericSerializer serializer = s.GetGenericSerializer(type);
			if (serializer != null)
			{
				sm = new GenericSerializerSerializationMethod(serializer);
				return true;
			}
			sm = null;
			return false;
		}

		public override bool TrySerialize(TSerializer s, TDest dest, TWriteContext? context, object? obj, Type type, WriteFlags flags, ProgressTracker? progressTracker, MemberInfo? member)
		{
			if ((flags & WriteFlags.SkipCustomSerializer) != 0)
			{
				return false;
			}
			_serializer.Write(s.CreateGenericSerialWriter(dest), obj, type, progressTracker, member);
			return true;
		}
	}

	/// <summary>
	/// Serializes an object by having it serialize itself to the specific data format.
	/// </summary>
	private class SpecificSelfSerializationMethod : SerializationMethod
	{
		private static readonly SpecificSelfSerializationMethod s_instance = new SpecificSelfSerializationMethod();

		private SpecificSelfSerializationMethod()
		{
		}

		public static bool TryCreate(Type type, [MaybeNullWhen(false)] out SerializationMethod sm)
		{
			if (typeof(TIBaseSerializable).IsAssignableFrom(type))
			{
				sm = s_instance;
				return true;
			}
			sm = null;
			return false;
		}

		public override bool TrySerialize(TSerializer s, TDest dest, TWriteContext? context, object? obj, Type type, WriteFlags flags, ProgressTracker? progressTracker, MemberInfo? member)
		{
			if ((flags & WriteFlags.SkipSelfSerializer) != 0)
			{
				return false;
			}
			((TIBaseSerializable)obj).WriteTo(s, dest, progressTracker, member);
			return true;
		}
	}

	/// <summary>
	/// Serializes an object by having it serialize itself to a GenericSerialWriter.
	/// </summary>
	private class GenericSelfSerializationMethod : SerializationMethod
	{
		private static readonly GenericSelfSerializationMethod s_instance = new GenericSelfSerializationMethod();

		private GenericSelfSerializationMethod()
		{
		}

		public static bool TryCreate(Type type, [MaybeNullWhen(false)] out SerializationMethod sm)
		{
			if (typeof(IGenericSerializable).IsAssignableFrom(type))
			{
				sm = s_instance;
				return true;
			}
			sm = null;
			return false;
		}

		public override bool TrySerialize(TSerializer s, TDest dest, TWriteContext? context, object? obj, Type type, WriteFlags flags, ProgressTracker? progressTracker, MemberInfo? member)
		{
			if ((flags & WriteFlags.SkipSelfSerializer) != 0 || obj == null)
			{
				return false;
			}
			((IGenericSerializable)obj).WriteTo(s.CreateGenericSerialWriter(dest), progressTracker, member);
			return true;
		}
	}

	/// <summary>
	/// Serializes an object as its "DeserializeAs" type.
	/// </summary>
	private class DeserializeAsSerializationMethod : SerializationMethod
	{
		private readonly Type _deserializeAsType;

		private DeserializeAsSerializationMethod(Type deserializeAsType)
		{
			_deserializeAsType = deserializeAsType;
		}

		public static bool TryCreate(Type type, [MaybeNullWhen(false)] out SerializationMethod sm)
		{
			DeserializeAsAttribute daa = type.GetCustomAttribute<DeserializeAsAttribute>(inherit: false);
			if (daa != null)
			{
				sm = new DeserializeAsSerializationMethod(daa.Type);
				return true;
			}
			sm = null;
			return false;
		}

		public override bool TrySerialize(TSerializer s, TDest dest, TWriteContext? context, object? obj, Type type, WriteFlags flags, ProgressTracker? progressTracker, MemberInfo? member)
		{
			if (_deserializeAsType.IsInstanceOfType(obj))
			{
				if (dest == null)
				{
					throw new ArgumentNullException("dest");
				}
				if (_deserializeAsType == null)
				{
					throw new ArgumentNullException("_deserializeAsType");
				}
				s.Write(dest, context, obj, _deserializeAsType, flags, progressTracker, member, 1f, null, null, null);
				return true;
			}
			return false;
		}
	}

	/// <summary>
	/// Serializes an object as its actual derived type.
	/// </summary>
	private class DerivedTypeSerializationMethod : SerializationMethod
	{
		private readonly string _typeFieldName;

		private readonly string _valueFieldName;

		private readonly Dictionary<Type, string> _namesByType;

		private DerivedTypeSerializationMethod(Type type, SerialBaseTypeAttribute attr)
		{
			_typeFieldName = attr.TypeFieldName;
			_valueFieldName = attr.ValueFieldName;
			Dictionary<string, Type> subclasses = BaseSerializer<TSerializer, TSource, TDest, TDestSymlink, TIBaseSerializable, TIBaseSerializer, TIBaseDeserializer, TIBaseContentDeserializable, TIBaseContentDeserializer, TConstructorAttribute, TReadContext, TWriteContext>.GetAllPolymorphicSubclasses(type, attr.Explicit, true);
			_namesByType = new Dictionary<Type, string>(subclasses.Count);
			foreach (var (name, t) in subclasses)
			{
				_namesByType.Add(t, name);
			}
		}

		public static bool TryCreate(Type type, [MaybeNullWhen(false)] out SerializationMethod sm)
		{
			SerialBaseTypeAttribute sbta = type.GetCustomAttribute<SerialBaseTypeAttribute>(inherit: false);
			if (sbta != null)
			{
				sm = new DerivedTypeSerializationMethod(type, sbta);
				return true;
			}
			sm = null;
			return false;
		}

		public override bool TrySerialize(TSerializer s, TDest dest, TWriteContext? context, object? obj, Type type, WriteFlags flags, ProgressTracker? progressTracker, MemberInfo? member)
		{
			if ((flags & WriteFlags.DisablePolymorphism) != 0 || obj == null)
			{
				return false;
			}
			if (!_namesByType.TryGetValue(obj.GetType(), out string typeName))
			{
				throw new SerializeException($"Type of type '{obj.GetType()}' is not a serializable subclass of '{type}'.");
			}
			GenericSerialWriter writer = s.CreateGenericSerialWriter(dest);
			writer.WriteToPath(_typeFieldName, typeName, WriteFlags.None, null, member);
			writer.WriteToPath(_valueFieldName, obj, flags | WriteFlags.DisablePolymorphism | WriteFlags.DontSetObjectSaver | WriteFlags.DontTrackMultipleReferences, progressTracker, member);
			return true;
		}
	}

	/// <summary>
	/// Serializes an object's fields and properties using reflection.
	/// </summary>
	private class ReflectionSerializationMethod : SerializationMethod
	{
		private readonly SerializationReflectionInfo _sri;

		private ReflectionSerializationMethod(SerializationReflectionInfo sri)
		{
			_sri = sri;
		}

		public static bool TryCreate(TSerializer s, Type type, [MaybeNullWhen(false)] out SerializationMethod sm)
		{
			SerializationReflectionInfo sri = s.GetSerializationReflectionInfo(type);
			if (sri.CanReflectiveWrite)
			{
				sm = new ReflectionSerializationMethod(sri);
				return true;
			}
			sm = null;
			return false;
		}

		public override bool TrySerialize(TSerializer s, TDest dest, TWriteContext? context, object? obj, Type type, WriteFlags flags, ProgressTracker? progressTracker, MemberInfo? member)
		{
			if ((flags & WriteFlags.SkipReflectionSerializer) != 0 || obj == null)
			{
				return false;
			}
			s.ReflectiveWrite(dest, context, obj, _sri, progressTracker, member);
			return true;
		}
	}

	/// <summary>
	/// The base class for a particular method of deserializing an object.
	/// </summary>
	protected abstract class DeserializationMethod
	{
		/// <summary>
		/// Attempts to deserialize an object of the specified type from the specified source.
		/// </summary>
		public abstract bool TryDeserialize(TSerializer s, TSource source, TReadContext? context, Type type, ReadFlags flags, ProgressTracker? progressTracker, MemberInfo? member, out object? obj);
	}

	/// <summary>
	/// Deserializes an object using another object that can handle deserialization from the specific format.
	/// </summary>
	private class SpecificDeserializerDeserializationMethod : DeserializationMethod
	{
		private readonly TIBaseDeserializer _deserializer;

		private SpecificDeserializerDeserializationMethod(TIBaseDeserializer deserializer)
		{
			_deserializer = deserializer;
		}

		public static bool TryCreate(TSerializer s, Type type, [MaybeNullWhen(false)] out DeserializationMethod dm)
		{
			TIBaseDeserializer deserializer = s.GetSpecificDeserializer(type);
			if (deserializer != null)
			{
				dm = new SpecificDeserializerDeserializationMethod(deserializer);
				return true;
			}
			dm = null;
			return false;
		}

		public override bool TryDeserialize(TSerializer s, TSource source, TReadContext? context, Type type, ReadFlags flags, ProgressTracker? progressTracker, MemberInfo? member, out object? obj)
		{
			if ((flags & ReadFlags.SkipCustomDeserializer) != 0)
			{
				obj = null;
				return false;
			}
			obj = _deserializer.Read(s, source, type, progressTracker, member);
			return true;
		}
	}

	/// <summary>
	/// Deserializes an object using another object that can handle deserialization from a GenericSerialReader.
	/// </summary>
	private class GenericDeserializerDeserializationMethod : DeserializationMethod
	{
		private readonly IGenericDeserializer _deserializer;

		private GenericDeserializerDeserializationMethod(IGenericDeserializer deserializer)
		{
			_deserializer = deserializer;
		}

		public static bool TryCreate(TSerializer s, Type type, [MaybeNullWhen(false)] out DeserializationMethod dm)
		{
			IGenericDeserializer deserializer = s.GetGenericDeserializer(type);
			if (deserializer != null)
			{
				dm = new GenericDeserializerDeserializationMethod(deserializer);
				return true;
			}
			dm = null;
			return false;
		}

		public override bool TryDeserialize(TSerializer s, TSource source, TReadContext? context, Type type, ReadFlags flags, ProgressTracker? progressTracker, MemberInfo? member, out object? obj)
		{
			if ((flags & ReadFlags.SkipCustomDeserializer) != 0)
			{
				obj = null;
				return false;
			}
			obj = _deserializer.Read(s.CreateGenericSerialReader(source), type, progressTracker, member);
			return true;
		}
	}

	/// <summary>
	/// Deserializes an object as one of its derived types.
	/// </summary>
	private class DerivedTypeDeserializationMethod : DeserializationMethod
	{
		private readonly string _typeFieldName;

		private readonly string _valueFieldName;

		private readonly Dictionary<string, Type> _typesByName;

		private DerivedTypeDeserializationMethod(Type type, SerialBaseTypeAttribute attr)
		{
			_typeFieldName = attr.TypeFieldName;
			_valueFieldName = attr.ValueFieldName;
			_typesByName = BaseSerializer<TSerializer, TSource, TDest, TDestSymlink, TIBaseSerializable, TIBaseSerializer, TIBaseDeserializer, TIBaseContentDeserializable, TIBaseContentDeserializer, TConstructorAttribute, TReadContext, TWriteContext>.GetAllPolymorphicSubclasses(type, attr.Explicit, false);
		}

		public static bool TryCreate(Type type, [MaybeNullWhen(false)] out DeserializationMethod dm)
		{
			SerialBaseTypeAttribute sbta = type.GetCustomAttribute<SerialBaseTypeAttribute>(inherit: false);
			if (sbta != null)
			{
				dm = new DerivedTypeDeserializationMethod(type, sbta);
				return true;
			}
			dm = null;
			return false;
		}

		public override bool TryDeserialize(TSerializer s, TSource source, TReadContext? context, Type type, ReadFlags flags, ProgressTracker? progressTracker, MemberInfo? member, out object? obj)
		{
			if ((flags & ReadFlags.DisablePolymorphism) != 0)
			{
				obj = null;
				return false;
			}
			TSource typeSource = s.GetSourceAtPath(source, _typeFieldName, context, out TReadContext typeSourceContext);
			if (typeSource == null)
			{
				throw new ArgumentNullException("typeSource");
			}
			string typeName = (string)s.Read(typeSource, typeSourceContext, typeof(string), ReadFlags.None, null, null, 1f, null, null, null, null, null);
			if (!_typesByName.TryGetValue(typeName, out Type derivedType))
			{
				throw new DeserializeException($"Type name '{typeName}' at path {s.GetSourceName(typeSource)} is not a deserializable subclass of '{type}'.");
			}
			TSource newSource = s.GetSourceAtPath(source, _valueFieldName, context, out TReadContext newContext);
			flags |= ReadFlags.DisablePolymorphism | ReadFlags.DontSetObjectSaver | ReadFlags.DontTrackMultipleReferences;
			obj = s.Read(newSource, newContext, derivedType, flags, progressTracker, member, 1f, null, null, null, null, null);
			return true;
		}
	}

	/// <summary>
	/// Deserializes an object by deserializing as a different derived type.
	/// </summary>
	private class DeserializeAsDeserializationMethod : DeserializationMethod
	{
		private readonly Type _deserializeAsType;

		private DeserializeAsDeserializationMethod(Type deserializeAsType)
		{
			_deserializeAsType = deserializeAsType;
		}

		public static bool TryCreate(Type type, [MaybeNullWhen(false)] out DeserializationMethod dm)
		{
			DeserializeAsAttribute daa = type.GetCustomAttribute<DeserializeAsAttribute>(inherit: false);
			if (daa != null)
			{
				dm = new DeserializeAsDeserializationMethod(daa.Type);
				return true;
			}
			dm = null;
			return false;
		}

		public override bool TryDeserialize(TSerializer s, TSource source, TReadContext? context, Type type, ReadFlags flags, ProgressTracker? progressTracker, MemberInfo? member, out object? obj)
		{
			if (source == null)
			{
				throw new ArgumentNullException("source");
			}
			if (_deserializeAsType == null)
			{
				throw new ArgumentNullException("_deserializeAsType");
			}
			obj = s.Read(source, context, _deserializeAsType, flags, progressTracker, member, 1f, null, null, null, null, null);
			return true;
		}
	}

	/// <summary>
	/// Deserializes an object using a constructor for the specific data format.
	/// </summary>
	private class SpecificConstructorDeserializationMethod : DeserializationMethod
	{
		private readonly MethodBase _method;

		private readonly ParameterInfo[] _params;

		private SpecificConstructorDeserializationMethod(TSerializer s, MethodBase method)
		{
			_method = method;
			_params = _method.GetParameters();
			ParameterInfo[] array = _params;
			foreach (ParameterInfo pi in array)
			{
				Type pt = pi.ParameterType;
				if (!s.AllowsConstructorParameterType(pt))
				{
					throw new DeserializeException($"Unrecognized parameter type '{pt}' in deserialization constructor/method '{_method.Name}' of type '{_method.DeclaringType}'.");
				}
			}
		}

		public static bool TryCreate(TSerializer s, Type type, [MaybeNullWhen(false)] out DeserializationMethod dm)
		{
			ConstructorInfo ci = type.GetConstructors(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic).FirstOrDefault((ConstructorInfo element) => Attribute.IsDefined(element, typeof(TConstructorAttribute)));
			if (ci != null)
			{
				dm = new SpecificConstructorDeserializationMethod(s, ci);
				return true;
			}
			MethodInfo mi = type.GetMethods(BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic).FirstOrDefault((MethodInfo element) => Attribute.IsDefined(element, typeof(TConstructorAttribute)));
			if (mi != null)
			{
				if (!type.IsAssignableFrom(mi.ReturnType))
				{
					throw new DeserializeException($"Static constructor method '{mi.Name}' returns a '{mi.ReturnType}' which is not assignable to expected type '{type}'.");
				}
				dm = new SpecificConstructorDeserializationMethod(s, mi);
				return true;
			}
			dm = null;
			return false;
		}

		public override bool TryDeserialize(TSerializer s, TSource source, TReadContext? context, Type type, ReadFlags flags, ProgressTracker? progressTracker, MemberInfo? member, out object? obj)
		{
			if ((flags & ReadFlags.SkipConstructorDeserializer) != 0)
			{
				obj = null;
				return false;
			}
			object[] args;
			using (TempArray<object>.AllocExact(_params.Length, out args))
			{
				for (int i = 0; i < _params.Length; i++)
				{
					ParameterInfo pi = _params[i];
					if (!s.TryGetConstructorArgument(pi.ParameterType, source, progressTracker, member, out args[i]))
					{
						throw new Exception("Internal error.");
					}
				}
				if (_method is ConstructorInfo ci)
				{
					try
					{
						obj = ci.Invoke(args);
					}
					catch (TargetInvocationException ex) when (ex.InnerException is DeserializeAsNullException)
					{
						obj = null;
					}
				}
				else
				{
					try
					{
						obj = _method.Invoke(null, args);
					}
					catch (TargetInvocationException ex2) when (ex2.InnerException is DeserializeAsNullException)
					{
						obj = null;
					}
				}
				return true;
			}
		}
	}

	/// <summary>
	/// Deserializes an object using a constructor that takes a GenericSerialReader.
	/// </summary>
	private class GenericConstructorDeserializationMethod : DeserializationMethod
	{
		private readonly MethodBase _method;

		private readonly ParameterInfo[] _params;

		private GenericConstructorDeserializationMethod(MethodBase method)
		{
			_method = method;
			_params = _method.GetParameters();
			ParameterInfo[] array = _params;
			foreach (ParameterInfo pi in array)
			{
				Type pt = pi.ParameterType;
				if (pt != typeof(GenericSerialReader) && pt != typeof(ProgressTracker) && pt != typeof(MemberInfo))
				{
					throw new DeserializeException($"Unrecognized parameter type '{pt}' in deserialization constructor '{_method.Name}' of type '{_method.DeclaringType}'.");
				}
			}
		}

		public static bool TryCreate(Type type, [MaybeNullWhen(false)] out DeserializationMethod dm)
		{
			ConstructorInfo ci = type.GetConstructors(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic).FirstOrDefault((ConstructorInfo element) => Attribute.IsDefined(element, typeof(GenericConstructorAttribute)));
			if (ci != null)
			{
				dm = new GenericConstructorDeserializationMethod(ci);
				return true;
			}
			MethodInfo mi = type.GetMethods(BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic).FirstOrDefault((MethodInfo element) => Attribute.IsDefined(element, typeof(GenericConstructorAttribute)));
			if (mi != null)
			{
				if (!type.IsAssignableFrom(mi.ReturnType))
				{
					throw new DeserializeException($"Static constructor method '{mi.Name}' returns a '{mi.ReturnType}' which is not assignable to expected type '{type}'.");
				}
				dm = new GenericConstructorDeserializationMethod(mi);
				return true;
			}
			dm = null;
			return false;
		}

		public override bool TryDeserialize(TSerializer s, TSource source, TReadContext? context, Type type, ReadFlags flags, ProgressTracker? progressTracker, MemberInfo? member, out object? obj)
		{
			if ((flags & ReadFlags.SkipConstructorDeserializer) != 0)
			{
				obj = null;
				return false;
			}
			object[] args;
			using (TempArray<object>.AllocExact(_params.Length, out args))
			{
				for (int i = 0; i < _params.Length; i++)
				{
					ParameterInfo pi = _params[i];
					if (pi.ParameterType == typeof(GenericSerialReader))
					{
						args[i] = s.CreateGenericSerialReader(source);
						continue;
					}
					if (pi.ParameterType == typeof(ProgressTracker))
					{
						args[i] = progressTracker;
						continue;
					}
					if (pi.ParameterType == typeof(MemberInfo))
					{
						args[i] = member;
						continue;
					}
					throw new Exception("Internal error.");
				}
				if (_method is ConstructorInfo ci)
				{
					try
					{
						obj = ci.Invoke(args);
					}
					catch (TargetInvocationException ex) when (ex.InnerException is DeserializeAsNullException)
					{
						obj = null;
					}
				}
				else
				{
					try
					{
						obj = _method.Invoke(null, args);
					}
					catch (TargetInvocationException ex2) when (ex2.InnerException is DeserializeAsNullException)
					{
						obj = null;
					}
				}
				return true;
			}
		}
	}

	/// <summary>
	/// The base class for a method of deserializing the contents of an existing object.
	/// </summary>
	protected abstract class ContentDeserializationMethod
	{
		/// <summary>
		/// Attempts to deserialize the specified object's content from the specified source.
		/// </summary>
		public abstract bool TryDeserializeContent(TSerializer s, TSource source, TReadContext? context, object obj, Type type, ReadFlags flags, ProgressTracker? progressTracker, MemberInfo? member);
	}

	/// <summary>
	/// Deserializes an object's content using another object that can handle deserialization from the specific format.
	/// </summary>
	private class SpecificDeserializerContentDeserializationMethod : ContentDeserializationMethod
	{
		private readonly TIBaseContentDeserializer _deserializer;

		private SpecificDeserializerContentDeserializationMethod(TIBaseContentDeserializer deserializer)
		{
			_deserializer = deserializer;
		}

		public static bool TryCreate(TSerializer s, Type type, [MaybeNullWhen(false)] out ContentDeserializationMethod cdm)
		{
			TIBaseContentDeserializer deserializer = s.GetSpecificContentDeserializer(type);
			if (deserializer != null)
			{
				cdm = new SpecificDeserializerContentDeserializationMethod(deserializer);
				return true;
			}
			cdm = null;
			return false;
		}

		public override bool TryDeserializeContent(TSerializer s, TSource source, TReadContext? context, object obj, Type type, ReadFlags flags, ProgressTracker? progressTracker, MemberInfo? member)
		{
			if ((flags & ReadFlags.SkipCustomContentDeserializer) != 0)
			{
				return false;
			}
			_deserializer.ReadContent(s, source, obj, type, progressTracker, member);
			return true;
		}
	}

	/// <summary>
	/// Deserializes an object's content using another object that can handle deserialization from a GenericSerialReader.
	/// </summary>
	private class GenericDeserializerContentDeserializationMethod : ContentDeserializationMethod
	{
		private readonly IGenericContentDeserializer _deserializer;

		private GenericDeserializerContentDeserializationMethod(IGenericContentDeserializer deserializer)
		{
			_deserializer = deserializer;
		}

		public static bool TryCreate(TSerializer s, Type type, [MaybeNullWhen(false)] out ContentDeserializationMethod cdm)
		{
			IGenericContentDeserializer deserializer = s.GetGenericContentDeserializer(type);
			if (deserializer != null)
			{
				cdm = new GenericDeserializerContentDeserializationMethod(deserializer);
				return true;
			}
			cdm = null;
			return false;
		}

		public override bool TryDeserializeContent(TSerializer s, TSource source, TReadContext? context, object obj, Type type, ReadFlags flags, ProgressTracker? progressTracker, MemberInfo? member)
		{
			if ((flags & ReadFlags.SkipCustomContentDeserializer) != 0)
			{
				return false;
			}
			_deserializer.ReadContent(s.CreateGenericSerialReader(source), obj, type, progressTracker, member);
			return true;
		}
	}

	/// <summary>
	/// Deserializes an object's content by having it deserialize its own content from the specified data format.
	/// </summary>
	private class SpecificSelfContentDeserializationMethod : ContentDeserializationMethod
	{
		private static readonly SpecificSelfContentDeserializationMethod s_instance = new SpecificSelfContentDeserializationMethod();

		private SpecificSelfContentDeserializationMethod()
		{
		}

		public static bool TryCreate(Type type, [MaybeNullWhen(false)] out ContentDeserializationMethod cdm)
		{
			if (typeof(TIBaseContentDeserializable).IsAssignableFrom(type))
			{
				cdm = s_instance;
				return true;
			}
			cdm = null;
			return false;
		}

		public override bool TryDeserializeContent(TSerializer s, TSource source, TReadContext? context, object obj, Type type, ReadFlags flags, ProgressTracker? progressTracker, MemberInfo? member)
		{
			if ((flags & ReadFlags.SkipSelfContentDeserializer) != 0)
			{
				return false;
			}
			((TIBaseContentDeserializable)obj).ReadContentFrom(s, source, progressTracker, member);
			return true;
		}
	}

	/// <summary>
	/// Deserializes an object's content by having it deserialize its own content from a GenericSerialReader.
	/// </summary>
	private class GenericSelfContentDeserializationMethod : ContentDeserializationMethod
	{
		private static readonly GenericSelfContentDeserializationMethod s_instance = new GenericSelfContentDeserializationMethod();

		private GenericSelfContentDeserializationMethod()
		{
		}

		public static bool TryCreate(Type type, [MaybeNullWhen(false)] out ContentDeserializationMethod cdm)
		{
			if (typeof(IGenericContentDeserializable).IsAssignableFrom(type))
			{
				cdm = s_instance;
				return true;
			}
			cdm = null;
			return false;
		}

		public override bool TryDeserializeContent(TSerializer s, TSource source, TReadContext? context, object obj, Type type, ReadFlags flags, ProgressTracker? progressTracker, MemberInfo? member)
		{
			if ((flags & ReadFlags.SkipSelfContentDeserializer) != 0)
			{
				return false;
			}
			((IGenericContentDeserializable)obj).ReadContentFrom(s.CreateGenericSerialReader(source), progressTracker, member);
			return true;
		}
	}

	/// <summary>
	/// Deserializes an object's fields and properties using reflection.
	/// </summary>
	private class ReflectionContentDeserializationMethod : ContentDeserializationMethod
	{
		private readonly DeserializationReflectionInfo _dri;

		private ReflectionContentDeserializationMethod(DeserializationReflectionInfo dri)
		{
			_dri = dri;
		}

		public static bool TryCreate(TSerializer s, Type type, [MaybeNullWhen(false)] out ContentDeserializationMethod cdm)
		{
			DeserializationReflectionInfo dri = s.GetDeserializationReflectionInfo(type);
			if (dri.CanReflectiveRead)
			{
				cdm = new ReflectionContentDeserializationMethod(dri);
				return true;
			}
			cdm = null;
			return false;
		}

		public override bool TryDeserializeContent(TSerializer s, TSource source, TReadContext? context, object obj, Type type, ReadFlags flags, ProgressTracker? progressTracker, MemberInfo? member)
		{
			if ((flags & ReadFlags.SkipReflectionDeserializer) != 0)
			{
				return false;
			}
			bool forceNoOption = (flags & ReadFlags.ForceNoOption) != 0;
			s.ReflectiveRead(source, context, obj, _dri, forceNoOption, progressTracker, member);
			return true;
		}
	}

	/// <summary>
	/// Implements GenericSerialWriter for this BaseSerializer.
	/// </summary>
	protected class GenericSerialWriterImpl : GenericSerialWriter
	{
		private readonly TSerializer _serializer;

		private readonly TDestSymlink _symlink;

		private readonly TWriteContext? _context;

		/// <summary>
		/// Gets an object that represents the current serialization destination location.
		/// This may change as data is serialized.
		/// </summary>
		public override object DestKey => _serializer.GetGenericDestKey(_serializer.GetDestFromSymlink(_symlink));

		/// <summary>
		/// Creates a new GenericSerialWriterImpl.
		/// </summary>
		public GenericSerialWriterImpl(TSerializer serializer, TDest dest, TWriteContext? context)
		{
			_serializer = serializer;
			_symlink = serializer.GetSymlinkForDest(dest);
			_context = context;
		}

		/// <summary>
		/// Creates a new GenericSerialWriterImpl.
		/// </summary>
		private GenericSerialWriterImpl(TSerializer serializer, TDestSymlink symlink, TWriteContext? context)
		{
			_serializer = serializer;
			_symlink = symlink;
			_context = context;
		}

		/// <summary>
		/// Writes the specified object of the specified type.
		/// </summary>
		/// <param name="flags">Bitwise-combined flags used to customize the serialization of the object.</param>
		/// <param name="progressTracker">The ProgressTracker? object used to keep track of long-running serialization tasks, or null to not track progress.</param>
		public override void Write(object? obj, Type type, WriteFlags flags = WriteFlags.None, ProgressTracker? progressTracker = null, MemberInfo? member = null)
		{
			TDest dest = _serializer.GetDestFromSymlink(_symlink);
			_serializer.Write(dest, _context, obj, type, flags, progressTracker, member, 1f, null, null, null);
		}

		/// <summary>
		/// Writes the specified object of the specified type to the specified path.
		/// </summary>
		/// <param name="flags">Bitwise-combined flags used to customize the serialization of the object.</param>
		/// <param name="progressTracker">The ProgressTracker? object used to keep track of long-running serialization tasks, or null to not track progress.</param>
		public override void WriteToPath(string path, object? obj, Type type, WriteFlags flags = WriteFlags.None, ProgressTracker? progressTracker = null, MemberInfo? member = null)
		{
			TDest baseDest = _serializer.GetDestFromSymlink(_symlink);
			TDest dest = _serializer.MakeDestAtPath(ref baseDest, path, _context, out TWriteContext newContext);
			_serializer.Write(dest, newContext, obj, type, flags, progressTracker, member, 1f, null, null, null);
		}

		/// <summary>
		/// Uses reflection to write the specified object's serializable fields and properties.
		/// </summary>
		public override void ReflectiveWrite(object obj, Type type, ProgressTracker? progressTracker = null, MemberInfo? member = null)
		{
			TDest dest = _serializer.GetDestFromSymlink(_symlink);
			_serializer.ReflectiveWrite(dest, _context, obj, _serializer.GetSerializationReflectionInfo(obj.GetType()), progressTracker, type);
		}

		/// <summary>
		/// Uses reflection to write the specified object's serializable fields and properties to the specified path.
		/// </summary>
		public override void ReflectiveWriteToPath(string path, object obj, Type type, ProgressTracker? progressTracker = null, MemberInfo? member = null)
		{
			TDest baseDest = _serializer.GetDestFromSymlink(_symlink);
			TDest dest = _serializer.MakeDestAtPath(ref baseDest, path, _context, out TWriteContext newContext);
			_serializer.ReflectiveWrite(dest, newContext, obj, _serializer.GetSerializationReflectionInfo(obj.GetType()), progressTracker, type);
		}

		/// <summary>
		/// Returns a new GenericSerialWriter that writes to the specified path relative to this writer's path.
		/// </summary>
		public override GenericSerialWriter GetWriterForPath(string relativePath)
		{
			TDest baseDest = _serializer.GetDestFromSymlink(_symlink);
			TDest dest = _serializer.MakeDestAtPath(ref baseDest, relativePath, _context, out TWriteContext newContext);
			return new GenericSerialWriterImpl(_serializer, dest, newContext);
		}

		/// <summary>
		/// Returns a new GenericSerialWriter that may use the specified custom serializers to serialize objects.
		/// </summary>
		public override GenericSerialWriter GetWriterWithCustomSerializers(params IGenericSerializer[] customSerializers)
		{
			if (customSerializers == null)
			{
				throw new ArgumentNullException("customSerializers");
			}
			TSerializer s = _serializer.CreateNewSerializer(_serializer);
			foreach (IGenericSerializer gs in customSerializers)
			{
				s.RegisterCustomSerializer(gs);
			}
			return new GenericSerialWriterImpl(s, _symlink, _context);
		}
	}

	/// <summary>
	/// Implements GenericSerialReader for this BaseSerializer.
	/// </summary>
	protected class GenericSerialReaderImpl : GenericSerialReader
	{
		private readonly TSerializer _serializer;

		private readonly TSource _source;

		private TReadContext? _context;

		/// <summary>
		/// Gets an object that can be used to track the current deserialization source location.
		/// This may change as the data is deserialized.
		/// </summary>
		public override object SourceKey => _serializer.GetGenericSourceKey(_source);

		/// <summary>
		/// Creates a new GenericSerialReaderImpl.
		/// </summary>
		public GenericSerialReaderImpl(TSerializer serializer, TSource source, TReadContext? context)
		{
			_serializer = serializer;
			_source = source;
			_context = context;
		}

		/// <summary>
		/// Returns whether there exists a value to be read at the specified path.
		/// </summary>
		public override bool HasPath(string path)
		{
			return _serializer.SourceHasPath(_source, path, _context);
		}

		/// <summary>
		/// Reads an object of the specified type.
		/// </summary>
		/// <param name="flags">Bitwise-combined flags used to customize the deserialization of the object.</param>
		/// <param name="progressTracker">The ProgressTracker? object used to keep track of long-running deserialization tasks, or null to not track progress.</param>
		public override object? Read(Type type, ReadFlags flags = ReadFlags.None, ProgressTracker? progressTracker = null, MemberInfo? member = null)
		{
			return _serializer.Read(_source, _context, type, flags, progressTracker, member, 1f, null, null, null, null, null);
		}

		/// <summary>
		/// Reads an object of the specified type from the specified path.
		/// </summary>
		/// <param name="flags">Bitwise-combined flags used to customize the deserialization of the object.</param>
		/// <param name="progressTracker">The ProgressTracker? object used to keep track of long-running deserialization tasks, or null to not track progress.</param>
		public override object? ReadFromPath(string path, Type type, ReadFlags flags = ReadFlags.None, ProgressTracker? progressTracker = null, MemberInfo? member = null)
		{
			TSource source = _serializer.GetSourceAtPath(_source, path, _context, out TReadContext newContext);
			return _serializer.Read(source, newContext, type, flags, progressTracker, member, 1f, null, null, null, null, null);
		}

		/// <summary>
		/// Reads an object of the specified type from the specified path if it exists.
		/// </summary>
		/// <param name="flags">Bitwise-combined flags used to customize the deserialization of the object.</param>
		/// <param name="progressTracker">The ProgressTracker? object used to keep track of long-running deserialization tasks, or null to not track progress.</param>
		public override bool TryReadFromPath(string path, Type type, out object? value, ReadFlags flags = ReadFlags.None, ProgressTracker? progressTracker = null, MemberInfo? member = null)
		{
			if (_serializer.TryGetSourceAtPath(_source, path, out TSource found, _context, out TReadContext newContext))
			{
				value = _serializer.Read(found, newContext, type, flags, progressTracker, member, 1f, null, null, null, null, null);
				return true;
			}
			value = null;
			return false;
		}

		/// <summary>
		/// Reads an existing object's content.
		/// </summary>
		/// <param name="progressTracker">The ProgressTracker? object used to keep track of long-running deserialization tasks, or null to not track progress.</param>
		public override void ReadContent(object target, Type type, ReadFlags flags = ReadFlags.None, ProgressTracker? progressTracker = null, MemberInfo? member = null)
		{
			_serializer.ReadContent(_source, _context, target, type, flags, progressTracker, member, 1f, null, null, null);
		}

		/// <summary>
		/// Reads an existing object's content from the specified path.
		/// </summary>
		/// <param name="progressTracker">The ProgressTracker? object used to keep track of long-running deserialization tasks, or null to not track progress.</param>
		public override void ReadContentFromPath(string path, object target, Type type, ReadFlags flags = ReadFlags.None, ProgressTracker? progressTracker = null, MemberInfo? member = null)
		{
			TSource source = _serializer.GetSourceAtPath(_source, path, _context, out TReadContext newContext);
			_serializer.ReadContent(source, newContext, target, type, flags, progressTracker, member, 1f, null, null, null);
		}

		/// <summary>
		/// Reads an existing object's content from the specified path if it exists.
		/// </summary>
		/// <param name="progressTracker">The ProgressTracker? object used to keep track of long-running deserialization tasks, or null to not track progress.</param>
		public override bool TryReadContentFromPath(string path, object target, Type type, ReadFlags flags = ReadFlags.None, ProgressTracker? progressTracker = null, MemberInfo? member = null)
		{
			if (_serializer.TryGetSourceAtPath(_source, path, out TSource found, _context, out TReadContext newContext))
			{
				_serializer.ReadContent(found, newContext, target, type, flags, progressTracker, member, 1f, null, null, null);
				return true;
			}
			return false;
		}

		/// <summary>
		/// Uses reflection to read an object's serializable fields and properties.
		/// </summary>
		/// <param name="forceNoOption">If true, an exception will still be thrown when data isn't found even for optional fields and properties.</param>
		/// <param name="progressTracker">The ProgressTracker? object used to keep track of long-running deserialization tasks, or null to not track progress.</param>
		public override void ReflectiveRead(object target, Type type, bool forceNoOption = false, ProgressTracker? progressTracker = null, MemberInfo? member = null)
		{
			_serializer.ReflectiveRead(_source, _context, target, _serializer.GetDeserializationReflectionInfo(target.GetType()), forceNoOption, progressTracker, type);
		}

		/// <summary>
		/// Uses reflection to read an object's serializable fields and properties from the specified path.
		/// </summary>
		/// <param name="forceNoOption">If true, an exception will still be thrown when data isn't found even for optional fields and properties.</param>
		/// <param name="progressTracker">The ProgressTracker? object used to keep track of long-running deserialization tasks, or null to not track progress.</param>
		public override void ReflectiveReadFromPath(string path, object target, Type type, bool forceNoOption = false, ProgressTracker? progressTracker = null, MemberInfo? member = null)
		{
			TSource source = _serializer.GetSourceAtPath(_source, path, _context, out TReadContext newContext);
			_serializer.ReflectiveRead(source, newContext, target, _serializer.GetDeserializationReflectionInfo(target.GetType()), forceNoOption, progressTracker, type);
		}

		/// <summary>
		/// Uses reflection to read an object's serializable fields and properties from the specified path if it exists.
		/// </summary>
		/// <param name="forceNoOption">If true, an exception will still be thrown when data isn't found even for optional fields and properties.</param>
		/// <param name="progressTracker">The ProgressTracker? object used to keep track of long-running deserialization tasks, or null to not track progress.</param>
		public override bool TryReflectiveReadFromPath(string path, object target, Type type, bool forceNoOption = false, ProgressTracker? progressTracker = null, MemberInfo? member = null)
		{
			if (_serializer.TryGetSourceAtPath(_source, path, out TSource found, _context, out TReadContext newContext))
			{
				_serializer.ReflectiveRead(found, newContext, target, _serializer.GetDeserializationReflectionInfo(target.GetType()), forceNoOption, progressTracker, type);
				return true;
			}
			return false;
		}

		/// <summary>
		/// Returns a new GenericSerialReader that reads from the specified path relative to this reader's path.
		/// </summary>
		public override GenericSerialReader GetReaderForPath(string relativePath)
		{
			TSource source = _serializer.GetSourceAtPath(_source, relativePath, _context, out TReadContext newContext);
			return new GenericSerialReaderImpl(_serializer, source, newContext);
		}

		/// <summary>
		/// Returns a new GenericSerialReader that reads from the specified path relative to this reader's path if it exists.
		/// </summary>
		public override bool TryGetReaderForPath(string relativePath, [MaybeNullWhen(false)] out GenericSerialReader reader)
		{
			if (_serializer.TryGetSourceAtPath(_source, relativePath, out TSource found, _context, out TReadContext newContext))
			{
				reader = new GenericSerialReaderImpl(_serializer, found, newContext);
				return true;
			}
			reader = null;
			return false;
		}

		/// <summary>
		/// Returns a new GenericSerialReader that may use the specified custom deserializers to deserialize objects.
		/// </summary>
		public override GenericSerialReader GetReaderWithCustomDeserializers(params IGenericDeserializer[] customDeserializers)
		{
			if (customDeserializers == null)
			{
				throw new ArgumentNullException("customDeserializers");
			}
			TSerializer s = _serializer.CreateNewSerializer(_serializer);
			foreach (IGenericDeserializer gd in customDeserializers)
			{
				s.RegisterCustomDeserializer(gd);
			}
			return new GenericSerialReaderImpl(s, _source, _context);
		}

		/// <summary>
		/// Returns a new GenericSerialReader that may use the specified custom content deserializers to deserialize objects.
		/// </summary>
		public override GenericSerialReader GetReaderWithCustomContentDeserializers(params IGenericContentDeserializer[] customContentDeserializers)
		{
			if (customContentDeserializers == null)
			{
				throw new ArgumentNullException("customContentDeserializers");
			}
			TSerializer s = _serializer.CreateNewSerializer(_serializer);
			foreach (IGenericContentDeserializer gcd in customContentDeserializers)
			{
				s.RegisterCustomContentDeserializer(gcd);
			}
			return new GenericSerialReaderImpl(s, _source, _context);
		}

		/// <summary>
		/// Creates and returns a new tracking context used to disambiguate tracked objects read from the same source.
		/// May return null if there is no relevant tracking context.
		/// </summary>
		public override ITrackingContext? CreateTrackingContext()
		{
			return _serializer.GetSourceTrackingContext(_source, ref _context);
		}
	}

	private const BindingFlags BINDING_FLAGS = BindingFlags.DeclaredOnly | BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;

	private protected TSerializer _self;

	private readonly List<Ordered<TIBaseSerializer, int>> _customSpecificSerializers = new List<Ordered<TIBaseSerializer, int>>();

	private readonly List<Ordered<IGenericSerializer, int>> _customGenericSerializers = new List<Ordered<IGenericSerializer, int>>();

	private readonly List<Ordered<TIBaseDeserializer, int>> _customSpecificDeserializers = new List<Ordered<TIBaseDeserializer, int>>();

	private readonly List<Ordered<IGenericDeserializer, int>> _customGenericDeserializers = new List<Ordered<IGenericDeserializer, int>>();

	private readonly List<Ordered<TIBaseContentDeserializer, int>> _customSpecificContentDeserializers = new List<Ordered<TIBaseContentDeserializer, int>>();

	private readonly List<Ordered<IGenericContentDeserializer, int>> _customGenericContentDeserializers = new List<Ordered<IGenericContentDeserializer, int>>();

	private readonly Dictionary<Type, SerializationInfo> _serializationInfos = new Dictionary<Type, SerializationInfo>();

	private readonly Dictionary<Type, SerializationReflectionInfo> _serializationReflectionInfos = new Dictionary<Type, SerializationReflectionInfo>();

	private readonly Dictionary<Type, DeserializationInfo> _deserializationInfos = new Dictionary<Type, DeserializationInfo>();

	private readonly Dictionary<Type, DeserializationReflectionInfo> _deserializationReflectionInfos = new Dictionary<Type, DeserializationReflectionInfo>();

	private readonly TSerializer? _base;

	private static readonly Dictionary<Assembly, IEnumerable<Type>> s_assemblyTypes = new Dictionary<Assembly, IEnumerable<Type>>();

	protected event EventHandler<EventArgs>? _customSerializerRegistered;

	protected event EventHandler<EventArgs>? _customDeserializerRegistered;

	/// <summary>
	/// Initializes a new BaseSerializer.
	/// </summary>
	/// <param name="registerDefaults">Whether the default custom serializers and deserializers should be automatically registered.</param>
	protected BaseSerializer(bool registerDefaults)
	{
		_self = (TSerializer)this;
		if (!registerDefaults)
		{
			return;
		}
		foreach (var (serializer, order) in DefaultSerializerAttribute.GetDefaultSerializers<TIBaseSerializer>())
		{
			RegisterCustomSerializer(serializer, order);
		}
		foreach (var (serializer2, order2) in DefaultSerializerAttribute.GetDefaultSerializers<IGenericSerializer>())
		{
			RegisterCustomSerializer(serializer2, order2);
		}
		foreach (var (serializer3, order3) in DefaultSerializerAttribute.GetDefaultSerializers<TIBaseDeserializer>())
		{
			RegisterCustomDeserializer(serializer3, order3);
		}
		foreach (var (serializer4, order4) in DefaultSerializerAttribute.GetDefaultSerializers<IGenericDeserializer>())
		{
			RegisterCustomDeserializer(serializer4, order4);
		}
		foreach (var (serializer5, order5) in DefaultSerializerAttribute.GetDefaultSerializers<TIBaseContentDeserializer>())
		{
			RegisterCustomContentDeserializer(serializer5, order5);
		}
		foreach (var (serializer6, order6) in DefaultSerializerAttribute.GetDefaultSerializers<IGenericContentDeserializer>())
		{
			RegisterCustomContentDeserializer(serializer6, order6);
		}
	}

	/// <summary>
	/// Initializes a new BaseSerializer.
	/// </summary>
	/// <param name="baseSerializer">The serializer from which this serializer will inherit registered custom serializers, deserializers, and content deserializers.</param>
	protected BaseSerializer(TSerializer? baseSerializer)
	{
		_self = (TSerializer)this;
		if (baseSerializer != null)
		{
			_base = baseSerializer;
			WeakEventHandler.Subscribe<TSerializer, EventArgs>(_base, "_customSerializerRegistered", delegate
			{
				_serializationInfos.Clear();
			}, allowNonPublic: true);
			WeakEventHandler.Subscribe<TSerializer, EventArgs>(_base, "_customDeserializerRegistered", delegate
			{
				_deserializationInfos.Clear();
			}, allowNonPublic: true);
		}
	}

	/// <summary>
	/// Writes the specified object to the specified destination.
	/// </summary>
	/// <param name="flags">Bitwise-combined flags used to customize the serialization of the object.</param>
	/// <param name="progressTracker">The ProgressTracker? object used to keep track of long-running serialization tasks, or null to not track progress.</param>
	public void Write(TDest dest, object? obj, WriteFlags flags = WriteFlags.None, ProgressTracker? progressTracker = null, MemberInfo? member = null)
	{
		if (dest == null)
		{
			throw new ArgumentNullException("dest");
		}
		if (obj == null)
		{
			throw new ArgumentNullException("obj");
		}
		Write(dest, null, obj, obj.GetType(), flags, progressTracker, member, 1f, null, null, null);
	}

	/// <summary>
	/// Writes the specified object of the specified type to the specified destination.
	/// </summary>
	/// <param name="flags">Bitwise-combined flags used to customize the serialization of the object.</param>
	/// <param name="progressTracker">The ProgressTracker? object used to keep track of long-running serialization tasks, or null to not track progress.</param>
	public void Write(TDest dest, object? obj, Type type, WriteFlags flags = WriteFlags.None, ProgressTracker? progressTracker = null, MemberInfo? member = null)
	{
		if (dest == null)
		{
			throw new ArgumentNullException("dest");
		}
		if (type == null)
		{
			throw new ArgumentNullException("type");
		}
		Write(dest, null, obj, type, flags, progressTracker, member, 1f, null, null, null);
	}

	/// <summary>
	/// Uses reflection to write the specified object's fields and properties to the specified destination.
	/// </summary>
	/// <param name="progressTracker">The ProgressTracker? object used to keep track of long-running serialization tasks, or null to not track progress.</param>
	public void ReflectiveWrite(TDest dest, object obj, ProgressTracker? progressTracker = null, MemberInfo? member = null)
	{
		if (dest == null)
		{
			throw new ArgumentNullException("dest");
		}
		if (obj == null)
		{
			throw new ArgumentNullException("obj");
		}
		ReflectiveWrite(dest, null, obj, GetSerializationReflectionInfo(obj.GetType()), progressTracker, member);
	}

	/// <summary>
	/// Uses reflection to write the specified object's fields and properties to the specified destination.
	/// </summary>
	/// <param name="progressTracker">The ProgressTracker? object used to keep track of long-running serialization tasks, or null to not track progress.</param>
	public void ReflectiveWrite(TDest dest, object obj, Type type, ProgressTracker? progressTracker = null, MemberInfo? member = null)
	{
		if (dest == null)
		{
			throw new ArgumentNullException("dest");
		}
		if (obj == null)
		{
			throw new ArgumentNullException("obj");
		}
		ReflectiveWrite(dest, null, obj, GetSerializationReflectionInfo(type), progressTracker, member);
	}

	/// <summary>
	/// Reads an object of the specified type from the specified source.
	/// </summary>
	/// <param name="flags">Bitwise-combined flags used to customize the deserialization of the object.</param>
	/// <param name="progressTracker">The ProgressTracker? object used to keep track of long-running deserialization tasks, or null to not track progress.</param>
	public object? Read(TSource source, Type type, ReadFlags flags = ReadFlags.None, ProgressTracker? progressTracker = null, MemberInfo? member = null)
	{
		if (source == null)
		{
			throw new ArgumentNullException("source");
		}
		if (type == null)
		{
			throw new ArgumentNullException("type");
		}
		return Read(source, null, type, flags, progressTracker, member, 1f, null, null, null, null, null);
	}

	/// <summary>
	/// Reads an object of the specified type from the specified source.
	/// </summary>
	/// <param name="flags">Bitwise-combined flags used to customize the deserialization of the object.</param>
	/// <param name="progressTracker">The ProgressTracker? object used to keep track of long-running deserialization tasks, or null to not track progress.</param>
	public T Read<T>(TSource source, ReadFlags flags = ReadFlags.None, ProgressTracker? progressTracker = null, MemberInfo? member = null)
	{
		return (T)Read(source, typeof(T), flags, progressTracker, member);
	}

	/// <summary>
	/// Reads an existing object's content from the specified source.
	/// </summary>
	public void ReadContent(TSource source, object target, ReadFlags flags = ReadFlags.None, ProgressTracker? progressTracker = null, MemberInfo? member = null)
	{
		if (source == null)
		{
			throw new ArgumentNullException("source");
		}
		if (target == null)
		{
			throw new ArgumentNullException("target");
		}
		ReadContent(source, null, target, target.GetType(), flags, progressTracker, member, 1f, null, null, null);
	}

	/// <summary>
	/// Reads an existing object's content from the specified source.
	/// </summary>
	public void ReadContent(TSource source, object target, Type type, ReadFlags flags = ReadFlags.None, ProgressTracker? progressTracker = null, MemberInfo? member = null)
	{
		if (source == null)
		{
			throw new ArgumentNullException("source");
		}
		if (target == null)
		{
			throw new ArgumentNullException("target");
		}
		ReadContent(source, null, target, type, flags, progressTracker, member, 1f, null, null, null);
	}

	/// <summary>
	/// Uses reflection to read an object's fields and properties from the specified source.
	/// </summary>
	public void ReflectiveRead(TSource source, object target, bool forceNoOption = false, ProgressTracker? progressTracker = null, MemberInfo? member = null)
	{
		if (source == null)
		{
			throw new ArgumentNullException("source");
		}
		if (target == null)
		{
			throw new ArgumentNullException("target");
		}
		ReflectiveRead(source, null, target, GetDeserializationReflectionInfo(target.GetType()), forceNoOption, progressTracker, member);
	}

	/// <summary>
	/// Uses reflection to read an object's fields and properties from the specified source.
	/// </summary>
	public void ReflectiveRead(TSource source, object target, Type type, bool forceNoOption = false, ProgressTracker? progressTracker = null, MemberInfo? member = null)
	{
		if (source == null)
		{
			throw new ArgumentNullException("source");
		}
		if (target == null)
		{
			throw new ArgumentNullException("target");
		}
		ReflectiveRead(source, null, target, GetDeserializationReflectionInfo(type), forceNoOption, progressTracker, member);
	}

	/// <summary>
	/// Registers a custom serializer that will be invoked instead of the normal serialization process.
	/// </summary>
	/// <param name="order">A number that determines the order in which custom serializers will be tried. Lower-ordered custom serializers will be tried first.</param>
	public void RegisterCustomSerializer(TIBaseSerializer s, int order = 0)
	{
		if (s == null)
		{
			throw new ArgumentNullException("s");
		}
		Ordered<TIBaseSerializer, int> o = new Ordered<TIBaseSerializer, int>(s, order);
		int index = _customSpecificSerializers.BinarySearch(o);
		if (index < 0)
		{
			index = ~index;
		}
		_customSpecificSerializers.Insert(index, o);
		_serializationInfos.Clear();
		_customSerializerRegistered?.Invoke(this, EventArgs.Empty);
	}

	/// <summary>
	/// Registers a custom serializer that will be invoked instead of the normal serialization process.
	/// </summary>
	/// <param name="order">A number that determines the order in which custom serializers will be tried. Lower-ordered custom serializers will be tried first.</param>
	public void RegisterCustomSerializer(IGenericSerializer s, int order = 0)
	{
		if (s == null)
		{
			throw new ArgumentNullException("s");
		}
		Ordered<IGenericSerializer, int> o = new Ordered<IGenericSerializer, int>(s, order);
		int index = _customGenericSerializers.BinarySearch(o);
		if (index < 0)
		{
			index = ~index;
		}
		_customGenericSerializers.Insert(index, o);
		_serializationInfos.Clear();
		_customSerializerRegistered?.Invoke(this, EventArgs.Empty);
	}

	/// <summary>
	/// Registers a custom deserializer that will be invoked instead of the normal deserialization process.
	/// </summary>
	/// <param name="order">A number that determines the order in which custom deserializers will be tried. Lower-ordered custom deserializers will be tried first.</param>
	public void RegisterCustomDeserializer(TIBaseDeserializer d, int order = 0)
	{
		if (d == null)
		{
			throw new ArgumentNullException("d");
		}
		Ordered<TIBaseDeserializer, int> o = new Ordered<TIBaseDeserializer, int>(d, order);
		int index = _customSpecificDeserializers.BinarySearch(o);
		if (index < 0)
		{
			index = ~index;
		}
		_customSpecificDeserializers.Insert(index, o);
		_deserializationInfos.Clear();
		_customDeserializerRegistered?.Invoke(this, EventArgs.Empty);
	}

	/// <summary>
	/// Registers a custom deserializer that will be invoked instead of the normal deserialization process.
	/// </summary>
	/// <param name="order">A number that determines the order in which custom deserializers will be tried. Lower-ordered custom deserializers will be tried first.</param>
	public void RegisterCustomDeserializer(IGenericDeserializer d, int order = 0)
	{
		if (d == null)
		{
			throw new ArgumentNullException("d");
		}
		Ordered<IGenericDeserializer, int> o = new Ordered<IGenericDeserializer, int>(d, order);
		int index = _customGenericDeserializers.BinarySearch(o);
		if (index < 0)
		{
			index = ~index;
		}
		_customGenericDeserializers.Insert(index, o);
		_deserializationInfos.Clear();
		_customDeserializerRegistered?.Invoke(this, EventArgs.Empty);
	}

	/// <summary>
	/// Registers a custom content deserializer that will be invoked instead of the normal content deserialization process.
	/// </summary>
	/// <param name="order">A number that determines the order in which custom content deserializers will be tried. Lower-ordered custom deserializers will be tried first.</param>
	public void RegisterCustomContentDeserializer(TIBaseContentDeserializer d, int order = 0)
	{
		Ordered<TIBaseContentDeserializer, int> o = new Ordered<TIBaseContentDeserializer, int>(d, order);
		int index = _customSpecificContentDeserializers.BinarySearch(o);
		if (index < 0)
		{
			index = ~index;
		}
		_customSpecificContentDeserializers.Insert(index, o);
		_deserializationInfos.Clear();
		_customDeserializerRegistered?.Invoke(this, EventArgs.Empty);
	}

	/// <summary>
	/// Registers a custom content deserializer that will be invoked instead of the normal content deserialization process.
	/// </summary>
	/// <param name="order">A number that determines the order in which custom content deserializers will be tried. Lower-ordered custom deserializers will be tried first.</param>
	public void RegisterCustomContentDeserializer(IGenericContentDeserializer d, int order = 0)
	{
		Ordered<IGenericContentDeserializer, int> o = new Ordered<IGenericContentDeserializer, int>(d, order);
		int index = _customGenericContentDeserializers.BinarySearch(o);
		if (index < 0)
		{
			index = ~index;
		}
		_customGenericContentDeserializers.Insert(index, o);
		_deserializationInfos.Clear();
		_customDeserializerRegistered?.Invoke(this, EventArgs.Empty);
	}

	/// <summary>
	/// Creates and returns a new GenericSerialWriter that writes to the specified destination.
	/// </summary>
	public GenericSerialWriter CreateGenericSerialWriter(TDest dest)
	{
		if (dest == null)
		{
			throw new ArgumentNullException("dest");
		}
		TWriteContext context = GetImplicitWriteContext(SerialState.CurrentOperation, dest);
		return new GenericSerialWriterImpl(_self, dest, context);
	}

	/// <summary>
	/// Creates and returns a new GenericSerialReader that reads from the specified source.
	/// </summary>
	public GenericSerialReader CreateGenericSerialReader(TSource source)
	{
		if (source == null)
		{
			throw new ArgumentNullException("source");
		}
		TReadContext context = GetImplicitReadContext(SerialState.CurrentOperation, source);
		return new GenericSerialReaderImpl(_self, source, context);
	}

	/// <summary>
	/// Writes the specified object to the specified destination object.
	/// </summary>
	protected void Write(TDest dest, TWriteContext? context, object? obj, Type type, WriteFlags flags, ProgressTracker? pt, MemberInfo? member, float weight, string? sliceName, TIBaseSerializer? overrideSpecificSerializer, IGenericSerializer? overrideGenericSerializer)
	{
		pt?.BeginSubOperation(1f, sliceName, weight);
		SerialState state = SerialState.BeginOperation();
		try
		{
			SerializationInfo si = GetSerializationInfo(type);
			if (!si.DisableNullSerialization && obj == null && TryPutNullToDest(ref dest))
			{
				return;
			}
			if (context != null)
			{
				SetImplicitWriteContext(state, dest, context);
			}
			else
			{
				context = GetImplicitWriteContext(state, dest);
			}
			if (obj != null && si.TrackMultipleReferences && (flags & WriteFlags.DontTrackMultipleReferences) == 0)
			{
				if (state.TryGetTrackedSource(obj, out object trackingKey))
				{
					PutTrackingKeyToDest(ref dest, trackingKey);
					return;
				}
				state.TrackSource(obj, GetDestTrackingKey(dest));
			}
			if ((flags & WriteFlags.DontSetObjectSaver) == 0 && si.ObjectSaverField != null)
			{
				IObjectSaver saver = CreateObjectSaverForDest(dest);
				if (saver != null)
				{
					si.ObjectSaverField.SetValue(obj, saver);
				}
			}
			bool success = false;
			if (overrideSpecificSerializer != null)
			{
				overrideSpecificSerializer.Write(_self, dest, obj, type, pt, member);
				success = true;
			}
			else if (overrideGenericSerializer != null)
			{
				overrideGenericSerializer.Write(CreateGenericSerialWriter(dest), obj, type, pt, member);
				success = true;
			}
			else
			{
				SerializationMethod[] serializationMethods = si.SerializationMethods;
				foreach (SerializationMethod sm in serializationMethods)
				{
					if (sm.TrySerialize(_self, dest, context, obj, type, flags, pt, member))
					{
						success = true;
						break;
					}
				}
			}
			if (!success)
			{
				throw new SerializeException("No serialization method found for object of type " + type.Name + ".");
			}
		}
		catch (Exception ex) when (!(ex is ThreadAbortException) && !(ex is SerializeException))
		{
			throw new SerializeException("Serialization to destination " + GetDestName(dest) + " failed.", ex);
		}
		finally
		{
			SerialState.EndOperation();
			pt?.EndSubOperation();
		}
	}

	/// <summary>
	/// Uses reflection to write an object's fields and properties to the specified destination object.
	/// </summary>
	protected void ReflectiveWrite(TDest dest, TWriteContext? context, object obj, SerializationReflectionInfo sri, ProgressTracker? pt, MemberInfo? member)
	{
		if (obj == null)
		{
			throw new ArgumentNullException("obj", "Cannot write null objects reflectively.");
		}
		try
		{
			pt?.BeginSubOperation(GetTotalWeights(sri.ReflectiveSerialFields) + GetTotalWeights(sri.ReflectiveSerialProperties));
			if (context == null)
			{
				context = GetImplicitWriteContext(SerialState.CurrentOperation, dest);
			}
			FieldSerializationInfo[] reflectiveSerialFields = sri.ReflectiveSerialFields;
			foreach (FieldSerializationInfo fsi in reflectiveSerialFields)
			{
				object value = fsi.GetValue(obj);
				Write(MakeDestAtPath(ref dest, fsi.Alias, context, out TWriteContext newContext), newContext, value, fsi.FieldType, fsi.WriteFlags, pt, fsi.InheritMember ? member : fsi.Member, fsi.Weight, fsi.Alias, fsi.OverrideSpecificSerializer, fsi.OverrideGenericSerializer);
			}
			PropertySerializationInfo[] reflectiveSerialProperties = sri.ReflectiveSerialProperties;
			foreach (PropertySerializationInfo psi in reflectiveSerialProperties)
			{
				if (psi.GetValue != null)
				{
					object value2 = psi.GetValue(obj);
					Write(MakeDestAtPath(ref dest, psi.Alias, context, out TWriteContext newContext2), newContext2, value2, psi.PropertyType, psi.WriteFlags, pt, psi.InheritMember ? member : psi.Member, psi.Weight, psi.Alias, psi.OverrideSpecificSerializer, psi.OverrideGenericSerializer);
				}
			}
		}
		catch (Exception ex) when (!(ex is ThreadAbortException) && !(ex is SerializeException))
		{
			throw new SerializeException("Writing reflectively to destination " + GetDestName(dest) + " failed.", ex);
		}
		finally
		{
			pt?.EndSubOperation();
		}
	}

	/// <summary>
	/// Reads an object of the specified type from the specified source object.
	/// </summary>
	protected object? Read(TSource source, TReadContext? context, Type type, ReadFlags flags, ProgressTracker? pt, MemberInfo? member, float weight, string? sliceName, TIBaseDeserializer? overrideSpecificDeserializer, IGenericDeserializer? overrideGenericDeserializer, TIBaseContentDeserializer? overrideSpecificContentDeserializer, IGenericContentDeserializer? overrideGenericContentDeserializer)
	{
		pt?.BeginSubOperation(1f, sliceName, weight);
		SerialState state = SerialState.BeginOperation();
		object trackingKey = null;
		ITrackingContext trackingContext = null;
		bool trackingKeyIsLockable = false;
		try
		{
			DeserializationInfo di = GetDeserializationInfo(type);
			if (!di.DisableNullSerialization && SourceIsNull(source))
			{
				if (type.IsValueType && Nullable.GetUnderlyingType(type) == null)
				{
					throw new DeserializeException($"Deserializing from null source {GetSourceName(source)} but the requested type '{type}' isn't nullable.");
				}
				return null;
			}
			if (context != null)
			{
				DereferenceSource(source, context, out source, out context);
				SetImplicitReadContext(state, source, context);
			}
			else
			{
				context = GetImplicitReadContext(state, source);
				DereferenceSource(source, context, out source, out TReadContext newContext);
				if (context != newContext)
				{
					SetImplicitReadContext(state, source, newContext);
				}
			}
			if (di.TrackMultipleReferences && (flags & ReadFlags.DontTrackMultipleReferences) == 0)
			{
				trackingKey = GetSourceTrackingKey(source, out trackingKeyIsLockable);
				if (trackingKeyIsLockable)
				{
					Monitor.Enter(trackingKey);
				}
				if (state.TryGetTrackedObject(trackingKey, type, out object trackedObject, context))
				{
					return trackedObject;
				}
				trackingContext = GetSourceTrackingContext(source, ref context);
			}
			bool success = false;
			object ret = null;
			if (overrideSpecificDeserializer != null)
			{
				ret = overrideSpecificDeserializer.Read(_self, source, type, pt, member);
				success = true;
			}
			else if (overrideGenericDeserializer != null)
			{
				ret = overrideGenericDeserializer.Read(CreateGenericSerialReader(source), type, pt, member);
				success = true;
			}
			else
			{
				DeserializationMethod[] deserializationMethods = di.DeserializationMethods;
				foreach (DeserializationMethod dm in deserializationMethods)
				{
					if (dm.TryDeserialize(_self, source, context, type, flags, pt, member, out ret))
					{
						success = true;
						break;
					}
				}
			}
			if (!success)
			{
				ret = ((!(di.DefaultConstructor != null)) ? RuntimeHelpers.GetUninitializedObject(type) : di.DefaultConstructor.Invoke(Array.Empty<object>()));
			}
			if (di.TrackMultipleReferences && ret != null && trackingKey != null)
			{
				state.TrackObject(trackingKey, ret, trackingContext);
			}
			if (!success)
			{
				if (overrideSpecificContentDeserializer != null)
				{
					overrideSpecificContentDeserializer.ReadContent(_self, source, ret, type, pt, member);
					success = true;
				}
				else if (overrideGenericContentDeserializer != null)
				{
					overrideGenericContentDeserializer.ReadContent(CreateGenericSerialReader(source), ret, type, pt, member);
					success = true;
				}
				else
				{
					ContentDeserializationMethod[] contentDeserializationMethods = di.ContentDeserializationMethods;
					foreach (ContentDeserializationMethod cdm in contentDeserializationMethods)
					{
						try
						{
							if (cdm.TryDeserializeContent(_self, source, context, ret, type, flags, pt, member))
							{
								success = true;
								break;
							}
						}
						catch (DeserializeAsNullException)
						{
							return null;
						}
						catch (TargetInvocationException ex2) when (ex2.InnerException is DeserializeAsNullException)
						{
							return null;
						}
					}
				}
			}
			if (!success)
			{
				throw new SerializeException("No deserialization method found for object of type " + type.Name + ".");
			}
			if ((flags & ReadFlags.DontSetObjectSaver) == 0 && di.ObjectSaverField != null)
			{
				IObjectSaver saver = CreateObjectSaverForSource(source);
				if (saver != null)
				{
					di.ObjectSaverField.SetValue(ret, saver);
				}
			}
			return ret;
		}
		catch (Exception ex3) when (!(ex3 is ThreadAbortException) && !(ex3 is DeserializeException))
		{
			throw new DeserializeException("Deserialization from source " + GetSourceName(source) + " failed.", ex3);
		}
		finally
		{
			if (trackingKeyIsLockable)
			{
				Monitor.Exit(trackingKey);
			}
			SerialState.EndOperation();
			pt?.EndSubOperation();
		}
	}

	/// <summary>
	/// Reads an existing object's content from the specified source object.
	/// </summary>
	protected void ReadContent(TSource source, TReadContext? context, object target, Type type, ReadFlags flags, ProgressTracker? pt, MemberInfo? member, float weight, string? sliceName, TIBaseContentDeserializer? overrideSpecificContentDeserializer, IGenericContentDeserializer? overrideGenericContentDeserializer)
	{
		pt?.BeginSubOperation(1f, sliceName, weight);
		SerialState state = SerialState.BeginOperation();
		try
		{
			DeserializationInfo di = GetDeserializationInfo(type);
			if (context != null)
			{
				DereferenceSource(source, context, out source, out context);
				SetImplicitReadContext(state, source, context);
			}
			else
			{
				context = GetImplicitReadContext(state, source);
				DereferenceSource(source, context, out source, out TReadContext newContext);
				if (context != newContext)
				{
					SetImplicitReadContext(state, source, newContext);
				}
			}
			bool success = false;
			if (overrideSpecificContentDeserializer != null)
			{
				overrideSpecificContentDeserializer.ReadContent(_self, source, target, type, pt, member);
				success = true;
			}
			else if (overrideGenericContentDeserializer != null)
			{
				overrideGenericContentDeserializer.ReadContent(CreateGenericSerialReader(source), target, type, pt, member);
				success = true;
			}
			else
			{
				ContentDeserializationMethod[] contentDeserializationMethods = di.ContentDeserializationMethods;
				foreach (ContentDeserializationMethod cdm in contentDeserializationMethods)
				{
					if (cdm.TryDeserializeContent(_self, source, context, target, type, flags, pt, member))
					{
						success = true;
						break;
					}
				}
			}
			if (!success)
			{
				throw new SerializeException("No content deserialization method found for object of type " + type.Name + ".");
			}
			if ((flags & ReadFlags.DontSetObjectSaver) == 0 && di.ObjectSaverField != null)
			{
				IObjectSaver saver = CreateObjectSaverForSource(source);
				if (saver != null)
				{
					di.ObjectSaverField.SetValue(target, saver);
				}
			}
		}
		catch (Exception ex) when (!(ex is ThreadAbortException) && !(ex is DeserializeException))
		{
			throw new DeserializeException("Deserialization from source " + GetSourceName(source) + " failed.", ex);
		}
		finally
		{
			SerialState.EndOperation();
			pt?.EndSubOperation();
		}
	}

	/// <summary>
	/// Uses reflection to read an object's fields and properties from the specified source object.
	/// </summary>
	protected void ReflectiveRead(TSource source, TReadContext? context, object target, DeserializationReflectionInfo dri, bool forceNoOption, ProgressTracker? pt, MemberInfo? member)
	{
		if (target == null)
		{
			throw new ArgumentNullException("target", "Cannot fill null objects.");
		}
		pt?.BeginSubOperation(GetTotalWeights(dri.ReflectiveSerialFields) + GetTotalWeights(dri.ReflectiveSerialProperties));
		try
		{
			if (context == null)
			{
				context = GetImplicitReadContext(SerialState.CurrentOperation, source);
			}
			DereferenceSource(source, context, out source, out context);
			FieldDeserializationInfo[] reflectiveSerialFields = dri.ReflectiveSerialFields;
			foreach (FieldDeserializationInfo fdi in reflectiveSerialFields)
			{
				TSource newSource2;
				TReadContext newContext2;
				if (fdi.ReadContentOnly)
				{
					object value = fdi.GetValue(target);
					if (value == null)
					{
						throw new DeserializeException("ReadContentOnly was set to true but the object's '" + fdi.Aliases[0] + "' field was null.");
					}
					if (TryGetSourceAtPaths(source, fdi.Aliases, out TSource newSource, context, out TReadContext newContext))
					{
						ReadContent(newSource, newContext, value, fdi.FieldType, fdi.ReadFlags, pt, fdi.InheritMember ? member : fdi.Member, fdi.Weight, fdi.Aliases[0], fdi.OverrideSpecificContentDeserializer, fdi.OverrideGenericContentDeserializer);
						if (fdi.IsValueType)
						{
							fdi.SetValue(target, value);
						}
					}
					else if (!fdi.Optional | forceNoOption)
					{
						throw new DeserializeException($"Unable to find source for non-optional field \"{fdi.Aliases[0]}\" in source {GetSourceName(source)}.");
					}
				}
				else if (TryGetSourceAtPaths(source, fdi.Aliases, out newSource2, context, out newContext2))
				{
					object val = Read(newSource2, newContext2, fdi.FieldType, fdi.ReadFlags, pt, fdi.InheritMember ? member : fdi.Member, fdi.Weight, fdi.Aliases[0], fdi.OverrideSpecificDeserializer, fdi.OverrideGenericDeserializer, fdi.OverrideSpecificContentDeserializer, fdi.OverrideGenericContentDeserializer);
					fdi.SetValue(target, val);
				}
				else
				{
					if (!fdi.Optional || forceNoOption)
					{
						throw new DeserializeException($"Unable to find source for non-optional field \"{fdi.Aliases[0]}\" in source {GetSourceName(source)}.");
					}
					if (fdi.DefaultValue != null)
					{
						fdi.SetValue(target, fdi.DefaultValue);
					}
				}
			}
			PropertyDeserializationInfo[] reflectiveSerialProperties = dri.ReflectiveSerialProperties;
			foreach (PropertyDeserializationInfo pdi in reflectiveSerialProperties)
			{
				if (pdi.ReadContentOnly && pdi.GetValue != null)
				{
					object value2 = pdi.GetValue(target);
					if (value2 == null)
					{
						throw new DeserializeException("ReadContentOnly was set to true but the object's '" + pdi.Aliases[0] + "' property was null.");
					}
					if (TryGetSourceAtPaths(source, pdi.Aliases, out TSource newSource3, context, out TReadContext newContext3))
					{
						ReadContent(newSource3, newContext3, value2, pdi.PropertyType, pdi.ReadFlags, pt, pdi.InheritMember ? member : pdi.Member, pdi.Weight, pdi.Aliases[0], pdi.OverrideSpecificContentDeserializer, pdi.OverrideGenericContentDeserializer);
						if (pdi.IsValueType)
						{
							if (pdi.SetValue == null)
							{
								throw new DeserializeException("ReadContentOnly was set to true on an object's '" + pdi.Aliases[0] + "' value-type property with no setter.");
							}
							pdi.SetValue(target, value2);
						}
					}
					else if (!pdi.Optional | forceNoOption)
					{
						throw new DeserializeException($"Unable to find source for non-optional property \"{pdi.Aliases[0]}\" in source {GetSourceName(source)}.");
					}
				}
				else
				{
					if (pdi.SetValue == null)
					{
						continue;
					}
					if (TryGetSourceAtPaths(source, pdi.Aliases, out TSource newSource4, context, out TReadContext newContext4))
					{
						object val2 = Read(newSource4, newContext4, pdi.PropertyType, pdi.ReadFlags, pt, pdi.InheritMember ? member : pdi.Member, pdi.Weight, pdi.Aliases[0], pdi.OverrideSpecificDeserializer, pdi.OverrideGenericDeserializer, pdi.OverrideSpecificContentDeserializer, pdi.OverrideGenericContentDeserializer);
						pdi.SetValue(target, val2);
						continue;
					}
					if (!pdi.Optional || forceNoOption)
					{
						throw new DeserializeException($"Unable to find source for non-optional property \"{pdi.Aliases[0]}\" in source \"{GetSourceName(source)}\".");
					}
					if (pdi.DefaultValue != null)
					{
						pdi.SetValue(target, pdi.DefaultValue);
					}
				}
			}
		}
		catch (Exception ex) when ((!(ex is ThreadAbortException) && !(ex is DeserializeException) && !(ex is DeserializeAsNullException)) || 1 == 0)
		{
			throw new DeserializeException("Reflecting from source " + GetSourceName(source) + " failed.", ex);
		}
		finally
		{
			pt?.EndSubOperation();
		}
	}

	/// <summary>
	/// Gets the SerializationInfo object for the specified type.
	/// </summary>
	protected SerializationInfo GetSerializationInfo(Type type)
	{
		lock (_serializationInfos)
		{
			if (!_serializationInfos.TryGetValue(type, out SerializationInfo si))
			{
				_serializationInfos.Add(type, si = new SerializationInfo(type, _self));
			}
			return si;
		}
	}

	/// <summary>
	/// Gets the SerializationReflectionInfo for the specified type.
	/// </summary>
	protected SerializationReflectionInfo GetSerializationReflectionInfo(Type type)
	{
		lock (_serializationReflectionInfos)
		{
			if (!_serializationReflectionInfos.TryGetValue(type, out SerializationReflectionInfo sri))
			{
				sri = ((_base == null) ? new SerializationReflectionInfo(type) : _base.GetSerializationReflectionInfo(type));
				_serializationReflectionInfos.Add(type, sri);
			}
			return sri;
		}
	}

	/// <summary>
	/// Gets the DeserializationInfo for the specified type.
	/// </summary>
	protected DeserializationInfo GetDeserializationInfo(Type type)
	{
		lock (_deserializationInfos)
		{
			if (!_deserializationInfos.TryGetValue(type, out DeserializationInfo di))
			{
				_deserializationInfos.Add(type, di = new DeserializationInfo(type, _self));
			}
			return di;
		}
	}

	/// <summary>
	/// Gets the DeserializationReflectionInfo for the specified type.
	/// </summary>
	protected DeserializationReflectionInfo GetDeserializationReflectionInfo(Type type)
	{
		lock (_deserializationReflectionInfos)
		{
			if (!_deserializationReflectionInfos.TryGetValue(type, out DeserializationReflectionInfo dri))
			{
				dri = ((_base == null) ? new DeserializationReflectionInfo(type) : _base.GetDeserializationReflectionInfo(type));
				_deserializationReflectionInfos.Add(type, dri);
			}
			return dri;
		}
	}

	/// <summary>
	/// Returns a function that can be used to efficiently retrieve the value of the specified field on an object of the specified type.
	/// </summary>
	private static Func<object, object?> MakeGetValueFunc(Type instanceType, FieldInfo field)
	{
		DynamicMethod method = new DynamicMethod("", typeof(object), new Type[1] { typeof(object) }, instanceType.Module, skipVisibility: true);
		ILGenerator il = method.GetILGenerator();
		il.Emit(OpCodes.Ldarg_0);
		if (instanceType.IsValueType)
		{
			il.Emit(OpCodes.Unbox, instanceType);
		}
		il.Emit(OpCodes.Ldfld, field);
		if (field.FieldType.IsValueType)
		{
			il.Emit(OpCodes.Box, field.FieldType);
		}
		il.Emit(OpCodes.Ret);
		return (Func<object, object>)method.CreateDelegate(typeof(Func<object, object>));
	}

	/// <summary>
	/// Returns a function that can be used to efficiently retrieve the value of the specified property on an object of the specified type.
	/// </summary>
	private static Func<object, object?>? MakeGetValueFunc(Type instanceType, PropertyInfo property)
	{
		if (!property.CanRead)
		{
			return null;
		}
		DynamicMethod method = new DynamicMethod("", typeof(object), new Type[1] { typeof(object) }, instanceType.Module, skipVisibility: true);
		ILGenerator il = method.GetILGenerator();
		il.Emit(OpCodes.Ldarg_0);
		if (instanceType.IsValueType)
		{
			il.Emit(OpCodes.Unbox, instanceType);
			il.Emit(OpCodes.Call, property.GetMethod);
		}
		else
		{
			il.Emit(OpCodes.Callvirt, property.GetMethod);
		}
		if (property.PropertyType.IsValueType)
		{
			il.Emit(OpCodes.Box, property.PropertyType);
		}
		il.Emit(OpCodes.Ret);
		return (Func<object, object>)method.CreateDelegate(typeof(Func<object, object>));
	}

	/// <summary>
	/// Returns a function that can be used to efficiently set the value of the specified field on an object of the specified type.
	/// </summary>
	private static Action<object, object?> MakeSetValueAction(Type instanceType, FieldInfo field)
	{
		DynamicMethod method = new DynamicMethod("", typeof(void), new Type[2]
		{
			typeof(object),
			typeof(object)
		}, instanceType.Module, skipVisibility: true);
		ILGenerator il = method.GetILGenerator();
		il.Emit(OpCodes.Ldarg_0);
		if (instanceType.IsValueType)
		{
			il.Emit(OpCodes.Unbox, instanceType);
		}
		il.Emit(OpCodes.Ldarg_1);
		if (field.FieldType.IsValueType)
		{
			il.Emit(OpCodes.Unbox_Any, field.FieldType);
		}
		il.Emit(OpCodes.Stfld, field);
		il.Emit(OpCodes.Ret);
		return (Action<object, object>)method.CreateDelegate(typeof(Action<object, object>));
	}

	/// <summary>
	/// Returns a function that can be used to efficiently set the value of the specified property on an object of the specified type.
	/// </summary>
	private static Action<object, object?>? MakeSetValueAction(Type instanceType, PropertyInfo property)
	{
		if (!property.CanWrite)
		{
			return null;
		}
		DynamicMethod method = new DynamicMethod("", typeof(void), new Type[2]
		{
			typeof(object),
			typeof(object)
		}, instanceType.Module, skipVisibility: true);
		ILGenerator il = method.GetILGenerator();
		il.Emit(OpCodes.Ldarg_0);
		if (instanceType.IsValueType)
		{
			il.Emit(OpCodes.Unbox, instanceType);
		}
		il.Emit(OpCodes.Ldarg_1);
		if (property.PropertyType.IsValueType)
		{
			il.Emit(OpCodes.Unbox_Any, property.PropertyType);
		}
		il.Emit(OpCodes.Tailcall);
		il.Emit(OpCodes.Callvirt, property.SetMethod);
		il.Emit(OpCodes.Ret);
		return (Action<object, object>)method.CreateDelegate(typeof(Action<object, object>));
	}

	/// <summary>
	/// Returns the desired type of attribute on the specified type/member that applies to this serializer, or null if none were found.
	/// </summary>
	private static TAttr? GetAttribute<TAttr>(MemberInfo mi) where TAttr : SerializerSpecificAttribute
	{
		return mi.GetCustomAttributes<TAttr>().FirstOrDefault((TAttr attr) => attr.AppliesToSerializer(typeof(TSerializer)));
	}

	/// <summary>
	/// Returns a list containing all of the possible aliases for a serial member.
	/// </summary>
	private static List<string> GetAliasList(string? mainAlias, string memberName, string[]? alternateAliases)
	{
		List<string> ret = new List<string>((1 + alternateAliases?.Length).GetValueOrDefault());
		ret.Add(mainAlias ?? memberName);
		if (alternateAliases != null)
		{
			ret.AddRange(alternateAliases);
		}
		return ret;
	}

	/// <summary>
	/// Returns a specific serializer than can serialize the specified type, or null if there is none.
	/// </summary>
	private TIBaseSerializer? GetSpecificSerializer(Type type)
	{
		if (!_customSpecificSerializers.TryFind((Ordered<TIBaseSerializer, int> s) => s.Value.CanWrite(type), out var found))
		{
			return null;
		}
		return found.Value;
	}

	/// <summary>
	/// Returns a serializer than can serialize the specified type, or null if there is none.
	/// </summary>
	private IGenericSerializer? GetGenericSerializer(Type type)
	{
		if (!_customGenericSerializers.TryFind((Ordered<IGenericSerializer, int> s) => s.Value.CanWrite(type), out Ordered<IGenericSerializer, int> found))
		{
			return null;
		}
		return found.Value;
	}

	/// <summary>
	/// Returns a specific deserializer than can deserialize the specified type, or null if there is none.
	/// </summary>
	private TIBaseDeserializer? GetSpecificDeserializer(Type type)
	{
		if (!_customSpecificDeserializers.TryFind((Ordered<TIBaseDeserializer, int> d) => d.Value.CanRead(type), out var found))
		{
			return null;
		}
		return found.Value;
	}

	/// <summary>
	/// Returns a generic deserializer than can deserialize the specified type, or null if there is none.
	/// </summary>
	private IGenericDeserializer? GetGenericDeserializer(Type type)
	{
		if (!_customGenericDeserializers.TryFind((Ordered<IGenericDeserializer, int> d) => d.Value.CanRead(type), out Ordered<IGenericDeserializer, int> found))
		{
			return null;
		}
		return found.Value;
	}

	/// <summary>
	/// Returns a specific content deserializer that can deserialize the specified type, or null if there is none.
	/// </summary>
	private TIBaseContentDeserializer? GetSpecificContentDeserializer(Type type)
	{
		if (!_customSpecificContentDeserializers.TryFind((Ordered<TIBaseContentDeserializer, int> d) => d.Value.CanReadContent(type), out var found))
		{
			return null;
		}
		return found.Value;
	}

	/// <summary>
	/// Returns a generic content deserializer that can deserialize the specified type, or null if there is none.
	/// </summary>
	private IGenericContentDeserializer? GetGenericContentDeserializer(Type type)
	{
		if (!_customGenericContentDeserializers.TryFind((Ordered<IGenericContentDeserializer, int> d) => d.Value.CanReadContent(type), out Ordered<IGenericContentDeserializer, int> found))
		{
			return null;
		}
		return found.Value;
	}

	/// <summary>
	/// Returns the total of the weights of the specified infos.
	/// </summary>
	private static float GetTotalWeights(IEnumerable<FieldSerializationInfo> infos)
	{
		return infos.Sum((FieldSerializationInfo fsi) => fsi.Weight);
	}

	/// <summary>
	/// Returns the total of the weights of the specified infos.
	/// </summary>
	private static float GetTotalWeights(IEnumerable<PropertySerializationInfo> infos)
	{
		return infos.Sum((PropertySerializationInfo psi) => psi.Weight);
	}

	/// <summary>
	/// Returns the total of the weights of the specified infos.
	/// </summary>
	private static float GetTotalWeights(IEnumerable<FieldDeserializationInfo> infos)
	{
		return infos.Sum((FieldDeserializationInfo fdi) => fdi.Weight);
	}

	/// <summary>
	/// Returns the total of the weights of the specified infos.
	/// </summary>
	private static float GetTotalWeights(IEnumerable<PropertyDeserializationInfo> infos)
	{
		return infos.Sum((PropertyDeserializationInfo pdi) => pdi.Weight);
	}

	/// <summary>
	/// Returns all the types in the type hierarchy of the specified type.
	/// </summary>
	private static List<Type> GetAllTypes(Type type, bool includeInterfaces)
	{
		List<Type> ret = new List<Type>();
		FindAllTypes(type, ret, includeInterfaces);
		return ret;
	}

	/// <summary>
	/// Fills the specified HashSet with all types in the type hierarchy of the specified type.
	/// </summary>
	private static void FindAllTypes(Type type, List<Type> allTypes, bool includeInterfaces)
	{
		if (allTypes.Contains(type))
		{
			return;
		}
		allTypes.Add(type);
		if (type.BaseType != null)
		{
			FindAllTypes(type.BaseType, allTypes, includeInterfaces);
		}
		if (includeInterfaces)
		{
			Type[] interfaces = type.GetInterfaces();
			foreach (Type interfaceType in interfaces)
			{
				FindAllTypes(interfaceType, allTypes, includeInterfaces);
			}
		}
	}

	/// <summary>
	/// Returns a list of all valid polymorphic subclasses (and their type names) of the specified type.
	/// </summary>
	private static Dictionary<string, Type> GetAllPolymorphicSubclasses(Type baseType, bool explicitOnly, bool oneNamePerClass)
	{
		try
		{
			Assembly baseAssembly = baseType.Assembly;
			string baseAssemblyName = baseAssembly.FullName;
			Dictionary<string, Type> ret = new Dictionary<string, Type>();
			Assembly[] assemblies = AppDomain.CurrentDomain.GetAssemblies();
			foreach (Assembly assembly in assemblies)
			{
				if (!(assembly != baseAssembly) || !assembly.GetReferencedAssemblies().All((AssemblyName a) => a.FullName != baseAssemblyName))
				{
					_GetDerivedTypesInAssembly(ref ret, assembly);
				}
			}
			return ret;
		}
		catch (FileLoadException ex)
		{
			Logger.Log("Filename: " + ex.FileName);
			throw;
		}
		void _AddTypesFromAttributes(ref Dictionary<string, Type> derivedTypes, Type type, List<SerialDerivedTypeAttribute?> attributes)
		{
			foreach (SerialDerivedTypeAttribute attribute in attributes)
			{
				string typeName = attribute?.TypeName ?? type.Name;
				Type constructedType = type;
				Type[] typeArguments = attribute?.GenericTypeArguments;
				if (typeArguments != null && typeArguments.Length > 0)
				{
					constructedType = _ConstructGenericType(type, typeArguments);
				}
				if (!derivedTypes.TryAdd(typeName, constructedType))
				{
					throw new InvalidOperationException($"There are multiple sub-types of '{baseType}' that map to type name '{typeName}'.");
				}
				if (oneNamePerClass && type == constructedType)
				{
					break;
				}
			}
		}
		static Type _ConstructGenericType(Type typeDefinition, Type[] arguments)
		{
			if (typeDefinition.IsGenericTypeDefinition)
			{
				return typeDefinition.MakeGenericType(arguments);
			}
			return typeDefinition;
		}
		void _GetDerivedTypesInAssembly(ref Dictionary<string, Type> derivedTypes, Assembly assembly2)
		{
			IEnumerable<Type> types;
			lock (s_assemblyTypes)
			{
				if (!s_assemblyTypes.TryGetValue(assembly2, out types))
				{
					s_assemblyTypes.Add(assembly2, types = assembly2.GetLoadableTypes());
				}
			}
			foreach (Type type in types)
			{
				if (_IsValidDerivedType(type))
				{
					List<SerialDerivedTypeAttribute> sdtaList = new List<SerialDerivedTypeAttribute>(type.GetCustomAttributes<SerialDerivedTypeAttribute>(inherit: false));
					if (sdtaList.Count == 0)
					{
						sdtaList.Add(null);
					}
					_AddTypesFromAttributes(ref derivedTypes, type, sdtaList);
				}
			}
		}
		bool _IsValidDerivedType(Type type)
		{
			if (type.IsAbstract || !baseType.IsAssignableFrom(type))
			{
				return false;
			}
			if (explicitOnly)
			{
				return Attribute.IsDefined(type, typeof(SerialDerivedTypeAttribute), inherit: false);
			}
			return true;
		}
	}

	/// <summary>
	/// Returns a string describing the specified source.
	/// </summary>
	protected abstract string GetSourceName(TSource source);

	/// <summary>
	/// Returns a string describing the specified destination.
	/// </summary>
	protected abstract string GetDestName(TDest dest);

	/// <summary>
	/// Returns whether the specified source object has data available at the specified path.
	/// </summary>
	protected abstract bool SourceHasPath(TSource source, string path, TReadContext? context);

	/// <summary>
	/// Returns whether the specified source object has any data available at any of the specified paths.
	/// </summary>
	protected abstract bool SourceHasPaths(TSource source, List<string> paths, TReadContext? context);

	/// <summary>
	/// Returns the source object at the path relative to the specified source object.
	/// </summary>
	protected abstract TSource GetSourceAtPath(TSource source, string path, TReadContext? context, out TReadContext? newContext);

	/// <summary>
	/// Returns the source object at the first path that exists relative to the specified source object.
	/// </summary>
	protected abstract TSource GetSourceAtPaths(TSource source, List<string> paths, TReadContext? context, out TReadContext? newContext);

	/// <summary>
	/// Attempts to get the source object at the path relative to the specified source object.
	/// </summary>
	protected abstract bool TryGetSourceAtPath(TSource source, string path, [MaybeNullWhen(false)] out TSource found, TReadContext? context, out TReadContext? newContext);

	/// <summary>
	/// Attempts to get the source object at the first path that exists relative to the specified source object.
	/// </summary>
	protected abstract bool TryGetSourceAtPaths(TSource source, List<string> paths, [MaybeNullWhen(false)] out TSource found, TReadContext? context, out TReadContext? newContext);

	/// <summary>
	/// Creates and returns a new destination object at the specified path relative to the specified destination object.
	/// The specified destination object may be modified while creating the path.
	/// </summary>
	protected abstract TDest MakeDestAtPath(ref TDest dest, string path, TWriteContext? context, out TWriteContext? newContext);

	/// <summary>
	/// Returns whether the specified source is "null" and should cause a null value to be deserialized.
	/// </summary>
	protected abstract bool SourceIsNull(TSource source);

	/// <summary>
	/// Puts "null" in the specified destination, or returns false if the destination doesn't support "null".
	/// </summary>
	protected abstract bool TryPutNullToDest(ref TDest dest);

	/// <summary>
	/// Returns a tracking key used to remember objects read from the specified source.
	/// </summary>
	protected abstract object GetSourceTrackingKey(TSource source, out bool keyIsLockable);

	/// <summary>
	/// Returns a tracking context used to disambiguate multiple tracked objects with the same source but different contexts.
	/// </summary>
	/// <param name="context">The current context. May be modified.</param>
	protected abstract ITrackingContext? GetSourceTrackingContext(TSource source, ref TReadContext? context);

	/// <summary>
	/// Returns a tracking key used to remember objects written to the specified source.
	/// </summary>
	protected abstract object GetDestTrackingKey(TDest dest);

	/// <summary>
	/// Writes the specified tracking key to the specified destination.
	/// </summary>
	protected abstract void PutTrackingKeyToDest(ref TDest dest, object trackingKey);

	/// <summary>
	/// Returns an object that will be reported as the current deserialization source location.
	/// </summary>
	protected abstract object GetGenericSourceKey(TSource source);

	/// <summary>
	/// Returns an object that will be reported as the current serialization destination location.
	/// </summary>
	protected abstract object GetGenericDestKey(TDest dest);

	/// <summary>
	/// Returns a symlink that refers to the specified destination and will remain working even if the destination object itself is recreated.
	/// </summary>
	protected abstract TDestSymlink GetSymlinkForDest(TDest dest);

	/// <summary>
	/// Returns the destination object that corresponds with the specified destination symlink.
	/// </summary>
	protected abstract TDest GetDestFromSymlink(TDestSymlink symlink);

	/// <summary>
	/// If the specified source object is a reference to another source, outputs the final non-reference source object.
	/// </summary>
	/// <returns>Whether the source was dereferenced.</returns>
	protected abstract void DereferenceSource(TSource source, TReadContext? context, out TSource newSource, out TReadContext? newContext);

	/// <summary>
	/// Returns the current implicit write context, if any.
	/// </summary>
	protected virtual TWriteContext? GetImplicitWriteContext(SerialState? state, TDest dest)
	{
		return null;
	}

	/// <summary>
	/// Sets the current implicit write context, if any.
	/// </summary>
	protected virtual void SetImplicitWriteContext(SerialState state, TDest dest, TWriteContext? context)
	{
	}

	/// <summary>
	/// Returns the current implicit read context, if any.
	/// </summary>
	protected virtual TReadContext? GetImplicitReadContext(SerialState? state, TSource source)
	{
		return null;
	}

	/// <summary>
	/// Sets the current implicit read context, if any.
	/// </summary>
	protected virtual void SetImplicitReadContext(SerialState state, TSource source, TReadContext? context)
	{
	}

	/// <summary>
	/// Creates an IObjectSaver for the specified source object.
	/// Returns null if object savers for the specified source aren't supported.
	/// </summary>
	protected abstract IObjectSaver? CreateObjectSaverForSource(TSource source);

	/// <summary>
	/// Creates an IObjectSaver for the specified destination object.
	/// Returns null if object savers for the specified destination aren't supported.
	/// </summary>
	protected abstract IObjectSaver? CreateObjectSaverForDest(TDest dest);

	/// <summary>
	/// Returns a newly-created serializer object.
	/// </summary>
	protected abstract TSerializer CreateNewSerializer(bool registerDefaults);

	/// <summary>
	/// Returns a newly-created serializer object.
	/// </summary>
	protected abstract TSerializer CreateNewSerializer(TSerializer baseSerializer);

	/// <summary>
	/// Returns whether a deserialization constructor can accept the specified parameter type.
	/// </summary>
	protected virtual bool AllowsConstructorParameterType(Type argType)
	{
		if (!(argType == typeof(TSerializer)) && !(argType == typeof(TSource)) && !(argType == typeof(ProgressTracker)))
		{
			return argType == typeof(MemberInfo);
		}
		return true;
	}

	/// <summary>
	/// Returns an object that should be passed to a deserialization constructor's argument of a particular type.
	/// </summary>
	protected virtual bool TryGetConstructorArgument(Type argType, TSource source, ProgressTracker? pt, MemberInfo? member, out object? arg)
	{
		if (argType == typeof(TSerializer))
		{
			arg = _self;
			return true;
		}
		if (argType == typeof(TSource))
		{
			arg = source;
			return true;
		}
		if (argType == typeof(ProgressTracker))
		{
			arg = pt;
			return true;
		}
		if (argType == typeof(MemberInfo))
		{
			arg = member;
			return true;
		}
		arg = null;
		return false;
	}
}
