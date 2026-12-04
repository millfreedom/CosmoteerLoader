using System;
using System.Collections;
using System.Collections.Generic;
using Halfling.Geometry;
using Halfling.Performance;

namespace Cosmoteer.Ships.Parts.Resources;

/// <summary>
/// A part sub-component that consumes resources on behalf of a TypedResourceGrid component.
/// </summary>
internal class TypedResourceGridConsumer : ResourceConsumer, IEnumerable<TypedResourceGridConsumer.TileConsumer>, IEnumerable
{
	/// <summary>
	/// Implements the IResourceSink interface for a specific resource tile.
	/// </summary>
	public class TileConsumer : ITileConsumerMembers
	{
		private bool _isRegistered;

		/// <summary>
		/// Gets the TypedResourceGridConsumer that contains this TileConsumer.
		/// </summary>
		public TypedResourceGridConsumer Consumer { get; }

		/// <summary>
		/// Gets the tile for which resources will be requested.
		/// </summary>
		public TypedResourceGrid.ResourceTile Tile { get; }

		/// <summary>
		/// Gets the grid-relative coordinate of the resource tile.
		/// </summary>
		public IntVector2 GridCell => Tile.GridCell;

		/// <summary>
		/// Gets the ship-relative coordinate of the resource tile.
		/// </summary>
		public IntVector2 ShipCell => Tile.ShipCell;

		/// <summary>
		/// Creates a new TileConsumer for the specified tile.
		/// </summary>
		public TileConsumer(TypedResourceGridConsumer consumer, TypedResourceGrid.ResourceTile tile)
		{
			Consumer = consumer;
			Tile = tile;
			tile.ResourcesChanged += OnTileResourcesChanged;
		}

		/// <summary>
		/// Frees this TileConsumer.
		/// </summary>
		void ITileConsumerMembers.Dispose()
		{
			Tile.ResourcesChanged -= OnTileResourcesChanged;
		}

		/// <summary>
		/// Registers this tile as a resource sink with the ship.
		/// </summary>
		void ITileConsumerMembers.RegisterSink()
		{
			if (!_isRegistered)
			{
				Consumer.Ship.Resources.RegisterSink(Tile);
				_isRegistered = true;
			}
		}

		/// <summary>
		/// Unregisters this tile as a resource sink with the ship.
		/// </summary>
		void ITileConsumerMembers.UnregisterSink()
		{
			if (_isRegistered)
			{
				Consumer.Ship.Resources.UnregisterSink(Tile);
				_isRegistered = false;
			}
		}

		/// <summary>
		/// Called when the amount of resources in the tile has changed.
		/// </summary>
		private void OnTileResourcesChanged(object? sender, EventArgs e)
		{
			if (Consumer.SinksRegistered())
			{
				if (Tile.Resources < Tile.MaxResources)
				{
					((ITileConsumerMembers)this).RegisterSink();
				}
				else
				{
					((ITileConsumerMembers)this).UnregisterSink();
				}
			}
		}
	}

	/// <summary>
	/// Exposes members of TileConsumer that should only be called by TypedResourceGridConsumer.
	/// </summary>
	public interface ITileConsumerMembers
	{
		/// <summary>
		/// Frees this TileConsumer.
		/// </summary>
		void Dispose();

		/// <summary>
		/// Registers this tile as a resource sink with the ship.
		/// </summary>
		void RegisterSink();

		/// <summary>
		/// Unregisters this tile as a resource sink with the ship.
		/// </summary>
		void UnregisterSink();
	}

	private Fast2DArray<TileConsumer>? _grid;

	/// <summary>
	/// Gets the resource grid into which resources are placed when delivered by crew.
	/// </summary>
	public TypedResourceGrid Grid => (TypedResourceGrid)Storage;

	/// <summary>
	/// Gets the rules-relative width of the resource grid.
	/// </summary>
	public int GridWidth => _grid.Width;

