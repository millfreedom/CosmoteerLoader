using System.Numerics;
using Halfling.PortableHashing;
using Halfling.Serialization;

namespace Halfling.Physics2D.Dynamics.Drag;

/// <summary>
/// Solves for linear velocity using drag in the form 'dv/dt = -av'
/// </summary>
public class ViscousLinearDragSolver : ILinearDragSolver, IScalarDragSolver
{
	[SerialDerivedType(TypeName = "Viscous")]
	public struct ViscousLinearDragSolverRules : ILinearDragSolverRules
	{
		/// <summary>
		/// The drag velocity coefficient.
		/// 'a' in '-av'.
		/// </summary>
		[Serialize]
		[PortableHash]
		public float Coefficient;

		public ILinearDragSolver CreateLinearDragSolver()
		{
			return new ViscousLinearDragSolver(this);
		}
	}

	public ViscousLinearDragSolverRules Rules { get; }

	public float Coefficient => Rules.Coefficient;

	public Vector2 BasisVelocity { get; set; }

	public ViscousLinearDragSolver(float coefficient)
	{
		Rules = new ViscousLinearDragSolverRules
		{
			Coefficient = coefficient
		};
	}

	private ViscousLinearDragSolver(ViscousLinearDragSolverRules rules)
	{
		Rules = rules;
	}

	public Vector2 SolveDrag(float timeStep, Vector2 initialVelocity)
	{
		float damping = Mathx.Clamp(1f - timeStep * Coefficient, 0f, 1f);
		return (initialVelocity - BasisVelocity) * damping + BasisVelocity;
	}

	public Vector2 SolveDrag(float timeStep, Vector2 initialVelocity, float dampingStrengthFactor)
	{
		float damping = Mathx.Clamp(1f - timeStep * Coefficient * dampingStrengthFactor, 0f, 1f);
		return (initialVelocity - BasisVelocity) * damping + BasisVelocity;
	}

	public float SolveDrag(float timeStep, float initialSpeed)
	{
		float basisSpeed = BasisVelocity.Length();
		float relativeSpeed = initialSpeed - basisSpeed;
		if (relativeSpeed <= 0f)
		{
			return initialSpeed;
		}
		float damping = Mathx.Clamp(1f - timeStep * Coefficient, 0f, 1f);
		return relativeSpeed * damping + basisSpeed;
	}

	public float SolveDrag(float timeStep, float initialSpeed, float dampingStrengthFactor)
	{
		float basisSpeed = BasisVelocity.Length();
		float relativeSpeed = initialSpeed - basisSpeed;
		if (relativeSpeed <= 0f)
		{
			return initialSpeed;
		}
		float damping = Mathx.Clamp(1f - timeStep * Coefficient * dampingStrengthFactor, 0f, 1f);
		return relativeSpeed * damping + basisSpeed;
	}
}
