using System.Numerics;
using Halfling.PortableHashing;
using Halfling.Serialization;

namespace Halfling.Physics2D.Dynamics.Drag;

/// <summary>
/// Solves for linear velocity using drag in the form 'dv/dt = -av^b'.
/// </summary>
internal class ExponentialLinearDragSolver : BaseExponentialDragSolver, ILinearDragSolver, IScalarDragSolver
{
	[SerialDerivedType(TypeName = "Exponential")]
	public struct ExponentialLinearDragSolverRules : ILinearDragSolverRules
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

		public ILinearDragSolver CreateLinearDragSolver()
		{
			return new ExponentialLinearDragSolver(this);
		}
	}

	public ExponentialLinearDragSolverRules Rules { get; }

	public float Coefficient => Rules.Coefficient;

	public float Exponent => Rules.Exponent;

	public float MinDampingCoefficient => Rules.MinDampingCoefficient;

	public Vector2 BasisVelocity { get; set; }

	public ExponentialLinearDragSolver(float coefficient, float exponent, float minDampingCoefficient)
	{
		Rules = new ExponentialLinearDragSolverRules
		{
			Coefficient = coefficient,
			Exponent = exponent,
			MinDampingCoefficient = minDampingCoefficient
		};
	}

	private ExponentialLinearDragSolver(ExponentialLinearDragSolverRules rules)
	{
		Rules = rules;
	}

	public Vector2 SolveDrag(float timeStep, Vector2 initialVelocity)
	{
		Vector2 relativeVelocity = initialVelocity - BasisVelocity;
		float relativeSpeed = relativeVelocity.Length();
		if (relativeSpeed == 0f)
		{
			return initialVelocity;
		}
		return BasisVelocity + relativeVelocity * Mathx.Min(CalculateDamping(timeStep, relativeSpeed), 1f - MinDampingCoefficient * timeStep);
	}

	public Vector2 SolveDrag(float timeStep, Vector2 initialVelocity, float dampingStrengthFactor)
	{
		Vector2 relativeVelocity = initialVelocity - BasisVelocity;
		float relativeSpeed = relativeVelocity.Length();
		if (relativeSpeed == 0f)
		{
			return initialVelocity;
		}
		float baseFactor = Mathx.Min(CalculateDamping(timeStep, relativeSpeed), 1f - MinDampingCoefficient * timeStep);
		float adjustedFactor = 1f - (1f - baseFactor) * dampingStrengthFactor;
		return BasisVelocity + relativeVelocity * adjustedFactor;
	}

	public float SolveDrag(float timeStep, float initialSpeed)
	{
		float basisSpeed = BasisVelocity.Length();
		float relativeSpeed = initialSpeed - basisSpeed;
		if (relativeSpeed <= 0f)
		{
			return initialSpeed;
		}
		return basisSpeed + relativeSpeed * Mathx.Min(CalculateDamping(timeStep, relativeSpeed), 1f - MinDampingCoefficient * timeStep);
	}

	public float SolveDrag(float timeStep, float initialSpeed, float dampingStrengthFactor)
	{
		float basisSpeed = BasisVelocity.Length();
		float relativeSpeed = initialSpeed - basisSpeed;
		if (relativeSpeed <= 0f)
		{
			return initialSpeed;
		}
		return basisSpeed + relativeSpeed * CalculateModifiedDamping(timeStep, relativeSpeed, dampingStrengthFactor);
	}

	private float CalculateModifiedDamping(float timeStep, float relativeSpeed, float dampingStrengthFactor)
	{
		float baseDamping = Mathx.Min(CalculateDamping(timeStep, relativeSpeed), 1f - MinDampingCoefficient * timeStep);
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
