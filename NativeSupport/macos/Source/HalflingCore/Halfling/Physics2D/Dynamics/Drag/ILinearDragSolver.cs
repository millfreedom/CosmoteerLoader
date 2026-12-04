using System.Numerics;
using Halfling.Serialization;

namespace Halfling.Physics2D.Dynamics.Drag;

/// <summary>
/// Solves for linear velocity after applying drag.
/// </summary>
[SerialBaseType(Explicit = true, ValueFieldName = "")]
public interface ILinearDragSolver : IScalarDragSolver
{
	/// <summary>
	/// The velocity that drag will be applied relative to.
	/// </summary>
	Vector2 BasisVelocity { get; set; }

	/// <summary>
	/// Calculates the resultant velocity after <paramref name="timeStep" /> seconds of drag are applied to an <paramref name="initialVelocity" />.
	/// </summary>
	Vector2 SolveDrag(float timeStep, Vector2 initialVelocity);

	/// <summary>
	/// <inheritdoc cref="M:Halfling.Physics2D.Dynamics.Drag.ILinearDragSolver.SolveDrag(System.Single,System.Numerics.Vector2)" />
	/// Multiplies the strength of the drag by <paramref name="dampingStrengthFactor" />.
	/// </summary>
	Vector2 SolveDrag(float timeStep, Vector2 initialVelocity, float dampingStrengthFactor);

	/// <summary>
	/// Calculates the resultant speed after <paramref name="timeStep" /> seconds of drag are applied to an <paramref name="initialSpeed" />.
	/// Assumes the speed is parallel to the <see cref="P:Halfling.Physics2D.Dynamics.Drag.ILinearDragSolver.BasisVelocity" />.
	/// </summary>
	float SolveDrag(float timeStep, float initialSpeed);

	/// <summary>
	/// <inheritdoc cref="M:Halfling.Physics2D.Dynamics.Drag.ILinearDragSolver.SolveDrag(System.Single,System.Single)" />
	/// Multiplies the strength of the drag by <paramref name="dampingStrengthFactor" />.
	/// </summary>
	float SolveDrag(float timeStep, float initialSpeed, float dampingStrengthFactor);

	float IScalarDragSolver.SolveScalarDrag(float timeStep, float initialValue)
	{
		return SolveDrag(timeStep, initialValue);
	}

	float IScalarDragSolver.SolveScalarDrag(float timeStep, float initialValue, float dampingStrengthFactor)
	{
		return SolveDrag(timeStep, initialValue, dampingStrengthFactor);
	}
}
