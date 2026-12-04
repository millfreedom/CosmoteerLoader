namespace Halfling.Physics2D.Dynamics.Drag;

public interface IDragFactorSource
{
	float LinearDragFactor { get; }

	float AngularDragFactor { get; }
}
