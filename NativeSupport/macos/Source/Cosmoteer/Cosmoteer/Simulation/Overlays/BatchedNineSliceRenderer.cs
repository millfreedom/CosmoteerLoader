using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using Halfling;
using Halfling.Geometry;
using Halfling.Graphics;

namespace Cosmoteer.Simulation.Overlays;

/// <summary>
/// Renders nine-slices efficiently by caching and batching them.
/// </summary>
internal class BatchedNineSliceRenderer<TObject> : IDisposable where TObject : notnull
{
	/// <summary>
	/// Stores info about a particular part's nine-slice.
	/// </summary>
	private class NineSliceInfo(TObject obj, Rect rect, Direction rot, float alpha, float iconAlpha, int index)
	{
		public readonly TObject Obj = obj;

		public Rect Rect = rect;

		public Direction Rot = rot;

		public float Alpha = alpha;

		public float IconAlpha = iconAlpha;

		public int Index = index;
	}

	private readonly NineSlice _nineSlice;

	private readonly ISprite? _icon;

	private readonly Dictionary<TObject, NineSliceInfo> _infosByObj = new Dictionary<TObject, NineSliceInfo>();

	private readonly List<NineSliceInfo> _infosByIndex = new List<NineSliceInfo>();

	private readonly GraphicsList<Quad> _spriteQuads;

	private readonly GraphicsList<PivotQuad>? _iconQuads;

	private int _curCount;

	/// <summary>
	/// Creates a new BatchedNineSliceRenderer.
	/// </summary>
	public BatchedNineSliceRenderer(NineSlice nineSlice, ISprite? icon = null)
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
		_spriteQuads = new GraphicsList<Quad>(App.Graphics, nineSlice.SpriteCount * 32, PerformanceMode.Dynamic);
		if (icon != null)
		{
			_iconQuads = new GraphicsList<PivotQuad>(App.Graphics, 32, PerformanceMode.Dynamic);
		}
	}

	/// <summary>
	/// Releases the graphics memory allocated by this object.
	/// </summary>
	public void Dispose()
	{
		_spriteQuads.Dispose();
		_iconQuads?.Dispose();
	}

	/// <summary>
	/// Queued a nine-slice to be rendered over the specified part.
	/// </summary>
	public void QueueNineSlice(TObject obj, Rect rect, Direction rot = default(Direction), float alpha = 1f, float iconAlpha = 1f)
	{
		if (obj == null)
		{
			throw new ArgumentNullException("obj");
		}
		int newIndex = _curCount++;
		int spriteCount = _nineSlice.SpriteCount;
		GraphicsList<Quad> quads = _spriteQuads;
		GraphicsList<PivotQuad> iconQuads = _iconQuads;
		if (TryGetNineSliceInfo(obj, newIndex, out NineSliceInfo info))
		{
			bool hasChanges = !rect.Equals(in info.Rect) || !rot.Equals(info.Rot) || !alpha.Equals(info.Alpha) || !iconAlpha.Equals(info.IconAlpha);
			int oldIndex = info.Index;
			if (oldIndex < newIndex)
			{
				_curCount--;
				return;
			}
			if (oldIndex != newIndex)
			{
				NineSliceInfo existing = _infosByIndex[newIndex];
				info.Index = newIndex;
				existing.Index = oldIndex;
				_infosByIndex[newIndex] = info;
				_infosByIndex[oldIndex] = existing;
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
			info.Rect = rect;
			info.Rot = rot;
			info.Alpha = alpha;
			info.IconAlpha = iconAlpha;
		}
		else
		{
			info = new NineSliceInfo(obj, rect, rot, alpha, iconAlpha, newIndex);
			_infosByObj.Add(obj, info);
			if (newIndex >= _infosByIndex.Count)
			{
				_infosByIndex.Add(info);
				quads.AddRange(spriteCount);
				iconQuads?.Add();
			}
			else
			{
				NineSliceInfo existing2 = _infosByIndex[newIndex];
				existing2.Index = _infosByIndex.Count;
				_infosByIndex.Add(existing2);
				_infosByIndex[newIndex] = info;
				int destIndex = quads.Count;
				quads.AddRange(spriteCount);
				quads.CopyTo(newIndex * spriteCount, quads.InternalArray, destIndex, spriteCount);
				iconQuads?.Add(iconQuads[newIndex]);
			}
		}
		Color c = new Color(1f, 1f, 1f, alpha);
		_nineSlice.SetQuads(quads, newIndex * spriteCount, rect, rot, c);
		if (iconQuads != null)
		{
			Vector2 center = rect.Center;
			Rect r2 = Rect.CenteredOn(in center, _icon.Size);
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
		RemoveExcess();
		if (_curCount > 0)
		{
			App.Graphics.SetToMaterial(_nineSlice.SingleMaterial);
			_ApplyColor();
			_spriteQuads.Draw(App.Graphics);
			if (_iconQuads != null)
			{
				App.Graphics.SetToMaterial(_icon);
				_ApplyColor();
				App.Graphics.SetFloat(ShaderConstantIDs.PivotRotate, sim.Camera.Rotation);
				App.Graphics.SetFloat(ShaderConstantIDs.PivotScale, 1f);
				_iconQuads.Draw(App.Graphics);
			}
		}
		_curCount = 0;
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
		_curCount = 0;
		RemoveExcess();
	}

	/// <summary>
	/// Removes any excess icons that haven't yet been queued.
	/// </summary>
	private void RemoveExcess()
	{
		if (_curCount < _infosByIndex.Count)
		{
			for (int i = _curCount; i < _infosByIndex.Count; i++)
			{
				_infosByObj.Remove(_infosByIndex[i].Obj);
			}
			int removeStart = _curCount;
			int removeCount = _infosByIndex.Count - removeStart;
			_infosByIndex.RemoveRange(removeStart, removeCount);
			_spriteQuads.RemoveRange(removeStart * _nineSlice.SpriteCount, removeCount * _nineSlice.SpriteCount);
			_iconQuads?.RemoveRange(removeStart, removeCount);
		}
	}

	/// <summary>
	/// Attempts to retrieve an existing NineSliceInfo for the specified object.
	/// </summary>
	private bool TryGetNineSliceInfo(TObject obj, int possibleIndex, [MaybeNullWhen(false)] out NineSliceInfo info)
	{
		if (possibleIndex < _infosByIndex.Count)
		{
			NineSliceInfo test = _infosByIndex[possibleIndex];
			if (EqualityComparer<TObject>.Default.Equals(test.Obj, obj))
			{
				info = test;
				return true;
			}
		}
		return _infosByObj.TryGetValue(obj, out info);
	}
}
