using System;
using System.Collections.Generic;
using Cosmoteer.Ships;
using Halfling;
using Halfling.Geometry;
using Halfling.Pooling;
using Halfling.PortableHashing;
using Halfling.Serialization;
using Halfling.Timing;

namespace Cosmoteer.Simulation.HitEffects;

/// <summary>
/// The base class for explosive hit effects that cause a numeric effect to
/// expand outward from the epicenter, using slices to localize pools of remaining effect.
/// </summary>
internal abstract class BaseExplosiveEffectRules<TProxy, THitInfo> : HitEffectRules where TProxy : struct, BaseExplosiveEffectRules<TProxy, THitInfo>.IProxy
{
	/// <summary>
	/// The base interface that must be implemented by proxies of effected objects.
	/// </summary>
	public interface IProxy
	{
		/// <summary>
		/// Gets the distance of the object from the center of the blast.
		/// </summary>
		float Distance { get; }

		/// <summary>
		/// Gets the range of slices that can contribute effect points to the proxied object.
		/// </summary>
		Range<int> SliceRange { get; }

		/// <summary>
		/// Gets the number of effect points remaining in the object.
		/// </summary>
		int RemainingPoints { get; }

		/// <summary>
		/// Gets the maximum number of effect points that the proxied object can have.
		/// </summary>
		int MaxPoints { get; }

		/// <summary>
		/// Gets the fraction of the slice's remaining point pool that can be applied to the proxied object.
		/// </summary>
		float Absorption { get; }

		/// <summary>
		/// Gets the ship that should be the new anchor, if any.
		/// </summary>
		Ship? AnchorShip { get; }

		/// <summary>
		/// Returns the resistance to the effect of the proxied object.
		/// </summary>
		float GetResistance(in THitInfo hitInfo);

		/// <summary>
		/// Applies the effect in the specified amount to the proxied object.
		/// </summary>
		void OnHit(SimRoot sim, int amount, in EffectInfo effectInfo, HitEffectParams effectParams, in THitInfo hitInfo);
	}

	/// <summary>
	/// Contains information needed to calculate the effect results.
	/// </summary>
	public struct EffectInfo(Vector2 worldLoc, int numSlices, float sliceOffset)
	{
		public Vector2 WorldLoc = worldLoc;

		public int NumSlices = numSlices;

		public float SliceOffset = sliceOffset;
	}

	[Serialize]
	[PortableHash]
	public ModifiableFloat Radius;

	[Serialize(Optional = true)]
	[PortableHash]
	public ModifiableInt? Slices;

	[Serialize(Optional = true)]
	[PortableHash]
	private ModifiableTime Delay = 0f;

	[Serialize(Optional = true)]
	[PortableHash]
	public ModifiableTime ExpandDuration = 0f;

	[Serialize(Optional = true)]
	[PortableHash]
	public ModifiableFloat ExpandIncrement = 1f;

	[Serialize(Optional = true)]
	[PortableHash]
	public ModifiableFloat ExpandStartRadius = 0f;

	[Serialize(Optional = true)]
	[PortableHash]
	public ModifiableFloat ExpandLoss = 0f;

