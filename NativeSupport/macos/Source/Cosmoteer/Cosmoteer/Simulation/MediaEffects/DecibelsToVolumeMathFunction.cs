using Halfling.Audio;
using Halfling.Serialization.ObjectText;
using org.mariuszgromada.math.mxparser;

namespace Cosmoteer.Simulation.MediaEffects;

public class DecibelsToVolumeMathFunction : IMathFunction, FunctionExtension
{
	private float _dB;

	public string Name => "db2vol";

	public int getParametersNumber()
	{
		return 1;
	}

	public void setParameterValue(int parameterIndex, double parameterValue)
	{
		_dB = (float)parameterValue;
	}

	public string getParameterName(int parameterIndex)
	{
		return "dB";
	}

	public double calculate()
	{
		return SoundEffect.DbToVolume(_dB);
	}

	public FunctionExtension clone()
	{
		return new DecibelsToVolumeMathFunction
		{
			_dB = _dB
		};
	}
}
