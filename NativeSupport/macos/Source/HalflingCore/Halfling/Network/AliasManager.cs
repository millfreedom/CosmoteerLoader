using System;
using System.IO;

namespace Halfling.Network;

/// <summary>
/// The base class for objects that manage the translation of large data objects to smaller aliases.
/// The data being aliased must be usable as a key in a Dictionary.
/// </summary>
public abstract class AliasManager<TData> where TData : notnull
{
	/// <summary>
	/// Gets the length of the alias in bytes.
	/// </summary>
	public abstract int AliasByteLength { get; }

	/// <summary>
	/// Reads a data object from the specified BinaryReader. The data may have been aliased and returned from the cache.
	/// </summary>
	/// <param name="messengerID">The MessengerID of the connection from which the data is being read.</param>
	public abstract TData Read(BinaryReader reader, MessengerID messengerID);

	/// <summary>
	/// Writes a data object to the specified BinaryWriter. The data may be aliased and sent using a 8-bit integer.
	/// </summary>
	/// <param name="messengerID">The MessengerID of the connection from which the data is being read.</param>
	/// <param name="mode">The desired transmit mode, which may be modified if the message must be sent using a more-reliable mode.</param>
	public abstract void Write(BinaryWriter writer, TData data, MessengerID messengerID, ref TransmitMode mode);

	/// <summary>
	/// Creates a new AliasManager that uses the specifed alias size.
	/// </summary>
	/// <param name="aliasSize">The number of bits to use for the alias.</param>
	/// <param name="writeData">Called when the raw data should be written to a BinaryWriter.</param>
	/// <param name="readData">Called when the raw data should be read from a BinaryReader.</param>
	public static AliasManager<TData> Create(AliasSize aliasSize, Action<BinaryWriter, TData> writeData, Func<BinaryReader, TData> readData)
	{
		return aliasSize switch
		{
			AliasSize.None => (AliasManager<TData>)new AliasManager0<TData>(writeData, readData), 
			AliasSize.Bits8 => new AliasManager8<TData>(writeData, readData), 
			AliasSize.Bits16 => new AliasManager16<TData>(writeData, readData), 
			AliasSize.Bits32 => new AliasManager32<TData>(writeData, readData), 
			_ => throw new NotSupportedException($"The specified alias size {aliasSize} is not supported."), 
		};
	}
}
