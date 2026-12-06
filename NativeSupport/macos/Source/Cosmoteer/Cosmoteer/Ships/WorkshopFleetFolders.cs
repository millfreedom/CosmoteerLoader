using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using Cosmoteer.Steamworks;
using Halfling;
using Halfling.Gui.Components.DataBinding;
using Halfling.IO;
using Steamworks;

namespace Cosmoteer.Ships;

/// <summary>
/// Provides all of the downloaded Steam Workshop fleets as virtual ship library sub-folders.
/// </summary>
internal class WorkshopFleetFolders : IDataSource<ShipLibrary.VirtualSubFolder>, IEnumerable<ShipLibrary.VirtualSubFolder>, IEnumerable
{
	private readonly ListDataSource<ShipLibrary.VirtualSubFolder> _folders = new ListDataSource<ShipLibrary.VirtualSubFolder>();

	private readonly Dictionary<PublishedFileId_t, ShipLibrary.VirtualSubFolder> _foldersByID = new Dictionary<PublishedFileId_t, ShipLibrary.VirtualSubFolder>();

	/// <summary>
	/// Gets the total number of data elements in the collection.
	/// </summary>
	int IDataSource<ShipLibrary.VirtualSubFolder>.Count => _folders.Count;

	/// <summary>
	/// Gets the data element at the specified index.
	/// </summary>
	ShipLibrary.VirtualSubFolder IDataSource<ShipLibrary.VirtualSubFolder>.this[int index] => _folders[index];

	/// <summary>
	/// Invoked just before a range of data elements is about to be added to the collection.
	/// </summary>
	event EventHandler<DataRangeEventArgs>? IDataSource<ShipLibrary.VirtualSubFolder>.DataRangeAdding
	{
		add
		{
			_folders.DataRangeAdding += value;
		}
		remove
		{
			_folders.DataRangeAdding -= value;
		}
	}

	/// <summary>
	/// Invoked when a range of data elements has been added to the collection.
	/// </summary>
	event EventHandler<DataRangeEventArgs>? IDataSource<ShipLibrary.VirtualSubFolder>.DataRangeAdded
	{
		add
		{
			_folders.DataRangeAdded += value;
		}
		remove
		{
			_folders.DataRangeAdded -= value;
		}
	}

	/// <summary>
	/// Invoked when a range of data elements is about to be updated.
	/// </summary>
	event EventHandler<DataRangeEventArgs>? IDataSource<ShipLibrary.VirtualSubFolder>.DataRangeUpdating
	{
		add
		{
			_folders.DataRangeUpdating += value;
		}
		remove
		{
			_folders.DataRangeUpdating -= value;
		}
	}

	/// <summary>
	/// Invoked when a range of data elements have been updates.
	/// </summary>
	event EventHandler<DataRangeEventArgs>? IDataSource<ShipLibrary.VirtualSubFolder>.DataRangeUpdated
	{
		add
		{
			_folders.DataRangeUpdated += value;
		}
		remove
		{
			_folders.DataRangeUpdated -= value;
		}
	}

	/// <summary>
	/// Invoked when a range of data elements is about to be removed from the collection.
	/// </summary>
	event EventHandler<DataRangeEventArgs>? IDataSource<ShipLibrary.VirtualSubFolder>.DataRangeRemoving
	{
		add
		{
			_folders.DataRangeRemoving += value;
		}
		remove
		{
			_folders.DataRangeRemoving -= value;
		}
	}

	/// <summary>
	/// Invoked when a range of data elements have been removed.
	/// </summary>
	event EventHandler<DataRangeEventArgs>? IDataSource<ShipLibrary.VirtualSubFolder>.DataRangeRemoved
	{
		add
		{
			_folders.DataRangeRemoved += value;
		}
		remove
		{
			_folders.DataRangeRemoved -= value;
		}
	}

	/// <summary>
	/// Creates a new WorkshopFleetFolders that provides and monitors updates to ship fleets downloaded from the Steam Workshop.
	/// </summary>
	public WorkshopFleetFolders()
	{
		if (!Steam.IsInitialized)
		{
			return;
		}
		uint count = SteamUGC.GetNumSubscribedItems();
		if (count != 0)
		{
			List<(PublishedFileId_t, AbsolutePath)> fleetsToProcess = new List<(PublishedFileId_t, AbsolutePath)>();
			PublishedFileId_t[] fileIDs = new PublishedFileId_t[count];
			count = SteamUGC.GetSubscribedItems(fileIDs, (uint)fileIDs.Length);
			for (int i = 0; i < count; i++)
			{
				PublishedFileId_t id = fileIDs[i];
				if ((SteamUGC.GetItemState(id) & 4) != 0 && SteamUGC.GetItemInstallInfo(id, out var _, out var folder, 10240u, out var _))
				{
					AbsolutePath fleetFolder = new AbsolutePath(folder);
					string markerPath = fleetFolder / Paths.FleetInfoFilename;
					if (File.Exists(App.Platform?.ResolveAssetPath(markerPath) ?? markerPath))
					{
						fleetsToProcess.Add((id, fleetFolder));
					}
				}
			}
			ProcessNewFleets(fleetsToProcess);
		}
		Steam.RegisterCallback<ItemInstalled_t>(OnWorkshopItemInstalled);
		Steam.RegisterCallback<RemoteStoragePublishedFileSubscribed_t>(OnWorkshopItemSubscribed);
		Steam.RegisterCallback<RemoteStoragePublishedFileUnsubscribed_t>(OnWorkshopItemUnsubscribed);
	}

