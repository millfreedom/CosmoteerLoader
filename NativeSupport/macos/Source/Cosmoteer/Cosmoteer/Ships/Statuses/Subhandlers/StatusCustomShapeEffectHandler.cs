using System;
using System.Collections.Generic;
using Cosmoteer.Simulation.MediaEffects;
using Halfling.Collections;
using Halfling.Geometry;
using Halfling.Pooling;
using Halfling.Random;

namespace Cosmoteer.Ships.Statuses.Subhandlers;

internal class StatusCustomShapeEffectHandler<TLocation> : ICustomEffectShape
{
	private readonly IStatusSource<TLocation> _statusSource;

	private readonly IStatusEffectDataProvider<TLocation> _dataProvider;

	private MultiMediaEffectNode? _effectNode;

	private readonly List<IntRect> _effectRects = new List<IntRect>();

	public Ship Ship { get; }

	public StatusType StatusType { get; }

	public StatusCustomShapeEffectRules Rules => StatusType.CustomShapeEffects;

	public StatusCustomShapeEffectHandler(Ship ship, StatusType statusType, IStatusEffectDataProvider<TLocation> dataProvider, IStatusSource<TLocation> statusSource)
	{
		Ship = ship;
		StatusType = statusType;
		_dataProvider = dataProvider;
		_statusSource = statusSource;
		_statusSource.StatusLocationPopulated += OnStatusLocationPopulated;
		_statusSource.StatusLocationEmptied += OnStatusLocationEmptied;
	}

	public void CreateEffects()
	{
		Ship.Sim.EnqueueNonDeterministic(() =>
		{
			if (Ship.Sim != null && _effectNode == null)
			{
				_effectNode = MultiMediaEffectNode.Alloc(Rules.Effects, Ship, default);
				_effectNode.Parameters.CustomShape = this;
				_effectNode.Parameters.SourceShip = Ship;
				_effectNode.Parameters.RoofOpacitySource = MediaEffectParams.ShipType.SourceShip;
				_effectNode.PlayContinuous();
			}
		});
	}

	public void DestroyEffects(bool immediate)
	{
		if (_effectNode == null)
		{
			return;
		}
		Ship.Sim.EnqueueNonDeterministic(() =>
		{
			if (_effectNode != null)
			{
				_effectNode.EndContinuous(immediate);
				_effectNode = null;
			}
		});
	}

	public void UpdateIntensity()
	{
		if (_effectNode != null)
		{
			_effectNode.Parameters.Intensity = (Ship.IsWithinSightOfLocalPlayer ? _statusSource.StatusCount : 0);
		}
	}

	public void ClearEffectRects()
	{
		_effectRects.Clear();
	}

	private void OnStatusLocationPopulated(TLocation location)
	{
		AddEffectRect(_dataProvider.GetLocalRect(location, Ship));
	}

	private void OnStatusLocationEmptied(TLocation location)
	{
		RemoveEffectRect(_dataProvider.GetLocalRect(location, Ship));
	}

	private void AddEffectRect(IntRect rectToAdd)
	{
		using TempList<IntRect> adjacentRects = TempList<IntRect>.Alloc();
		foreach (IntRect r in _effectRects)
		{
			if (r.Contains(in rectToAdd))
			{
				return;
			}
			if (r.Inflate(1, 1).IntersectsWith(in rectToAdd))
			{
				adjacentRects.Add(r);
			}
		}
		foreach (IntRect item in adjacentRects)
		{
			IntRect r2 = item;
			rectToAdd = IntRect.BoundRects(in rectToAdd, in r2);
			_effectRects.Remove(r2);
		}
		_effectRects.Add(rectToAdd);
	}

	private void RemoveEffectRect(IntRect rectToRemove)
	{
		using (TempList<IntRect> toReAdd = TempList<IntRect>.Alloc())
		{
			using TempHashSet<IntVector2> skippableCells = TempHashSet<IntVector2>.Alloc();
			foreach (IntVector2 item in _RemoveContainingRect())
			{
				IntVector2 cell = item;
				if (!rectToRemove.Contains(in cell) && !skippableCells.Contains(cell) && _statusSource.HasStatusAtCell(cell, out var location))
				{
					IntRect localRect = _dataProvider.GetLocalRect(location, Ship);
					toReAdd.Add(localRect);
					skippableCells.AddRange(localRect);
				}
			}
			foreach (IntRect r in toReAdd)
			{
				AddEffectRect(r);
			}
		}
		IntRect _RemoveContainingRect()
		{
			int removalIndex = -1;
			for (int i = 0; i < _effectRects.Count; i++)
			{
				if (_effectRects[i].Contains(in rectToRemove))
				{
					removalIndex = i;
					break;
				}
			}
			if (removalIndex == -1)
			{
				throw new ArgumentException("The rect is not contained within the collection", "rectToRemove");
			}
			IntRect removed = _effectRects[removalIndex];
			_effectRects.RemoveAt(removalIndex);
			return removed;
		}
	}

	bool ICustomEffectShape.IntersectsWith(RotRect rr)
	{
		rr = Ship.TransformShapeFromWorld(rr);
		foreach (IntRect effectRect in _effectRects)
		{
			if (rr.IntersectsWith((Rect)effectRect))
			{
				return true;
			}
		}
		return false;
	}

	bool ICustomEffectShape.IntersectsWith(Circle circ)
	{
		circ = Ship.TransformShapeFromWorld(circ);
		foreach (IntRect effectRect in _effectRects)
		{
			if (circ.IntersectsWith((Rect)effectRect))
			{
				return true;
			}
		}
		return false;
	}

	Vector2 ICustomEffectShape.FindClosestPoint(Vector2 point)
	{
		point = Ship.TransformPointFromWorld(point);
		float closestSqrDist = float.MaxValue;
		Vector2 closestPoint = default;
		foreach (IntRect effectRect in _effectRects)
		{
			Rect rect = effectRect;
			float sqrDist = point.DistanceSquaredTo(in rect);
			if (sqrDist < closestSqrDist)
			{
				closestSqrDist = sqrDist;
				closestPoint = rect.ClampPoint(point);
			}
		}
		return Ship.TransformPointToWorld(closestPoint);
	}

	Vector2 ICustomEffectShape.GetRandomPoint(Rand rand)
	{
		Status<TLocation> status = _statusSource.GetRandomStatus(rand);
		return GetParticlePoint(rand, status);
	}

	(Vector2 Point, float Value) ICustomEffectShape.GetRandomPointAndValue(Rand rand)
	{
		Status<TLocation> status = _statusSource.GetRandomStatus(rand);
		Vector2 point = GetParticlePoint(rand, status);
		float value = ((!Rules.StatusValueToEffectValueType.HasValue) ? 1f : StatusType.ConvertValueFromRaw(status.Value, Rules.StatusValueToEffectValueType.Value));
		return (Point: point, Value: value);
	}

	private Vector2 GetParticlePoint(Rand rand, Status<TLocation> status)
	{
		Rect rect = _dataProvider.GetLocalRect(status.Location, Ship);
		rect = Rect.CenteredOn(rect.Center, rect.Size * Rules.RectSizeFactor);
		return rand.PointInside(rect);
	}
}
