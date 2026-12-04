using Halfling.Serialization;

namespace Halfling.Physics2D.Dynamics.Drag;

/// <summary>
/// Solves for angular velocity after applying drag.
/// </summary>
[SerialBaseType(Explicit = true, ValueFieldName = "")]
public interface IAngularDragSolver : IScalarDragSolver
{
	/// <summary>
	/// The angular velocity that drag will be applied relative to.
	/// </summary>
	float BasisVelocity { get; set; }

	/// <summary>
	/// Calculates the resultant angular velocity after <paramref name="timeStep" /> seconds of drag are applied to an <paramref name="initialVelocity" />.
	/// </summary>
	float SolveDrag(float timeStep, float initialVelocity);

	/// <summary>
	/// <inheritdoc cref="M:Halfling.Physics2D.Dynamics.Drag.IAngularDragSolver.SolveDrag(System.Single,System.Single)" />
	/// Multiplies the strength of the drag by <paramref name="dampingStrengthFactor" />.
	/// </summary>
	float SolveDrag(float timeStep, float initialVelocity, float dampingStrengthFactor);

	float IScalarDragSolver.SolveScalarDrag(float timeStep, float initialValue)
	{
		return SolveDrag(timeStep, initialValue);
	}

	float IScalarDragSolver.SolveScalarDrag(float timeStep, float initialValue, float dampingStrengthFactor)
	{
		return SolveDrag(timeStep, initialValue, dampingStrengthFactor);
	}
}
