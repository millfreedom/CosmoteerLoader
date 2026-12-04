using org.mariuszgromada.math.mxparser;

namespace Halfling.Serialization.ObjectText;

public interface IMathFunction : FunctionExtension
{
	string Name { get; }
}