	/// <summary>
	/// Ges the rules-relative height of the resource grid.
	/// </summary>
	public int GridHeight => _grid.Height;

	/// <summary>
	/// Gets the TileConsumer object corresponding to the specified rules-relative resource grid cell.
	/// </summary>
	public TileConsumer this[int x, int y] => _grid[x, y];

	/// <summary>
	/// Gets the TileConsumer object corresponding to the specified rules-relative resource grid cell.
	/// </summary>
	public TileConsumer this[IntVector2 cell] => _grid[cell];

	/// <summary>
	/// Creates a new resource grid consumer part component.
	/// </summary>
	public TypedResourceGridConsumer(TypedResourceGridConsumerRules rules)
		: base(rules)
	{
	}

	IEnumerator IEnumerable.GetEnumerator()
	{
		return GetEnumerator();
	}

	/// <summary>
	/// Returns an enumerator that iterates through all the tile consumers in this grid.
	/// </summary>
	public IEnumerator<TileConsumer> GetEnumerator()
	{
		if (_grid == null)
		{
			yield break;
		}
		for (int y = 0; y < _grid.Height; y++)
		{
			for (int x = 0; x < _grid.Width; x++)
			{
				yield return _grid[x, y];
			}
		}
	}

	/// <summary>
	/// Returns the resource tile matching the specified ship-relative cell, or null if there is no such tile.
	/// </summary>
	public TileConsumer? GetShipCellTile(IntVector2 shipCell)
	{
		IntVector2 gridCell = Part.Rules.GetRulesRelativeCell(shipCell, Part.Location, Part.Rotation, Part.FlipX) - Grid.Rules.GridRect.Location;
		if (gridCell.X >= 0 && gridCell.X < _grid.Width && gridCell.Y >= 0 && gridCell.Y < _grid.Height)
		{
			return _grid[gridCell];
		}
		return null;
	}

	/// <summary>
	/// Called when this component is added to a part.
	/// </summary>
	protected sealed override void OnAddedToPart4(Part part)
	{
		TypedResourceGrid grid = Grid;
		_grid = new Fast2DArray<TileConsumer>(grid.GridWidth, grid.GridHeight);
		for (int y = 0; y < grid.GridHeight; y++)
		{
			for (int x = 0; x < grid.GridWidth; x++)
			{
				TypedResourceGrid.ResourceTile tile = grid[x, y];
				_grid[x, y] = new TileConsumer(this, tile);
			}
		}
	}

	/// <summary>
	/// Called when this component is removed from its part.
	/// </summary>
	protected sealed override void OnRemovedFromPart4(Part part)
	{
		for (int y = 0; y < _grid.Height; y++)
		{
			for (int x = 0; x < _grid.Width; x++)
			{
				((ITileConsumerMembers)_grid[x, y]).Dispose();
			}
		}
		_grid = null;
	}

	/// <summary>
	/// Registers this resource consumer's IResourceSink implementation(s).
	/// If not overridden, simply registers the ResourceConsumer object itself.
	/// </summary>
	protected override void RegisterSinksImpl()
	{
		for (int y = 0; y < _grid.Height; y++)
		{
			for (int x = 0; x < _grid.Width; x++)
			{
				TileConsumer tc = _grid[x, y];
				if (tc.Tile.Resources < tc.Tile.MaxResources)
				{
					((ITileConsumerMembers)tc).RegisterSink();
				}
			}
		}
	}

	/// <summary>
	/// Unregisters this resource consumer's IResourceSink implementation(s).
	/// If not overridden, simply unregisters the ResourceConsumer object itself.
	/// </summary>
	protected override void UnregisterSinksImpl()
	{
		for (int y = 0; y < _grid.Height; y++)
		{
			for (int x = 0; x < _grid.Width; x++)
			{
				((ITileConsumerMembers)_grid[x, y]).UnregisterSink();
			}
		}
	}
}
