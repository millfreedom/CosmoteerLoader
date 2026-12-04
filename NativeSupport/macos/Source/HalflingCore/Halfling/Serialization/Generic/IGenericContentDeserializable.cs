using System.Reflection;

namespace Halfling.Serialization.Generic;

/// <summary>
/// Exposes a method that enables an object to deserialize its content from a GenericSerialReader.
/// </summary>
public interface IGenericContentDeserializable
{
	/// <summary>
	/// Reads this object's content from the specified ObjectText node.
	/// </summary>
	void ReadContentFrom(GenericSerialReader reader, ProgressTracker? progressTracker, MemberInfo? member);
}