	/// <summary>
	/// Applies this hit effect to the game simulation.
	/// </summary>
	public override async void DoEffect(HitEffectParams effectParams)
	{
		if (effectParams == null)
		{
			throw new ArgumentNullException("effectParams");
		}
		int totalAmount = GetTotalAmount(effectParams);
		float radius = Radius.GetValue(effectParams);
		float expandLoss = ExpandLoss.GetValue(effectParams);
		if (totalAmount == 0 || radius <= 0f)
		{
			return;
		}
		THitInfo hitInfo = GetHitInfo(effectParams);
		SimRoot sim = effectParams.Sim;
		TempList<(int Current, int Starting)> slices = TempList<(int, int)>.Alloc();
		int totalAbsAmount;
		int amountSign;
		Ship anchorShip;
		EffectInfo effectInfo;
		try
		{
			totalAbsAmount = Mathx.Abs(totalAmount);
			amountSign = Mathx.Sign(totalAmount);
			InitSlices(slices, totalAbsAmount, radius, effectParams);
			using (effectParams.Retain())
			{
				anchorShip = effectParams.HitShip;
				effectInfo = new EffectInfo(await DoDelay(Delay.GetValue(effectParams), effectParams.WorldPoint, effectParams.HitShip, sim), slices.Count, sim.Rand.Angle(0f, (float)Math.PI * 2f));
				Time expandDuration = ExpandDuration.GetValue(effectParams);
				if (expandDuration > 0f)
				{
					float expandStartRadius = ExpandStartRadius.GetValue(effectParams);
					float remainingRadius = radius - expandStartRadius;
					float expandIncrement = ExpandIncrement.GetValue(effectParams);
					int extraIncrements = (int)Mathx.Ceiling(remainingRadius / expandIncrement);
					float extraIncrementThickness = remainingRadius / (float)extraIncrements;
					Time interval = expandDuration / extraIncrements;
					for (int i = 0; i <= extraIncrements; i++)
					{
						if (totalAbsAmount <= 0)
						{
							break;
						}
						float maxRadius = extraIncrementThickness * (float)i + expandStartRadius;
						_DoEffect(maxRadius);
						if (!expandLoss.Equals(0f))
						{
							for (int j = 0; j < slices.Count; j++)
							{
								(int Current, int Starting) tuple = slices[j];
								int cur = tuple.Current;
								int starting = tuple.Starting;
								int max = (int)((1f - maxRadius / radius * expandLoss) * (float)starting);
								cur = Mathx.Min(cur, max);
								slices[j] = (cur, starting);
							}
						}
						if (interval > 0f && i < extraIncrements)
						{
							using (sim.Game?.BlockGameSaving())
							{
								Vector2 worldLoc = await DoDelay(interval, effectInfo.WorldLoc, anchorShip, sim);
								effectInfo.WorldLoc = worldLoc;
							}
						}
					}
				}
				else
				{
					_DoEffect(radius);
				}
			}
		}
		finally
		{
			if (slices != null)
			{
				((IDisposable)slices).Dispose();
			}
		}
		void _DoEffect(float maxRadius2)
		{
			using (sim.PushCurrentActionSourcePlayer(effectParams))
			{
				using TempList<TProxy> objects = TempList<TProxy>.Alloc();
				FindAffectedObjects(objects, effectInfo, maxRadius2, effectParams);
				objects.Sort((TProxy obj1, TProxy obj2) => obj1.Distance.CompareTo(obj2.Distance));
				Ship newAnchor = null;
				for (int i2 = 0; i2 < objects.Count; i2++)
				{
					if (totalAbsAmount <= 0)
					{
						break;
					}
					TProxy proxy = objects[i2];
					if (newAnchor == null)
					{
						newAnchor = proxy.AnchorShip;
					}
					int remainingPoints = ((amountSign > 0) ? proxy.RemainingPoints : (proxy.MaxPoints - proxy.RemainingPoints));
					if (remainingPoints > 0)
					{
						int baseAvailablePoints = GetAvailableSlicePoints(slices, proxy.SliceRange);
						float resistance = proxy.GetResistance(in hitInfo);
						if (resistance >= 1f)
						{
							totalAbsAmount -= DrainSlices(baseAvailablePoints, slices, proxy.SliceRange, baseAvailablePoints);
						}
						else
						{
							int availablePoints = (int)((float)baseAvailablePoints * proxy.Absorption);
							int amount = Mathx.Min((int)Mathx.Ceiling((float)remainingPoints / (1f - resistance)), availablePoints);
							if (amount > 0)
							{
								proxy.OnHit(sim, amount * amountSign, in effectInfo, effectParams, in hitInfo);
								totalAbsAmount -= DrainSlices(amount, slices, proxy.SliceRange, baseAvailablePoints);
							}
						}
					}
				}
				if (newAnchor != null)
				{
					anchorShip = newAnchor;
				}
			}
		}
	}

	/// <summary>
	/// Initializes the individual effect slices with their initial point pools.
	/// </summary>
	private void InitSlices(List<(int Current, int Starting)> slices, int totalAmount, float radius, HitEffectParams effectParams)
	{
		int numSlices = Slices?.GetValue(effectParams) ?? ((int)Mathx.Ceiling((float)Math.PI * 2f * radius * 2f));
		int amountRemaining = totalAmount;
		for (int i = numSlices; i > 0; i--)
		{
			int dmg = amountRemaining / i;
			slices.Add((dmg, dmg));
			amountRemaining -= dmg;
		}
	}

	/// <summary>
	/// Returns the total amount of the effect, not taking into consideration the effect scale.
	/// </summary>
	protected abstract int GetTotalAmount(HitEffectParams effectParams);

	/// <summary>
	/// Returns an object that will be passed to the proxy's OnHit() method.
	/// </summary>
	protected abstract THitInfo GetHitInfo(HitEffectParams effectParams);

	/// <summary>
	/// Fills the specified list with all of the objects that could potentially be effected by the explosion.
	/// </summary>
	protected abstract void FindAffectedObjects(List<TProxy> objects, EffectInfo effectInfo, float maxRadius, HitEffectParams effectParams);

	/// <summary>
	/// Returns the range of slices that can hit the specified world-relative circle.
	/// </summary>
	protected Range<int> GetSliceRange(Circle worldCircle, EffectInfo effectInfo)
	{
		if (effectInfo.NumSlices == 1)
		{
			return new Range<int>(0, 0);
		}
		Arc? arc = Arc.FromCircleTangents(in effectInfo.WorldLoc, in worldCircle);
		if (arc.HasValue)
		{
			return GetSliceRange(arc.Value, effectInfo);
		}
		return new Range<int>(0, effectInfo.NumSlices - 1);
	}

