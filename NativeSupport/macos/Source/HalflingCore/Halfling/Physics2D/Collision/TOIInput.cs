using Halfling.Physics2D.Common;

namespace Halfling.Physics2D.Collision;

/// <summary>
/// Input parameters for CalculateTimeOfImpact
/// </summary>
public class TOIInput
{
	public DistanceProxy ProxyA;

	public DistanceProxy ProxyB;

	public Sweep SweepA;

	public Sweep SweepB;

	public float TMax;
}