	/// <summary>
	/// Returns an enumerator that iterates through the collection.
	/// </summary>
	/// <returns>An enumerator that can be used to iterate through the collection.</returns>
	IEnumerator<ShipLibrary.VirtualSubFolder> IEnumerable<ShipLibrary.VirtualSubFolder>.GetEnumerator()
	{
		return _folders.GetEnumerator();
	}

	/// <summary>
	/// Returns an enumerator that iterates through a collection.
	/// </summary>
	/// <returns>An <see cref="T:System.Collections.IEnumerator" /> object that can be used to iterate through the collection.</returns>
	IEnumerator IEnumerable.GetEnumerator()
	{
		return ((IEnumerable)_folders).GetEnumerator();
	}

	/// <summary>
	/// Called when a new workshop item has been installed.
	/// </summary>
	private void OnWorkshopItemInstalled(ItemInstalled_t e)
	{
		if (!(e.m_unAppID != Steam.AppID) && SteamUGC.GetItemInstallInfo(e.m_nPublishedFileId, out var _, out var folder, 10240u, out var _))
		{
			App.Director.ExecuteOnMainThread(() =>
			{
				List<(PublishedFileId_t, AbsolutePath)> fleets = new List<(PublishedFileId_t, AbsolutePath)> { (e.m_nPublishedFileId, new AbsolutePath(folder)) };
				ProcessNewFleets(fleets);
			});
		}
	}

	/// <summary>
	/// Called when a new workshop item has been subscribed.
	/// </summary>
	private void OnWorkshopItemSubscribed(RemoteStoragePublishedFileSubscribed_t e)
	{
		if ((SteamUGC.GetItemState(e.m_nPublishedFileId) & 4) != 0 && SteamUGC.GetItemInstallInfo(e.m_nPublishedFileId, out var _, out var folder, 10240u, out var _))
		{
			App.Director.ExecuteOnMainThread(() =>
			{
				List<(PublishedFileId_t, AbsolutePath)> fleets = new List<(PublishedFileId_t, AbsolutePath)> { (e.m_nPublishedFileId, new AbsolutePath(folder)) };
				ProcessNewFleets(fleets);
			});
		}
	}

	/// <summary>
	/// Called when a workshop item has been unsubscribed.
	/// </summary>
	private void OnWorkshopItemUnsubscribed(RemoteStoragePublishedFileUnsubscribed_t e)
	{
		if (e.m_nAppID != Steam.AppID)
		{
			return;
		}
		App.Director.ExecuteOnMainThread(() =>
		{
			if (_foldersByID.Remove(e.m_nPublishedFileId, out ShipLibrary.VirtualSubFolder value))
			{
				_folders.Remove(value);
			}
		});
	}

	/// <summary>
	/// Processes newly-added fleet folders.
	/// </summary>
	private void ProcessNewFleets(List<(PublishedFileId_t ID, AbsolutePath Folder)> fleets)
	{
		for (int i = 0; i < fleets.Count; i += 50)
		{
			ProcessNewFleets(fleets, i, Mathx.Min(i + 50, fleets.Count));
		}
	}

	/// <summary>
	/// Processes newly-added fleet folders.
	/// </summary>
	private async void ProcessNewFleets(List<(PublishedFileId_t ID, AbsolutePath Folder)> fleets, int startIndex, int endIndex)
	{
		PublishedFileId_t[] queryIDs = new PublishedFileId_t[endIndex - startIndex];
		for (int i = startIndex; i < endIndex; i++)
		{
			queryIDs[i - startIndex] = fleets[i].ID;
		}
		UGCQueryHandle_t handle = SteamUGC.CreateQueryUGCDetailsRequest(queryIDs, (uint)queryIDs.Length);
		SteamUGCQueryCompleted_t? steamUGCQueryCompleted_t = await SteamUGC.SendQueryUGCRequest(handle).GetAsyncResult<SteamUGCQueryCompleted_t>();
		if (!steamUGCQueryCompleted_t.HasValue)
		{
			return;
		}
		SteamUGCQueryCompleted_t result = steamUGCQueryCompleted_t.GetValueOrDefault();
		if (result.m_eResult != EResult.k_EResultOK)
		{
			return;
		}
		App.Director.ExecuteOnMainThread(() =>
		{
			for (int j = 0; j < result.m_unNumResultsReturned; j++)
			{
				bool queryUGCResult = SteamUGC.GetQueryUGCResult(handle, (uint)j, out var pDetails);
				if (!_foldersByID.ContainsKey(pDetails.m_nPublishedFileId))
				{
					AbsolutePath item = fleets[j + startIndex].Folder;
					ShipLibrary.VirtualSubFolder virtualSubFolder = new ShipLibrary.VirtualSubFolder(item, pDetails.m_rgchTitle, pDetails.m_nPublishedFileId.ToString());
					_folders.Add(virtualSubFolder);
					_foldersByID.Add(pDetails.m_nPublishedFileId, virtualSubFolder);
				}
			}
		});
	}
}