	/// <summary>
	/// Returns the range of slices that can hit the specified world-relative rect.
	/// </summary>
	protected Range<int> GetSliceRange(RotRect worldRect, EffectInfo effectInfo)
	{
		if (effectInfo.NumSlices == 1)
		{
			return new Range<int>(0, 0);
		}
		if (worldRect.Contains(in effectInfo.WorldLoc))
		{
			return new Range<int>(0, effectInfo.NumSlices - 1);
		}
		Arc arc = new Arc(effectInfo.WorldLoc.DirectionTo(worldRect.Corner1), Angle.Zero);
		arc = Arc.BoundArcs(Arc.BoundArcs(Arc.BoundArcs(in arc, new Arc(effectInfo.WorldLoc.DirectionTo(worldRect.Corner2), Angle.Zero)), new Arc(effectInfo.WorldLoc.DirectionTo(worldRect.Corner3), Angle.Zero)), new Arc(effectInfo.WorldLoc.DirectionTo(worldRect.Corner4), Angle.Zero));
		return GetSliceRange(arc, effectInfo);
	}

	/// <summary>
	/// Returns the range of slices that can hit the specified world-relative segment.
	/// </summary>
	protected Range<int> GetSliceRange(Segment worldSeg, EffectInfo effectInfo)
	{
		if (effectInfo.NumSlices == 1)
		{
			return new Range<int>(0, 0);
		}
		if (worldSeg.Contains(in effectInfo.WorldLoc))
		{
			return new Range<int>(0, effectInfo.NumSlices - 1);
		}
		Arc arc = Arc.BoundArcs(new Arc(effectInfo.WorldLoc.DirectionTo(in worldSeg.Point1), Angle.Zero), new Arc(effectInfo.WorldLoc.DirectionTo(in worldSeg.Point2), Angle.Zero));
		return GetSliceRange(arc, effectInfo);
	}

	/// <summary>
	/// Returns the range of slices that can hit the specified world-relative point.
	/// </summary>
	protected Range<int> GetSliceRange(Vector2 worldPoint, EffectInfo effectInfo)
	{
		if (effectInfo.NumSlices == 1)
		{
			return new Range<int>(0, 0);
		}
		if (worldPoint == effectInfo.WorldLoc)
		{
			return new Range<int>(0, effectInfo.NumSlices - 1);
		}
		float a = (float)effectInfo.WorldLoc.DirectionTo(in worldPoint) + effectInfo.SliceOffset;
		int slice = (int)(a / ((float)Math.PI * 2f) * (float)effectInfo.NumSlices);
		return new Range<int>(slice);
	}

	/// <summary>
	/// Returns the range of slices that can hit the specified world-relative arc.
	/// </summary>
	private static Range<int> GetSliceRange(Arc arc, EffectInfo effectInfo)
	{
		float a1 = (float)arc.NearEdge + effectInfo.SliceOffset;
		float a2 = (float)arc.NearEdge + (float)arc.Width + effectInfo.SliceOffset;
		int min = (int)(a1 / ((float)Math.PI * 2f) * (float)effectInfo.NumSlices);
		int max = (int)(a2 / ((float)Math.PI * 2f) * (float)effectInfo.NumSlices);
		if (max - min == effectInfo.NumSlices)
		{
			max--;
		}
		return new Range<int>(min, max);
	}

	/// <summary>
	/// Returns the total points that are available in the specified range of slices.
	/// </summary>
	private static int GetAvailableSlicePoints(List<(int Current, int Starting)> slices, Range<int> sliceRange)
	{
		int total = 0;
		for (int index = sliceRange.Min; index <= sliceRange.Max; index++)
		{
			total += slices[Mathx.Wrap(index, 0, slices.Count - 1)].Current;
		}
		return total;
	}

	/// <summary>
	/// Drains the specified amount of points from the specified slices, subtracting their remaining points.
	/// </summary>
	private static int DrainSlices(int points, List<(int Current, int Starting)> slices, Range<int> sliceRange, int totalAvailableSlicePoints)
	{
		int ret = 0;
		for (int index = sliceRange.Min; index <= sliceRange.Max; index++)
		{
			if (totalAvailableSlicePoints <= 0)
			{
				break;
			}
			int i = Mathx.Wrap(index, 0, slices.Count - 1);
			(int Current, int Starting) tuple = slices[i];
			int sliceRemainingDmg = tuple.Current;
			int sliceStartingDmg = tuple.Starting;
			float sliceProportion = (float)sliceRemainingDmg / (float)totalAvailableSlicePoints;
			int sliceDmg = Mathx.Min((int)Mathx.Ceiling((float)points * sliceProportion), sliceRemainingDmg);
			slices[i] = (sliceRemainingDmg - sliceDmg, sliceStartingDmg);
			points -= sliceDmg;
			totalAvailableSlicePoints -= sliceRemainingDmg;
			ret += sliceDmg;
		}
		return ret;
	}
}
