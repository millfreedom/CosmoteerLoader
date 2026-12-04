using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using Halfling;
using Halfling.Geometry;
using Halfling.Graphics;

namespace Cosmoteer.Simulation.Overlays;

/// <summary>
/// Renders capped lines between pairs of game objects efficiently by caching and batching them.
/// </summary>
internal class BatchedCappedLineRenderer<TObject1, TObject2> : IDisposable where TObject1 : notnull where TObject2 : notnull
{
	/// <summary>
	/// Stores info about a particular line.
	/// </summary>
	private class LineInfo(TObject1 obj1, TObject2 obj2, Vector2 loc1, Vector2 loc2, Color colorFactor, float thickness, int index)
	{
		public readonly TObject1 Obj1 = obj1;

		public readonly TObject2 Obj2 = obj2;

		public Vector2 Location1 = loc1;

		public Vector2 Location2 = loc2;

		public Color ColorFactor = colorFactor;

		public float Thickness = thickness;

		public int Index = index;
	}

	/// <summary>
	/// A key to be used in the dictionary to lookup line infos.
	/// </summary>
	private readonly struct SourceKey(TObject1 obj1, TObject2 obj2) : IEquatable<SourceKey>
	{
		public readonly TObject1 Obj1 = obj1;

		public readonly TObject2 Obj2 = obj2;

		private readonly int _hashCode = HashCode.Combine(obj1, obj2);

		public bool Equals(SourceKey other)
		{
			if (EqualityComparer<TObject1>.Default.Equals(Obj1, other.Obj1))
			{
				return EqualityComparer<TObject2>.Default.Equals(Obj2, other.Obj2);
			}
			return false;
		}

		public override bool Equals(object? obj)
		{
			if (obj is SourceKey other)
			{
				return Equals(other);
			}
			return false;
		}

		public override int GetHashCode()
		{
			return _hashCode;
		}
	}

	private readonly CappedLine _line;

	private readonly Dictionary<SourceKey, LineInfo> _infosByObjs = new Dictionary<SourceKey, LineInfo>();

	private readonly List<LineInfo> _infosByIndex = new List<LineInfo>();

	private readonly GraphicsList<Quad>? _lineQuads;

	private readonly GraphicsList<Quad>? _beginCapQuads;

	private readonly GraphicsList<Quad>? _endCapQuads;

	private int _curCount;

	/// <summary>
	/// Creates a new BatchedCappedLineRenderer.
	/// </summary>
	public BatchedCappedLineRenderer(CappedLine line)
	{
		if (line == null)
		{
			throw new ArgumentNullException("line");
		}
		_line = line;
		if (_line.LineSprite != null)
		{
			_lineQuads = new GraphicsList<Quad>(App.Graphics, 32, PerformanceMode.Dynamic);
		}
		if (_line.BeginCapSprite != null)
		{
			_beginCapQuads = new GraphicsList<Quad>(App.Graphics, 32, PerformanceMode.Dynamic);
		}
		if (_line.EndCapSprite != null)
		{
			_endCapQuads = new GraphicsList<Quad>(App.Graphics, 32, PerformanceMode.Dynamic);
		}
	}

	/// <summary>
	/// Releases the video memory allocated by this object.
	/// </summary>
	public void Dispose()
	{
		_lineQuads?.Dispose();
		_beginCapQuads?.Dispose();
		_endCapQuads?.Dispose();
	}

	/// <summary>
	/// Queues a line to be rendered between the specified objects and locations.
	/// </summary>
	public void QueueLine(TObject1 obj1, TObject2 obj2, Vector2 loc1, Vector2 loc2, float alpha = 1f, float thicknessCapScale = 1f)
	{
		QueueLine(obj1, obj2, loc1, loc2, new Color(1f, 1f, 1f, alpha), thicknessCapScale);
	}

