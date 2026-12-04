using System.IO;
using Halfling.Serialization.Base;

namespace Halfling.Serialization.Binary;

/// <summary>
/// Exposes a method that enables an object to serialize itself to a BinaryWriter.
/// </summary>
public interface IBinarySerializable : IBaseSerializable<BinarySerializer, BinaryWriter>
{
}
