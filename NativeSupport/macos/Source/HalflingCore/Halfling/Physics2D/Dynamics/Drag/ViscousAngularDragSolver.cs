using Halfling.PortableHashing;
using Halfling.Serialization;

namespace Halfling.Physics2D.Dynamics.Drag;

/// <summary>
/// Solves for angular velocity using drag in the form 'dv/dt = -av'
/// </summary>
public class ViscousAngularDragSolver : IAngularDragSolver, IScalarDragSolver
{
	[SerialDerivedType(TypeName = "Viscous")]
	public struct ViscousAngularDragSolverRules : IAngularDragSolverRules
	{
		/// <summary>
		/// The drag velocity coefficient.
		/// 'a' in '-av'.
		/// </summary>
		[Serialize]
		[PortableHash]
		public float Coefficient;

		public IAngularDragSolver CreateAngularDragSolver()
		{
			return new ViscousAngularDragSolver(this);
		}
	}

	public ViscousAngularDragSolverRules Rules { get; }

	public float Coefficient => Rules.Coefficient;

	public float BasisVelocity { get; set; }

	public ViscousAngularDragSolver(float coefficient)
	{
		Rules = new ViscousAngularDragSolverRules
		{
			Coefficient = coefficient
		};
	}

	private ViscousAngularDragSolver(ViscousAngularDragSolverRules rules)
	{
		Rules = rules;
	}

	public float SolveDrag(float timeStep, float initialVelocity)
	{
		float damping = Mathx.Clamp(1f - timeStep * Coefficient, 0f, 1f);
		return (initialVelocity - BasisVelocity) * damping + BasisVelocity;
	}

	public float SolveDrag(float timeStep, float initialVelocity, float dampingStrengthFactor)
	{
		float damping = Mathx.Clamp(1f - timeStep * Coefficient * dampingStrengthFactor, 0f, 1f);
		return (initialVelocity - BasisVelocity) * damping + BasisVelocity;
	}
}
