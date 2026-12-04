namespace Halfling.Physics2D.Dynamics.Drag;

internal abstract class BaseExponentialDragSolver
{
	protected static float CalculateDamping(float coefficient, float exponent, float timeStep, float speed)
	{
		float s = Mathx.Pow((0f - coefficient) * (timeStep - exponent * timeStep) + Mathx.Pow(speed, 1f - exponent), 1f / (1f - exponent));
		return s / speed;
	}
}
