using System.IO;
using Halfling.Serialization.Base;

namespace Halfling.Serialization.Binary;

/// <summary>
/// Exposes methods that enable an object to deserialize other objects from BinaryReaders.
/// </summary>
public interface IBinaryDeserializer : IBaseDeserializer<BinarySerializer, BinaryReader>
{
}
