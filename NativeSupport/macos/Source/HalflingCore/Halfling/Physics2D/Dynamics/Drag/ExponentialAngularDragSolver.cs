using Halfling.PortableHashing;
using Halfling.Serialization;

namespace Halfling.Physics2D.Dynamics.Drag;

/// <summary>
/// Solves for linear velocity using drag in the form 'dv/dt = -av^b'.
/// </summary>
internal class ExponentialAngularDragSolver : BaseExponentialDragSolver, IAngularDragSolver, IScalarDragSolver
{
	[SerialDerivedType(TypeName = "Exponential")]
	public struct ExponentialAngularDragSolverRules : IAngularDragSolverRules
	{
		/// <summary>
		/// The drag velocity coefficient.
		/// 'a' in '-av^b'.
		/// </summary>
		[Serialize]
		[PortableHash]
		public float Coefficient;

		/// <summary>
		/// The drag velocity exponent.
		/// 'b' in '-av^b'.
		/// </summary>
		[Serialize]
		[PortableHash]
		public float Exponent;

		/// <summary>
		/// The minimum amount of damping applied as a factor of the relative velocity.
		/// </summary>
		[Serialize(Optional = true)]
		[PortableHash]
		public float MinDampingCoefficient;

		public IAngularDragSolver CreateAngularDragSolver()
		{
			return new ExponentialAngularDragSolver(this);
		}
	}

	public ExponentialAngularDragSolverRules Rules { get; }

	public float Coefficient => Rules.Coefficient;

	public float Exponent => Rules.Exponent;

	public float MinDampingCoefficient => Rules.MinDampingCoefficient;

	public float BasisVelocity { get; set; }

	public ExponentialAngularDragSolver(float coefficient, float exponent, float minDampingCoefficient)
	{
		Rules = new ExponentialAngularDragSolverRules
		{
			Coefficient = coefficient,
			Exponent = exponent,
			MinDampingCoefficient = minDampingCoefficient
		};
	}

	private ExponentialAngularDragSolver(ExponentialAngularDragSolverRules rules)
	{
		Rules = rules;
	}

	public float SolveDrag(float timeStep, float initialVelocity)
	{
		float relativeVelocity = initialVelocity - BasisVelocity;
		if (relativeVelocity == 0f)
		{
			return initialVelocity;
		}
		return BasisVelocity + relativeVelocity * Mathx.Min(CalculateDamping(timeStep, Mathx.Abs(relativeVelocity)), 1f - MinDampingCoefficient * timeStep);
	}

	public float SolveDrag(float timeStep, float initialVelocity, float dampingStrengthFactor)
	{
		float relativeVelocity = initialVelocity - BasisVelocity;
		if (relativeVelocity == 0f)
		{
			return initialVelocity;
		}
		return BasisVelocity + relativeVelocity * CalculateModifiedDamping(timeStep, relativeVelocity, dampingStrengthFactor);
	}

	private float CalculateModifiedDamping(float timeStep, float relativeVelocity, float dampingStrengthFactor)
	{
		float baseDamping = Mathx.Min(CalculateDamping(timeStep, float.Abs(relativeVelocity)), 1f - MinDampingCoefficient * timeStep);
		if (!dampingStrengthFactor.Equals(1f))
		{
			return 1f - (1f - baseDamping) * dampingStrengthFactor;
		}
		return baseDamping;
	}

	private float CalculateDamping(float timeStep, float relativeSpeed)
	{
		return BaseExponentialDragSolver.CalculateDamping(Coefficient, Exponent, timeStep, relativeSpeed);
	}
}
