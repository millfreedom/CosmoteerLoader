using Halfling.ObjectText;
using Halfling.Serialization.Base;

namespace Halfling.Serialization.ObjectText;

/// <summary>
/// Exposes a method that enables an object to serialize itself to an ObjectText node.
/// </summary>
public interface IObjectTextSerializable : IBaseSerializable<ObjectTextSerializer, IOTNode>
{
}
