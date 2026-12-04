using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using Halfling;
using Halfling.Geometry;
using Halfling.Graphics;

namespace Cosmoteer.Simulation.Overlays;

/// <summary>
/// Renders icons over game objects efficiently by caching and batching them.
/// </summary>
internal class BatchedIconRenderer<TObject> : IDisposable where TObject : notnull
{
	/// <summary>
	/// Stores info about a particular icon.
	/// </summary>
	private class IconInfo(TObject obj, Vector2 location, float alpha, float scale, int index)
	{
		public readonly TObject Obj = obj;

		public Vector2 Location = location;

		public float Alpha = alpha;

		public float Scale = scale;

		public int Index = index;
	}

	private readonly ISprite _icon;

	private readonly Dictionary<TObject, IconInfo> _infosByObj = new Dictionary<TObject, IconInfo>();

	private readonly List<IconInfo> _infosByIndex = new List<IconInfo>();

	private readonly GraphicsList<PivotQuad> _quads = new GraphicsList<PivotQuad>(App.Graphics, 32, PerformanceMode.Dynamic);

	private int _curCount;

	/// <summary>
	/// Creates a new BatchedIconRenderer.
	/// </summary>
	public BatchedIconRenderer(ISprite icon)
	{
		if (icon == null)
		{
			throw new ArgumentNullException("icon");
		}
		_icon = icon;
	}

	/// <summary>
	/// Releases the video memory allocated by this object.
	/// </summary>
	public void Dispose()
	{
		_quads.Dispose();
	}

	/// <summary>
	/// Queues an icon to be rendered at the specified location.
	/// </summary>
	public void QueueIcon(TObject obj, Vector2 location, float alpha = 1f, float scale = 1f)
	{
		if (obj == null)
		{
			throw new ArgumentNullException("obj");
		}
		int newIndex = _curCount++;
		if (TryGetIconInfo(obj, newIndex, out IconInfo info))
		{
			bool hasChanges = !location.Equals(in info.Location) || !alpha.Equals(info.Alpha) || !scale.Equals(info.Scale);
			int oldIndex = info.Index;
			if (oldIndex < newIndex)
			{
				_curCount--;
				return;
			}
			if (oldIndex != newIndex)
			{
				IconInfo existing = _infosByIndex[newIndex];
				info.Index = newIndex;
				existing.Index = oldIndex;
				_infosByIndex[newIndex] = info;
				_infosByIndex[oldIndex] = existing;
				if (hasChanges)
				{
					_quads[oldIndex] = _quads[newIndex];
				}
				else
				{
					GraphicsList<PivotQuad> quads = _quads;
					int index = oldIndex;
					GraphicsList<PivotQuad> quads2 = _quads;
					int index2 = newIndex;
					PivotQuad value = _quads[newIndex];
					PivotQuad value2 = _quads[oldIndex];
					quads[index] = value;
					quads2[index2] = value2;
				}
			}
			if (!hasChanges)
			{
				return;
			}
			info.Location = location;
			info.Alpha = alpha;
			info.Scale = scale;
		}
		else
		{
			info = new IconInfo(obj, location, alpha, scale, newIndex);
			_infosByObj.Add(obj, info);
			if (newIndex >= _infosByIndex.Count)
			{
				_infosByIndex.Add(info);
				_quads.Add();
			}
			else
			{
				IconInfo existing2 = _infosByIndex[newIndex];
				existing2.Index = _infosByIndex.Count;
				_infosByIndex.Add(existing2);
				_infosByIndex[newIndex] = info;
				_quads.Add(_quads[newIndex]);
			}
		}
		Rect r = Rect.CenteredOn(in location, _icon.Size * scale);
		Color c = _icon.VertexColor;
		c.A *= alpha;
		_quads[newIndex] = new PivotQuad(r, location, c, _icon.UVRect);
	}

	/// <summary>
	/// Draws all of the icons queued since the last call to Draw().
	/// </summary>
	public void Draw(SimRoot sim, Color? color = null, float scale = 1f)
	{
		RemoveExcess();
		if (_curCount > 0)
		{
			App.Graphics.SetToMaterial(_icon);
			if (color.HasValue)
			{
				Color c = color.GetValueOrDefault();
				GraphicsManager graphics = App.Graphics;
				graphics.Color *= c;
			}
			App.Graphics.SetFloat(ShaderConstantIDs.PivotRotate, sim.Camera.Rotation);
			App.Graphics.SetFloat(ShaderConstantIDs.PivotScale, scale);
			_quads.Draw(App.Graphics);
		}
		_curCount = 0;
	}

	/// <summary>
	/// Clears any queued icons and cleans up all cached data for previously-rendered icons.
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
			_quads.RemoveRange(removeStart, removeCount);
		}
	}

	/// <summary>
	/// Attempts to retrieve an existing IconInfo for the specified object.
	/// </summary>
	private bool TryGetIconInfo(TObject obj, int possibleIndex, [MaybeNullWhen(false)] out IconInfo info)
	{
		if (possibleIndex < _infosByIndex.Count)
		{
			IconInfo test = _infosByIndex[possibleIndex];
			if (EqualityComparer<TObject>.Default.Equals(test.Obj, obj))
			{
				info = test;
				return true;
			}
		}
		return _infosByObj.TryGetValue(obj, out info);
	}
}
