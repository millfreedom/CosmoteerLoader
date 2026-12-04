using System;
using System.IO;

namespace Halfling.Network;

/// <summary>
/// Implements the AliasManager base class but does not perform any actual aliasing.
/// </summary>
public class AliasManager0<TData> : AliasManager<TData> where TData : notnull
{
	private readonly Action<BinaryWriter, TData> _writeData;

	private readonly Func<BinaryReader, TData> _readData;

	/// <summary>
	/// Gets the length of the alias in bytes.
	/// </summary>
	public override int AliasByteLength => 0;

	/// <summary>
	/// Creates a new AliasManager0.
	/// </summary>
	/// <param name="writeData">Called when the raw data should be written to a BinaryWriter.</param>
	/// <param name="readData">Called when the raw data should be read from a BinaryReader.</param>
	public AliasManager0(Action<BinaryWriter, TData> writeData, Func<BinaryReader, TData> readData)
	{
		if (writeData == null)
		{
			throw new ArgumentNullException("writeData");
		}
		if (readData == null)
		{
			throw new ArgumentNullException("readData");
		}
		_writeData = writeData;
		_readData = readData;
	}

	/// <summary>
	/// Reads a data object from the specified BinaryReader. The data may have been aliased and returned from the cache.
	/// </summary>
	/// <param name="messengerID">The MessengerID of the connection from which the data is being read.</param>
	public override TData Read(BinaryReader reader, MessengerID messengerID)
	{
		if (reader == null)
		{
			throw new ArgumentNullException("reader");
		}
		return _readData(reader);
	}

	/// <summary>
	/// Writes a data object to the specified BinaryWriter. The data may be aliased and sent using a 8-bit integer.
	/// </summary>
	/// <param name="messengerID">The MessengerID of the connection from which the data is being read.</param>
	/// <param name="mode">The desired transmit mode, which may be modified if the message must be sent using a more-reliable mode.</param>
	public override void Write(BinaryWriter writer, TData data, MessengerID messengerID, ref TransmitMode mode)
	{
		if (writer == null)
		{
			throw new ArgumentNullException("writer");
		}
		_writeData(writer, data);
	}
}
