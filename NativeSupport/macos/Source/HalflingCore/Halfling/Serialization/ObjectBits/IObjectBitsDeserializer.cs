using Halfling.ObjectBits;
using Halfling.Serialization.Base;

namespace Halfling.Serialization.ObjectBits;

/// <summary>
/// Exposes methods that enable an object to deserialize other objects from ObjectBits nodes.
/// </summary>
public interface IObjectBitsDeserializer : IBaseDeserializer<ObjectBitsSerializer, OBNode>
{
}