	/// <summary>
	/// Queues a line to be rendered between the specified objects and locations, with the line's color multiplied by the specified color.
	/// </summary>
	public void QueueLine(TObject1 obj1, TObject2 obj2, Vector2 loc1, Vector2 loc2, Color colorFactor, float thicknessCapScale = 1f)
	{
		if (obj1 == null)
		{
			throw new ArgumentNullException("obj1");
		}
		if (obj2 == null)
		{
			throw new ArgumentNullException("obj2");
		}
		int newIndex = _curCount++;
		SourceKey key = new SourceKey(obj1, obj2);
		if (TryGetLineInfo(key, newIndex, out LineInfo info))
		{
			bool hasChanges = !loc1.Equals(in info.Location1) || !loc2.Equals(in info.Location2) || !colorFactor.Equals(in info.ColorFactor) || !thicknessCapScale.Equals(info.Thickness);
			int oldIndex = info.Index;
			if (oldIndex < newIndex)
			{
				_curCount--;
				return;
			}
			if (oldIndex != newIndex)
			{
				LineInfo existing = _infosByIndex[newIndex];
				info.Index = newIndex;
				existing.Index = oldIndex;
				_infosByIndex[newIndex] = info;
				_infosByIndex[oldIndex] = existing;
				if (hasChanges)
				{
					if (_lineQuads != null)
					{
						_lineQuads[oldIndex] = _lineQuads[newIndex];
					}
					if (_beginCapQuads != null)
					{
						_beginCapQuads[oldIndex] = _beginCapQuads[newIndex];
					}
					if (_endCapQuads != null)
					{
						_endCapQuads[oldIndex] = _endCapQuads[newIndex];
					}
				}
				else
				{
					if (_lineQuads != null)
					{
						GraphicsList<Quad> lineQuads = _lineQuads;
						int index = oldIndex;
						GraphicsList<Quad>? lineQuads2 = _lineQuads;
						int index2 = newIndex;
						Quad value = _lineQuads[newIndex];
						Quad value2 = _lineQuads[oldIndex];
						lineQuads[index] = value;
						lineQuads2[index2] = value2;
					}
					if (_beginCapQuads != null)
					{
						GraphicsList<Quad> lineQuads = _beginCapQuads;
						int index2 = oldIndex;
						GraphicsList<Quad>? beginCapQuads = _beginCapQuads;
						int index = newIndex;
						Quad value2 = _beginCapQuads[newIndex];
						Quad value = _beginCapQuads[oldIndex];
						lineQuads[index2] = value2;
						beginCapQuads[index] = value;
					}
					if (_endCapQuads != null)
					{
						GraphicsList<Quad> lineQuads = _endCapQuads;
						int index = oldIndex;
						GraphicsList<Quad>? endCapQuads = _endCapQuads;
						int index2 = newIndex;
						Quad value = _endCapQuads[newIndex];
						Quad value2 = _endCapQuads[oldIndex];
						lineQuads[index] = value;
						endCapQuads[index2] = value2;
					}
				}
			}
			if (!hasChanges)
			{
				return;
			}
			info.Location1 = loc1;
			info.Location2 = loc2;
			info.ColorFactor = colorFactor;
			info.Thickness = thicknessCapScale;
		}
		else
		{
			info = new LineInfo(obj1, obj2, loc1, loc2, colorFactor, thicknessCapScale, newIndex);
			_infosByObjs.Add(key, info);
			if (newIndex >= _infosByIndex.Count)
			{
				_infosByIndex.Add(info);
				_lineQuads?.Add();
				_beginCapQuads?.Add();
				_endCapQuads?.Add();
			}
			else
			{
				LineInfo existing2 = _infosByIndex[newIndex];
				existing2.Index = _infosByIndex.Count;
				_infosByIndex.Add(existing2);
				_infosByIndex[newIndex] = info;
				_lineQuads?.Add(_lineQuads[newIndex]);
				_beginCapQuads?.Add(_beginCapQuads[newIndex]);
				_endCapQuads?.Add(_endCapQuads[newIndex]);
			}
		}
		_line.SetQuads(_lineQuads, _beginCapQuads, _endCapQuads, newIndex, loc1, loc2, colorFactor, thicknessCapScale);
	}

	/// <summary>
	/// Draws all of the lines queued since the last call to Draw().
	/// </summary>
	public void Draw(SimRoot sim, Color? color = null)
	{
		RemoveExcess();
		if (_curCount > 0)
		{
			if (_lineQuads != null)
			{
				_DrawQuads(_line.LineSprite, _lineQuads);
			}
			if (_beginCapQuads != null)
			{
				_DrawQuads(_line.BeginCapSprite, _beginCapQuads);
			}
			if (_endCapQuads != null)
			{
				_DrawQuads(_line.EndCapSprite, _endCapQuads);
			}
		}
		_curCount = 0;
		void _DrawQuads(IMaterial material, GraphicsList<Quad> quads)
		{
			App.Graphics.SetToMaterial(material);
			if (color.HasValue)
			{
				Color c = color.GetValueOrDefault();
				GraphicsManager graphics = App.Graphics;
				graphics.Color *= c;
			}
			quads.Draw(App.Graphics);
		}
	}

	/// <summary>
	/// Clears any queued lines and cleans up all cached data for previously-rendered lines.
	/// </summary>
	public void Clear()
	{
		_curCount = 0;
		RemoveExcess();
	}

	/// <summary>
	/// Removes any excess lines that haven't yet been queued.
	/// </summary>
	private void RemoveExcess()
	{
		if (_curCount < _infosByIndex.Count)
		{
			for (int i = _curCount; i < _infosByIndex.Count; i++)
			{
				LineInfo info = _infosByIndex[i];
				_infosByObjs.Remove(new SourceKey(info.Obj1, info.Obj2));
			}
			int removeStart = _curCount;
			int removeCount = _infosByIndex.Count - removeStart;
			_infosByIndex.RemoveRange(removeStart, removeCount);
			_lineQuads?.RemoveRange(removeStart, removeCount);
			_beginCapQuads?.RemoveRange(removeStart, removeCount);
			_endCapQuads?.RemoveRange(removeStart, removeCount);
		}
	}

	/// <summary>
	/// Attempts to retrieve an existing LineInfo for the specified object.
	/// </summary>
	private bool TryGetLineInfo(SourceKey key, int possibleIndex, [MaybeNullWhen(false)] out LineInfo info)
	{
		if (possibleIndex < _infosByIndex.Count)
		{
			LineInfo test = _infosByIndex[possibleIndex];
			if (EqualityComparer<TObject1>.Default.Equals(test.Obj1, key.Obj1) && EqualityComparer<TObject2>.Default.Equals(test.Obj2, key.Obj2))
			{
				info = test;
				return true;
			}
		}
		return _infosByObjs.TryGetValue(key, out info);
	}
}
