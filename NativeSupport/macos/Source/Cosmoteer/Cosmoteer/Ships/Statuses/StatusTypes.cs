using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using Cosmoteer.Data;
using Cosmoteer.Ships.Rendering;
using Halfling.Graphics;
using Halfling.Pooling;
using Halfling.PortableHashing;
using Halfling.Serialization;
using Halfling.Serialization.Generic;

namespace Cosmoteer.Ships.Statuses;

/// <summary>
/// Stores a collection of <see cref="T:Cosmoteer.Ships.Statuses.StatusType" /> and data common to all items in the collection.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[ReflectivePortableHashing(Explicit = true)]
internal class StatusTypes : IEnumerable<StatusType>, IEnumerable
{
	/// <summary>
	/// The parameters for creation of the status indicator atlases.
	/// </summary>
	[Serialize]
	public AtlasTextureParams AtlasTextureParams;

	[PortableHash]
	private readonly Dictionary<ID<StatusType>, StatusType> _statuses = new Dictionary<ID<StatusType>, StatusType>();

	/// <summary>
	/// The built status indicator atlas textures.
	/// </summary>
	public readonly Texture[] AtlasTextures;

	/// <summary>
	/// Retrieves a <see cref="T:Cosmoteer.Ships.Statuses.StatusType" /> by its ID.
	/// </summary>
	public StatusType this[ID<StatusType> id] => _statuses[id];

	[GenericConstructor]
	private StatusTypes(GenericSerialReader reader, ProgressTracker? pt)
	{
		reader.ReflectiveRead(this);
		using SerialState state = SerialState.BeginOperation();
		TempList<Action<StatusTypes>> deferredActions = TempList<Action<StatusTypes>>.Alloc();
		state.SetCustomObject((ICollection<Action<StatusTypes>>?)deferredActions);
		StatusType[] statuses = reader.ReadFromPath<StatusType[]>("Statuses");
		StatusType[] array = statuses;
		foreach (StatusType status in array)
		{
			_statuses.Add(status.ID, status);
		}
		foreach (Action<StatusTypes> deferred in deferredActions)
		{
			deferred(this);
		}
		AtlasTools.BuildAtlases(GetAtlasSprites(), AtlasTextureParams, loadNormals: false, out Texture[] _atlases, out Texture[] _, out Texture[] _);
		AtlasTextures = _atlases ?? Array.Empty<Texture>();
	}

	/// <summary>
	/// Attempts to retrieve the <see cref="T:Cosmoteer.Ships.Statuses.StatusType" /> matching an <paramref name="id" /> and returns whether it succeeded.
	/// </summary>
	public bool TryGetStatusType(ID<StatusType> id, [NotNullWhen(true)] out StatusType? statusType)
	{
		return _statuses.TryGetValue(id, out statusType);
	}

	private IEnumerable<AtlasSprite> GetAtlasSprites()
	{
		foreach (StatusType status in _statuses.Values)
		{
			if (status.IndicatorSprite != null)
			{
				yield return status.IndicatorSprite;
			}
		}
	}

	public Dictionary<ID<StatusType>, StatusType>.ValueCollection.Enumerator GetEnumerator()
	{
		return _statuses.Values.GetEnumerator();
	}

	IEnumerator<StatusType> IEnumerable<StatusType>.GetEnumerator()
	{
		return GetEnumerator();
	}

	IEnumerator IEnumerable.GetEnumerator()
	{
		return GetEnumerator();
	}
}
