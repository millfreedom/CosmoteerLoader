using Halfling.ObjectText;
using Halfling.Serialization.Base;

namespace Halfling.Serialization.ObjectText;

/// <summary>
/// Exposes methods that enable an object to deserialize other objects from ObjectText nodes.
/// </summary>
public interface IObjectTextDeserializer : IBaseDeserializer<ObjectTextSerializer, IOTNode>
{
}
