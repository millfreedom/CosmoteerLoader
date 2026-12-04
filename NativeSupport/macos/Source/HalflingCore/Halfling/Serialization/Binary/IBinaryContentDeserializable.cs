using System.IO;
using Halfling.Serialization.Base;

namespace Halfling.Serialization.Binary;

/// <summary>
/// Exposes a method that enables an object to deserialize its content from a BinaryReader.
/// </summary>
public interface IBinaryContentDeserializable : IBaseContentDeserializable<BinarySerializer, BinaryReader>
{
}
