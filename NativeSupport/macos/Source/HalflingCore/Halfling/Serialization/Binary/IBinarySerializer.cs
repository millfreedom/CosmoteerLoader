using System.IO;
using Halfling.Serialization.Base;

namespace Halfling.Serialization.Binary;

/// <summary>
/// Exposes methods than enable an object to serialize other objects to BinaryWriters.
/// </summary>
public interface IBinarySerializer : IBaseSerializer<BinarySerializer, BinaryWriter>
{
}
