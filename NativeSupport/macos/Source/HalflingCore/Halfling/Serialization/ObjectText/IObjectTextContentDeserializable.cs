using Halfling.ObjectText;
using Halfling.Serialization.Base;

namespace Halfling.Serialization.ObjectText;

/// <summary>
/// Exposes a method that enables an object to deserialize its content from an ObjectText node.
/// </summary>
public interface IObjectTextContentDeserializable : IBaseContentDeserializable<ObjectTextSerializer, IOTNode>
{
}
