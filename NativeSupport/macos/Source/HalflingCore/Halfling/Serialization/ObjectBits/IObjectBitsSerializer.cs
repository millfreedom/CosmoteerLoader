using Halfling.ObjectBits;
using Halfling.Serialization.Base;

namespace Halfling.Serialization.ObjectBits;

/// <summary>
/// Exposes methods that enable an object to serialize other objects to ObjectBits nodes.
/// </summary>
public interface IObjectBitsSerializer : IBaseSerializer<ObjectBitsSerializer, OBNode>
{
}
