using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using Cosmoteer.Ships;
using Cosmoteer.Ships.Parts;
using Halfling;
using Halfling.Geometry;
using Halfling.Graphics;
using Halfling.Pooling;

namespace Cosmoteer.Simulation.Overlays;

/// <summary>
/// Renders nine-slices over parts efficiently by caching and batching them.
/// </summary>
internal class BatchedPartNineSliceRenderer : IDisposable
{
	/// <summary>
	/// Stores information about all the nine-slices for a single ship.
	/// </summary>
	private class ShipInfo(Ship ship, NineSlice nineSlice, ISprite? icon) : IDisposable
	{
		public readonly Ship Ship = ship;

		public readonly Dictionary<CommonBasePart, NineSliceInfo> InfosByPart = new Dictionary<CommonBasePart, NineSliceInfo>();

		public readonly List<NineSliceInfo> InfosByIndex = new List<NineSliceInfo>();

		public readonly GraphicsList<Quad> SpriteQuads = new GraphicsList<Quad>(App.Graphics, nineSlice.SpriteCount * 32, PerformanceMode.Dynamic);

		public readonly GraphicsList<PivotQuad>? IconQuads = ((icon != null) ? new GraphicsList<PivotQuad>(App.Graphics, 32, PerformanceMode.Dynamic) : null);

		public int CurCount;

		public void Dispose()
		{
			SpriteQuads.Dispose();
			IconQuads?.Dispose();
		}

		/// <summary>
		/// Attempts to retrieve an existing NineSliceInfo for the specified part.
		/// </summary>
		public bool TryGetNineSliceInfo(CommonBasePart part, int possibleIndex, [MaybeNullWhen(false)] out NineSliceInfo info)
		{
			if (possibleIndex < InfosByIndex.Count)
			{
				NineSliceInfo test = InfosByIndex[possibleIndex];
				if (test.Part == part)
				{
					info = test;
					return true;
				}
			}
			return InfosByPart.TryGetValue(part, out info);
		}
	}

	/// <summary>
	/// Stores info about a particular part's nine-slice.
	/// </summary>
	private class NineSliceInfo(CommonBasePart part, float alpha, float inflate, float iconAlpha, int index)
	{
		public readonly CommonBasePart Part = part;

		public float Alpha = alpha;

		public float Inflate = inflate;

		public float IconAlpha = iconAlpha;

		public int Index = index;
	}

	private readonly NineSlice _nineSlice;

	private readonly ISprite? _icon;

	private readonly Dictionary<Ship, ShipInfo> _ships = new Dictionary<Ship, ShipInfo>();

	private ShipInfo? _lastQueuedShip;

	/// <summary>
	/// Creates a new BatchedNineSliceRenderer.
	/// </summary>
	public BatchedPartNineSliceRenderer(NineSlice nineSlice, ISprite? icon = null)
	{
		if (nineSlice == null)
		{
			throw new ArgumentNullException("nineSlice");
		}
		if (nineSlice.SingleMaterial == null)
		{
			throw new InvalidOperationException("The specified nine-slice must use a single material.");
		}
		_nineSlice = nineSlice;
		_icon = icon;
	}

	/// <summary>
	/// Releases the graphics memory allocated by this object.
	/// </summary>
	public void Dispose()
	{
		foreach (ShipInfo shipInfo in _ships.Values)
		{
			shipInfo.Dispose();
		}
	}

