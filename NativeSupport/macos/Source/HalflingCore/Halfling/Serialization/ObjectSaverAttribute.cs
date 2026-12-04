using System;
using System.Linq;
using System.Reflection;

namespace Halfling.Serialization;

/// <summary>
/// Marks the attributed field as one in which an IObjectSaver should be stored or retrieved.
/// The attributed field should be of type IObjectSaver.
/// </summary>
[AttributeUsage(AttributeTargets.Field)]
public class ObjectSaverAttribute : Attribute
{
	/// <summary>
	/// Returns the FieldInfo for a field marked with an ObjectSaver attribute from the specified type.
	/// </summary>
	public static FieldInfo? GetObjectSaverField(Type type)
	{
		if (type == null)
		{
			throw new ArgumentNullException("type");
		}
		return type.GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic).FirstOrDefault((FieldInfo field) => Attribute.IsDefined(field, typeof(ObjectSaverAttribute)));
	}

	/// <summary>
	/// Gets the object saver, if any, of the specified object.
	/// It is not an error if the specified object has no attributed object saver.
	/// </summary>
	public static IObjectSaver? GetObjectSaver(object obj, Type type)
	{
		if (obj == null)
		{
			throw new ArgumentNullException("obj");
		}
		return (IObjectSaver)(GetObjectSaverField(type)?.GetValue(obj));
	}

	/// <summary>
	/// Sets the object saver of the specified object if it supports an object saver.
	/// It is not an error if the specified object has no attributed object saver.
	/// </summary>
	public static void SetObjectSaver(object obj, Type type, IObjectSaver? saver)
	{
		if (obj == null)
		{
			throw new ArgumentNullException("obj");
		}
		GetObjectSaverField(type)?.SetValue(obj, saver);
	}
}
