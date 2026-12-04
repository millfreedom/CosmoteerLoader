using System.IO;
using Halfling.Serialization.Base;

namespace Halfling.Serialization.Binary;

/// <summary>
/// Exposes methods that enable an object to deserialize the content of other objects from BinaryReaders.
/// </summary>
public interface IBinaryContentDeserializer : IBaseContentDeserializer<BinarySerializer, BinaryReader>
{
}
