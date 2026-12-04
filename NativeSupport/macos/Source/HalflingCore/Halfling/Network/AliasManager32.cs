using System;
using System.Collections.Generic;
using System.IO;

namespace Halfling.Network;

/// <summary>
/// Manages the translation of large data objects to 32-bit aliases.
/// The data being aliased must be usable as a key in a Dictionary.
/// </summary>
public class AliasManager32<TData> : AliasManager<TData> where TData : notnull
{
	/// <summary>
	/// Stores alias information for a particular connection.
	/// </summary>
	private class AliasInfo
	{
		private readonly Dictionary<uint, TData> _remoteAliases = new Dictionary<uint, TData>();

		private readonly Dictionary<TData, LinkedListNode<KeyValuePair<uint, TData>>> _localAliases = new Dictionary<TData, LinkedListNode<KeyValuePair<uint, TData>>>();

		private readonly LinkedList<KeyValuePair<uint, TData>> _localLRU = new LinkedList<KeyValuePair<uint, TData>>();

		/// <summary>
		/// Reads a data object from the specified BinaryReader. The data may have been aliased and returned from the cache.
		/// </summary>
		public TData ReadData(BinaryReader reader, AliasManager32<TData> manager)
		{
			uint alias = reader.ReadUInt32();
			if (alias != uint.MaxValue)
			{
				return _remoteAliases[alias];
			}
			uint newAlias = reader.ReadUInt32();
			TData data = manager._readData(reader);
			_remoteAliases[newAlias] = data;
			return data;
		}

		/// <summary>
		/// Writes a data object to the specified BinaryWriter. The data may be aliased and sent using a 32-bit integer.
		/// </summary>
		/// <param name="mode">The desired transmit mode, which may be modified if the message must be sent using a more-reliable mode.</param>
		public void WriteData(BinaryWriter writer, TData data, ref TransmitMode mode, AliasManager32<TData> manager)
		{
			if (_localAliases.TryGetValue(data, out LinkedListNode<KeyValuePair<uint, TData>> aliasNode))
			{
				writer.Write(aliasNode.Value.Key);
				_localLRU.Remove(aliasNode);
				_localLRU.AddFirst(aliasNode);
				return;
			}
			uint newAlias;
			if ((uint)_localAliases.Count < uint.MaxValue)
			{
				newAlias = (uint)_localAliases.Count;
			}
			else
			{
				LinkedListNode<KeyValuePair<uint, TData>> oldAliasNode = _localLRU.Last;
				_localLRU.RemoveLast();
				newAlias = oldAliasNode.Value.Key;
				_localAliases.Remove(oldAliasNode.Value.Value);
			}
			aliasNode = _localLRU.AddFirst(new KeyValuePair<uint, TData>(newAlias, data));
			_localAliases.Add(data, aliasNode);
			writer.Write(uint.MaxValue);
			writer.Write(newAlias);
			manager._writeData(writer, data);
			mode = TransmitMode.Reliable;
		}
	}

	private readonly Dictionary<MessengerID, AliasInfo> _connections = new Dictionary<MessengerID, AliasInfo>();

	private readonly Action<BinaryWriter, TData> _writeData;

	private readonly Func<BinaryReader, TData> _readData;

	/// <summary>
	/// Gets the length of the alias in bytes.
	/// </summary>
	public override int AliasByteLength => 4;

	/// <summary>
	/// Creates a new AliasManager32.
	/// </summary>
	/// <param name="writeData">Called when the raw data should be written to a BinaryWriter.</param>
	/// <param name="readData">Called when the raw data should be read from a BinaryReader.</param>
	public AliasManager32(Action<BinaryWriter, TData> writeData, Func<BinaryReader, TData> readData)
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
		if (!_connections.TryGetValue(messengerID, out AliasInfo info))
		{
			_connections.Add(messengerID, info = new AliasInfo());
		}
		return info.ReadData(reader, this);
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
		if (!_connections.TryGetValue(messengerID, out AliasInfo info))
		{
			_connections.Add(messengerID, info = new AliasInfo());
		}
		info.WriteData(writer, data, ref mode, this);
	}
}
