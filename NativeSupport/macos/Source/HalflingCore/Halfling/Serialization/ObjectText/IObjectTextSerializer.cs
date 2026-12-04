using Halfling.ObjectText;
using Halfling.Serialization.Base;

namespace Halfling.Serialization.ObjectText;

/// <summary>
/// Exposes methods that enable an object to serialize other objects to ObjectText nodes.
/// </summary>
public interface IObjectTextSerializer : IBaseSerializer<ObjectTextSerializer, IOTNode>
{
}
