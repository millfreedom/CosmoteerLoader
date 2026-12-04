using System.Reflection;

namespace Halfling.Serialization.Generic;

/// <summary>
/// Exposes a method that enables an object to serialize itself to a GenericSerialWriter.
/// </summary>
public interface IGenericSerializable
{
	/// <summary>
	/// Writes this object to the specified GenericSerialWriter.
	/// </summary>
	void WriteTo(GenericSerialWriter writer, ProgressTracker? progressTracker, MemberInfo? member);
}
