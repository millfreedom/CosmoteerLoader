using Halfling.ObjectBits;
using Halfling.Serialization.Base;

namespace Halfling.Serialization.ObjectBits;

/// <summary>
/// Exposes a method that enables an object to deserialize its content from an ObjectBits node.
/// </summary>
public interface IObjectBitsContentDeserializable : IBaseContentDeserializable<ObjectBitsSerializer, OBNode>
{
}