	/// <summary>
	/// Queued a nine-slice to be rendered over the specified part.
	/// </summary>
	public void QueueNineSlice(CommonBasePart part, float alpha = 1f, float inflate = 0f, float iconAlpha = 1f)
	{
		if (part == null)
		{
			throw new ArgumentNullException("part");
		}
		Ship ship = part.Ship;
		ShipInfo shipInfo;
		if (_lastQueuedShip?.Ship == ship)
		{
			shipInfo = _lastQueuedShip;
		}
		else
		{
			if (!_ships.TryGetValue(ship, out shipInfo))
			{
				_ships.Add(ship, shipInfo = new ShipInfo(ship, _nineSlice, _icon));
			}
			_lastQueuedShip = shipInfo;
		}
		int newIndex = shipInfo.CurCount++;
		int spriteCount = _nineSlice.SpriteCount;
		GraphicsList<Quad> quads = shipInfo.SpriteQuads;
		GraphicsList<PivotQuad> iconQuads = shipInfo.IconQuads;
		if (shipInfo.TryGetNineSliceInfo(part, newIndex, out NineSliceInfo partInfo))
		{
			bool hasChanges = !alpha.Equals(partInfo.Alpha) || !inflate.Equals(partInfo.Inflate) || !iconAlpha.Equals(partInfo.IconAlpha);
			int oldIndex = partInfo.Index;
			if (oldIndex < newIndex)
			{
				shipInfo.CurCount--;
				return;
			}
			if (oldIndex != newIndex)
			{
				NineSliceInfo existing = shipInfo.InfosByIndex[newIndex];
				partInfo.Index = newIndex;
				existing.Index = oldIndex;
				shipInfo.InfosByIndex[newIndex] = partInfo;
				shipInfo.InfosByIndex[oldIndex] = existing;
				if (hasChanges)
				{
					quads.CopyTo(newIndex * spriteCount, quads.InternalArray, oldIndex * spriteCount, spriteCount);
					if (iconQuads != null)
					{
						iconQuads[oldIndex] = iconQuads[newIndex];
					}
				}
				else
				{
					int baseIndex1 = oldIndex * spriteCount;
					int baseIndex2 = newIndex * spriteCount;
					for (int i = 0; i < spriteCount; i++)
					{
						int index1 = baseIndex1 + i;
						int index2 = baseIndex2 + i;
						GraphicsList<Quad> graphicsList = quads;
						int index3 = index1;
						int index4 = index2;
						Quad value = quads[index2];
						Quad value2 = quads[index1];
						graphicsList[index3] = value;
						quads[index4] = value2;
					}
					if (iconQuads != null)
					{
						GraphicsList<PivotQuad> graphicsList2 = iconQuads;
						int index4 = oldIndex;
						int index3 = newIndex;
						PivotQuad value3 = iconQuads[newIndex];
						PivotQuad value4 = iconQuads[oldIndex];
						graphicsList2[index4] = value3;
						iconQuads[index3] = value4;
					}
				}
			}
			if (!hasChanges)
			{
				return;
			}
			partInfo.Alpha = alpha;
			partInfo.Inflate = inflate;
			partInfo.IconAlpha = iconAlpha;
		}
		else
		{
			partInfo = new NineSliceInfo(part, alpha, inflate, iconAlpha, newIndex);
			shipInfo.InfosByPart.Add(part, partInfo);
			if (newIndex >= shipInfo.InfosByIndex.Count)
			{
				shipInfo.InfosByIndex.Add(partInfo);
				quads.AddRange(spriteCount);
				iconQuads?.Add();
			}
			else
			{
				NineSliceInfo existing2 = shipInfo.InfosByIndex[newIndex];
				existing2.Index = shipInfo.InfosByIndex.Count;
				shipInfo.InfosByIndex.Add(existing2);
				shipInfo.InfosByIndex[newIndex] = partInfo;
				int destIndex = quads.Count;
				quads.AddRange(spriteCount);
				quads.CopyTo(newIndex * spriteCount, quads.InternalArray, destIndex, spriteCount);
				iconQuads?.Add(iconQuads[newIndex]);
			}
		}
		Rect r = ((Rect)part.Rect).Inflate(inflate);
		Color c = new Color(1f, 1f, 1f, alpha);
		_nineSlice.SetQuads(quads, newIndex * spriteCount, r, Direction.Zero, c);
		if (iconQuads != null)
		{
			Vector2 center = r.Center;
			Rect r2 = Rect.CenteredOn(in center, _icon.Size / ship.UniformScale);
			Color c2 = _icon.VertexColor;
			c2.A *= iconAlpha;
			iconQuads[newIndex] = new PivotQuad(r2, center, c2, _icon.UVRect);
		}
	}

	/// <summary>
	/// Draws all the nine-slices queued since the last call to Draw().
	/// </summary>
	public void Draw(SimRoot sim, Color? color = null)
	{
		TempList<Ship> toRemove = null;
		foreach (var (ship2, shipInfo2) in _ships)
		{
			if (shipInfo2.CurCount <= 0)
			{
				if (toRemove == null)
				{
					toRemove = TempList<Ship>.Alloc();
				}
				toRemove.Add(ship2);
				continue;
			}
			if (shipInfo2.CurCount < shipInfo2.InfosByIndex.Count)
			{
				for (int i = shipInfo2.CurCount; i < shipInfo2.InfosByIndex.Count; i++)
				{
					shipInfo2.InfosByPart.Remove(shipInfo2.InfosByIndex[i].Part);
				}
				int removeStart = shipInfo2.CurCount;
				int removeCount = shipInfo2.InfosByIndex.Count - removeStart;
				shipInfo2.InfosByIndex.RemoveRange(removeStart, removeCount);
				shipInfo2.SpriteQuads.RemoveRange(removeStart * _nineSlice.SpriteCount, removeCount * _nineSlice.SpriteCount);
				shipInfo2.IconQuads?.RemoveRange(removeStart, removeCount);
			}
			using (App.Graphics.PushTransformMultiply(ship2.WorldTransform))
			{
				App.Graphics.SetToMaterial(_nineSlice.SingleMaterial);
				_ApplyColor();
				shipInfo2.SpriteQuads.Draw(App.Graphics);
				if (shipInfo2.IconQuads != null)
				{
					App.Graphics.SetToMaterial(_icon);
					_ApplyColor();
					App.Graphics.SetFloat(ShaderConstantIDs.PivotRotate, (float)sim.Camera.Rotation - (float)ship2.Rotation);
					App.Graphics.SetFloat(ShaderConstantIDs.PivotScale, 1f);
					shipInfo2.IconQuads.Draw(App.Graphics);
				}
			}
			shipInfo2.CurCount = 0;
		}
		if (toRemove != null)
		{
			foreach (Ship ship3 in toRemove)
			{
				_ships.Remove(ship3, out ShipInfo shipInfo3);
				shipInfo3.Dispose();
			}
			toRemove.Dispose();
		}
		_lastQueuedShip = null;
		void _ApplyColor()
		{
			if (color.HasValue)
			{
				Color c = color.GetValueOrDefault();
				GraphicsManager graphics = App.Graphics;
				graphics.Color *= c;
			}
		}
	}

	/// <summary>
	/// Clears any queued nine-slices and cleans up all cached data for previously-rendered nine-slices.
	/// </summary>
	public void Clear()
	{
		foreach (ShipInfo info in _ships.Values)
		{
			info.Dispose();
		}
		_ships.Clear();
		_lastQueuedShip = null;
	}
}
