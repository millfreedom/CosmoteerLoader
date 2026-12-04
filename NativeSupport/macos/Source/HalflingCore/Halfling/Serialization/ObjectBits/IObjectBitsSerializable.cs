using Halfling.ObjectBits;
using Halfling.Serialization.Base;

namespace Halfling.Serialization.ObjectBits;

/// <summary>
/// Exposes a method that enables an object to serialize itself to a ObjectBits node.
/// </summary>
public interface IObjectBitsSerializable : IBaseSerializable<ObjectBitsSerializer, OBNode>
{
}
