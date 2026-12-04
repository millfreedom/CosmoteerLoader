namespace Halfling.Particles.Updaters;

/// <summary>
/// Specifies an operation to perform on particle data.
/// </summary>
public enum Operator
{
	/// <summary>
	/// Result = A + B
	/// </summary>
	Add,
	/// <summary>
	/// Result = A + (B * dt)
	/// </summary>
	AddDt,
	/// <summary>
	/// Result = A - B
	/// </summary>
	Subtract,
	/// <summary>
	/// Result = A - (B * dt)
	/// </summary>
	SubtractDt,
	/// <summary>
	/// Result = B - A
	/// </summary>
	InvSubtract,
	/// <summary>
	/// Result = A * B
	/// </summary>
	Multiply,
	/// <summary>
	/// Result = A * (B^dt)
	/// </summary>
	MultiplyPowDt,
	/// <summary>
	/// Result = A / B
	/// </summary>
	Divide,
	/// <summary>
	/// Result = B / A
	/// </summary>
	InvDivide,
	/// <summary>
	/// Result = A % B
	/// </summary>
	Modulus,
	/// <summary>
	/// Result = B % A
	/// </summary>
	InvModulus,
	/// <summary>
	/// Result = min(A, B)
	/// </summary>
	Min,
	/// <summary>
	/// Result = max(A, B)
	/// </summary>
	Max
}
