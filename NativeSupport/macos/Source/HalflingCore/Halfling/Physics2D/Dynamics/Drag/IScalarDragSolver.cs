namespace Halfling.Physics2D.Dynamics.Drag;

public interface IScalarDragSolver
{
	float SolveScalarDrag(float timeStep, float initialValue);

	float SolveScalarDrag(float timeStep, float initialValue, float dampingStrengthFactor);
}
