using System;
using System.Numerics;
using System.Runtime.CompilerServices;
using Halfling.Timing;

namespace Halfling;

/// <summary>
/// Contains a variety of mathematical methods that replace and extend those in System.Math and System.MathF.
/// These methods should be deterministic across operating systems on the same CPU architecture.
/// </summary>
public static class Mathx
{
	/// <summary>
	/// The value of PI as a double-precision float.
	/// </summary>
	public const double PI = Math.PI;

	/// <summary>
	/// The value of PI as a single-precision float.
	/// </summary>
	public const float PIf = (float)Math.PI;

	/// <summary>
	/// The value of PI times 2 as a double-precision float.
	/// </summary>
	public const double TwoPI = Math.PI * 2.0;

	/// <summary>
	/// The value of PI times 2 as a single-precision float.
	/// </summary>
	public const float TwoPIf = (float)Math.PI * 2f;

	/// <summary>
	/// The value of PI divided by two as a double-precision float.
	/// </summary>
	public const double HalfPI = Math.PI / 2.0;

	/// <summary>
	/// The value of PI divided by two as a single-precision float.
	/// </summary>
	public const float HalfPIf = (float)Math.PI / 2f;

	/// <summary>
	/// The value of PI as a double-precision float.
	/// </summary>
	public const double InvPI = 1.0 / Math.PI;

	/// <summary>
	/// The value of PI as a single-precision float.
	/// </summary>
	public const float InvPIf = 1f / (float)Math.PI;

	/// <summary>
	/// The value of PI times 2 as a double-precision float.
	/// </summary>
	public const double InvTwoPI = 1.0 / (2.0 * Math.PI);

	/// <summary>
	/// The value of PI times 2 as a single-precision float.
	/// </summary>
	public const float InvTwoPIf = 1f / (2f * (float)Math.PI);

	/// <summary>
	/// The value of PI divided by two as a double-precision float.
	/// </summary>
	public const double InvHalfPI = 2.0 / Math.PI;

	/// <summary>
	/// The value of PI divided by two as a single-precision float.
	/// </summary>
	public const float InvHalfPIf = 2f / (float)Math.PI;

	/// <summary>
	/// The value of E as a double-precision float.
	/// </summary>
	public const double E = Math.E;

	/// <summary>
	/// The value of E as a single-precision float.
	/// </summary>
	public const float Ef = (float)Math.E;

	/// <summary>
	/// The value of Sqrt(2) as a single-precision float.
	/// </summary>
	public const double Sqrt2 = 1.4142135623730951;

	/// <summary>
	/// The value of Sqrt(2) as a single-precision float.
	/// </summary>
	public const float Sqrt2f = 1.4142135f;

	private static readonly int[] init_jk = new int[4] { 3, 4, 4, 6 };

	private static readonly int[] ipio2 = new int[690]
	{
		10680707, 7228996, 1387004, 2578385, 16069853, 12639074, 9804092, 4427841, 16666979, 11263675,
		12935607, 2387514, 4345298, 14681673, 3074569, 13734428, 16653803, 1880361, 10960616, 8533493,
		3062596, 8710556, 7349940, 6258241, 3772886, 3769171, 3798172, 8675211, 12450088, 3874808,
		9961438, 366607, 15675153, 9132554, 7151469, 3571407, 2607881, 12013382, 4155038, 6285869,
		7677882, 13102053, 15825725, 473591, 9065106, 15363067, 6271263, 9264392, 5636912, 4652155,
		7056368, 13614112, 10155062, 1944035, 9527646, 15080200, 6658437, 6231200, 6832269, 16767104,
		5075751, 3212806, 1398474, 7579849, 6349435, 12618859, 4703257, 12806093, 14477321, 2786137,
		12875403, 9837734, 14528324, 13719321, 343717, 16713477, 4161075, 15217346, 14569368, 3308987,
		12795174, 15690526, 6224031, 3809077, 13300351, 1935345, 2199676, 8135786, 16412373, 7810352,
		4406037, 12981429, 10295747, 12764333, 4279596, 6094860, 4619654, 2978275, 10143387, 25139,
		8180404, 9938868, 13980983, 16137943, 1577123, 16545357, 2792804, 11261808, 16284771, 5746810,
		15144215, 5654976, 14276155, 3703975, 13312804, 7834326, 2315354, 12132096, 1772273, 14667289,
		16724383, 6954598, 6379417, 4717484, 14188414, 12018978, 9037874, 6340582, 13485295, 603756,
		13909853, 14147094, 14564184, 9608158, 2630354, 15238696, 5069026, 3328710, 1499912, 13336032,
		5292055, 10952179, 6021144, 3412782, 6427267, 84099, 6000373, 8368301, 15919390, 4409928,
		13854480, 14212522, 4349870, 13525354, 10758154, 11835859, 15902214, 8353628, 8635043, 8928353,
		7893898, 5934255, 12441455, 6530605, 13352948, 15696269, 6799654, 4573781, 3594698, 13805608,
		9265602, 7850258, 1320452, 10176018, 12868036, 4507080, 9548365, 15931136, 11355092, 15026473,
		1103357, 16563712, 13407262, 15650416, 16072211, 8450540, 12838835, 2685127, 9700755, 4092353,
		11733294, 15942923, 10228360, 8069291, 10466606, 12751431, 3093115, 7165196, 9480050, 2090859,
		9882417, 4855417, 14842177, 9035764, 9934056, 8709858, 9908633, 7073160, 3563359, 982459,
		11835976, 7119975, 4354673, 3300749, 12064159, 648636, 2437517, 3765495, 1836336, 68621,
		6817867, 5828140, 9480775, 190324, 2414269, 10911223, 7489646, 15668895, 10917006, 16159156,
		5329873, 15862479, 3381280, 8276981, 6841266, 6242013, 220480, 8358277, 2708053, 12608567,
		1103981, 3295282, 7687259, 13922638, 7230533, 12650763, 6944042, 13985300, 10290983, 5243997,
		14367668, 12941034, 1571207, 8219465, 12199709, 2714006, 11324614, 5510317, 7004816, 9034120,
		5272108, 12493828, 9701239, 7352563, 2620416, 11039210, 4833894, 4055140, 8641943, 9912227,
		16618563, 9209357, 14565681, 10303890, 9203933, 15185687, 3923720, 2832149, 10518620, 9666650,
		9572624, 14215183, 11501676, 4980699, 1019960, 7739481, 1418594, 12307297, 12159431, 12402704,
		324306, 2585929, 16168683, 12264155, 11146250, 3090057, 7766884, 3357449, 1741838, 11156049,
		12755741, 11464111, 1189468, 5096045, 10254893, 9918144, 8601347, 16183305, 9191467, 10039661,
		504889, 1384460, 6013912, 12882677, 4959686, 10865230, 13449127, 3582438, 9736875, 6832861,
		14574361, 15699062, 5409640, 3660796, 11248046, 3216863, 10595840, 14351116, 6704484, 11994605,
		3171625, 12539479, 3866439, 12188010, 15974005, 14652200, 3178667, 16157798, 1428228, 402170,
		1959129, 10793789, 9378647, 642358, 15286862, 10796563, 11871027, 1747696, 11035983, 10863058,
		999179, 13465691, 7797027, 297851, 7477129, 5482182, 14839407, 60399, 5786267, 12049092,
		12215978, 13619062, 1901265, 3010993, 12687756, 7843267, 14305414, 10509815, 16023750, 3141804,
		10153181, 12344383, 7200464, 2082704, 11983658, 3810723, 10137344, 9655213, 284598, 11808041,
		8290379, 10946522, 961142, 10574203, 2757142, 2996188, 16639482, 16702345, 16629385, 7108324,
		16558342, 7372862, 1404549, 16746493, 474664, 3368801, 8788010, 15383885, 11528115, 7237007,
		3762069, 6012721, 4773764, 1498928, 4402631, 3498277, 13529289, 12110640, 16608447, 10616996,
		14969861, 10542426, 4681505, 13767266, 8674489, 4809072, 14702187, 86681, 3626320, 12047646,
		12906803, 6254099, 14954589, 11087493, 12825117, 3551905, 10794760, 13939178, 2225942, 14969231,
		7864103, 8389388, 2965645, 10538319, 10069280, 13869747, 679215, 4389300, 13359633, 13680253,
		12704667, 12392363, 8495818, 6056456, 1529134, 5570599, 15733887, 8783841, 6556436, 9257366,
		14597767, 2817498, 11937131, 3443067, 16708357, 10403769, 5204584, 11020874, 5948495, 12384301,
		9984727, 9816052, 9260301, 10893856, 6248356, 11616020, 9779328, 73932, 8838513, 11984585,
		16081087, 1140045, 7014145, 11317388, 13680818, 4740433, 981790, 12808853, 3868323, 3489984,
		8117254, 13387232, 16394574, 13159126, 4322280, 14574716, 14181531, 3260121, 12818340, 13916279,
		12968809, 1301232, 3947194, 4593734, 6255957, 16104914, 13013614, 6106796, 15549454, 4341276,
		8897633, 15334697, 15980263, 13270050, 3510639, 12967944, 9295871, 14838382, 13041072, 12650643,
		7626108, 11709803, 10317517, 8090174, 6951366, 11128823, 14644009, 12241333, 5308599, 897762,
		2407028, 6323685, 9099380, 2888973, 792705, 9725566, 1452289, 7764639, 12516861, 15680854,
		3571417, 1300972, 12171915, 16553924, 2598961, 12807921, 3589524, 5679320, 11905204, 969935,
		2984210, 3430255, 9000492, 14929561, 12132566, 11165291, 10234430, 13393681, 4852733, 16512225,
		7158670, 2918114, 8705257, 11121916, 13758191, 13186350, 6371631, 4464952, 13162779, 720001,
		6966011, 14162991, 8696915, 9214286, 13378132, 14439722, 14075584, 9836811, 12087322, 6591849,
		6314534, 15618623, 987519, 1160692, 16108540, 2997300, 15645748, 13393384, 6315741, 10194535,
		15676306, 12064713, 10180705, 12343265, 13009745, 1064664, 4747741, 14490669, 10557615, 4598817,
		14152537, 9992921, 12604574, 16418383, 16516694, 11434469, 3547785, 2272568, 14455655, 11200597,
		3679874, 10217418, 10751313, 11613081, 972713, 4719977, 15774309, 10979455, 9915528, 3592697,
		11768353, 4883067, 2215832, 14458688, 5588956, 3831009, 4385639, 14654974, 6280286, 10774395,
		8039610, 10679893, 2328619, 5618241, 552537, 8792609, 8603449, 15131529, 13934309, 4258633,
		15292159, 13242140, 9066949, 2882196, 12960211, 13616399, 11426523, 8832327, 6439813, 3900961,
		9730348, 8872208, 8080426, 1715328, 1228611, 9447048, 8993912, 14992552, 8117221, 12729028,
		15397926, 9070583, 12554765, 2859877, 11637565, 752829, 14438820, 6544679, 14541161, 1676442,
		9775528, 2674280, 11857161, 2137924, 13277262, 6521456, 2325630, 3324175, 9368999, 15160852,
		586017, 2792885, 5078639, 5314981, 11270581, 14081922, 6413718, 144918, 10435268, 10592899,
		7204210, 8031545, 11122818, 6042219, 5973830, 15545344, 7798994, 5633276, 5069057, 8417760
	};

	private static readonly double[] PIo2 = new double[8] { 1.570796251296997, 7.549789415861596E-08, 5.390302529957765E-15, 3.282003415807913E-22, 1.270655753080676E-29, 1.2293330898111133E-36, 2.7337005381646456E-44, 2.1674168387780482E-51 };

	private static readonly double[] atanhi = new double[4]
	{
		0.4636476090008061,
		Math.PI / 4.0,
		0.982793723247329,
		Math.PI / 2.0
	};

	private static readonly float[] atanhif = new float[4] { 0.4636476f, 0.7853981f, 0.9827937f, 1.5707963f };

	private static readonly double[] atanlo = new double[4] { 2.2698777452961687E-17, 3.061616997868383E-17, 1.3903311031230998E-17, 6.123233995736766E-17 };

	private static readonly float[] atanlof = new float[4] { 5.0121582E-09f, 3.7748947E-08f, 3.4473217E-08f, 7.5497894E-08f };

	/// <summary>
	/// Returns the absolute value of the specified number.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static double Abs(double value)
	{
		return Math.Abs(value);
	}

	/// <summary>
	/// Returns the absolute value of the specified number.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static float Abs(float value)
	{
		return Math.Abs(value);
	}

	/// <summary>
	/// Returns the absolute value of the specified number.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static long Abs(long value)
	{
		return Math.Abs(value);
	}

	/// <summary>
	/// Returns the absolute value of the specified number.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static int Abs(int value)
	{
		return Math.Abs(value);
	}

	/// <summary>
	/// Returns the absolute value of the specified number.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static short Abs(short value)
	{
		return Math.Abs(value);
	}

	/// <summary>
	/// Returns the absolute value of the specified number.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static sbyte Abs(sbyte value)
	{
		return Math.Abs(value);
	}

	/// <summary>
	/// Returns the greater of the two specified values.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static double Max(double value1, double value2)
	{
		return Math.Max(value1, value2);
	}

	/// <summary>
	/// Returns the greater of the two specified values.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static float Max(float value1, float value2)
	{
		return Math.Max(value1, value2);
	}

	/// <summary>
	/// Returns the greater of the two specified values.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static long Max(long value1, long value2)
	{
		return Math.Max(value1, value2);
	}

	/// <summary>
	/// Returns the greater of the two specified values.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static ulong Max(ulong value1, ulong value2)
	{
		return Math.Max(value1, value2);
	}

	/// <summary>
	/// Returns the greater of the two specified values.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static int Max(int value1, int value2)
	{
		return Math.Max(value1, value2);
	}

	/// <summary>
	/// Returns the greater of the two specified values.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static uint Max(uint value1, uint value2)
	{
		return Math.Max(value1, value2);
	}

	/// <summary>
	/// Returns the greater of the two specified values.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static short Max(short value1, short value2)
	{
		return Math.Max(value1, value2);
	}

	/// <summary>
	/// Returns the greater of the two specified values.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static ushort Max(ushort value1, ushort value2)
	{
		return Math.Max(value1, value2);
	}

	/// <summary>
	/// Returns the greater of the two specified values.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static byte Max(byte value1, byte value2)
	{
		return Math.Max(value1, value2);
	}

	/// <summary>
	/// Returns the greater of the two specified values.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static sbyte Max(sbyte value1, sbyte value2)
	{
		return Math.Max(value1, value2);
	}

	/// <summary>
	/// Returns whichever of the two specified values have the greatest magnitude.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static double MaxMagnitude(double value1, double value2)
	{
		return Math.MaxMagnitude(value1, value2);
	}

	/// <summary>
	/// Returns whichever of the two specified values have the greatest magnitude.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static float MaxMagnitude(float value1, float value2)
	{
		return MathF.MaxMagnitude(value1, value2);
	}

	/// <summary>
	/// Returns whichever of the two specified values have the greatest magnitude.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static long MaxMagnitude(long value1, long value2)
	{
		if (Abs(value1) < Abs(value2))
		{
			return value2;
		}
		return value1;
	}

	/// <summary>
	/// Returns whichever of the two specified values have the greatest magnitude.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static int MaxMagnitude(int value1, int value2)
	{
		if (Abs(value1) < Abs(value2))
		{
			return value2;
		}
		return value1;
	}

	/// <summary>
	/// Returns whichever of the two specified values have the greatest magnitude.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static short MaxMagnitude(short value1, short value2)
	{
		if (Abs(value1) < Abs(value2))
		{
			return value2;
		}
		return value1;
	}

	/// <summary>
	/// Returns whichever of the two specified values have the greatest magnitude.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static sbyte MaxMagnitude(sbyte value1, sbyte value2)
	{
		if (Abs(value1) < Abs(value2))
		{
			return value2;
		}
		return value1;
	}

	/// <summary>
	/// Returns the lesser of the two specified values.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static double Min(double value1, double value2)
	{
		return Math.Min(value1, value2);
	}

	/// <summary>
	/// Returns the lesser of the two specified values.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static float Min(float value1, float value2)
	{
		return Math.Min(value1, value2);
	}

	/// <summary>
	/// Returns the lesser of the two specified values.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static long Min(long value1, long value2)
	{
		return Math.Min(value1, value2);
	}

	/// <summary>
	/// Returns the lesser of the two specified values.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static ulong Min(ulong value1, ulong value2)
	{
		return Math.Min(value1, value2);
	}

	/// <summary>
	/// Returns the lesser of the two specified values.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static int Min(int value1, int value2)
	{
		return Math.Min(value1, value2);
	}

	/// <summary>
	/// Returns the lesser of the two specified values.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static uint Min(uint value1, uint value2)
	{
		return Math.Min(value1, value2);
	}

	/// <summary>
	/// Returns the lesser of the two specified values.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static short Min(short value1, short value2)
	{
		return Math.Min(value1, value2);
	}

	/// <summary>
	/// Returns the lesser of the two specified values.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static ushort Min(ushort value1, ushort value2)
	{
		return Math.Min(value1, value2);
	}

	/// <summary>
	/// Returns the lesser of the two specified values.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static byte Min(byte value1, byte value2)
	{
		return Math.Min(value1, value2);
	}

	/// <summary>
	/// Returns the lesser of the two specified values.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static sbyte Min(sbyte value1, sbyte value2)
	{
		return Math.Min(value1, value2);
	}

	/// <summary>
	/// Returns whichever of the two specified values have the smallest magnitude.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static double MinMagnitude(double value1, double value2)
	{
		return Math.MinMagnitude(value1, value2);
	}

	/// <summary>
	/// Returns whichever of the two specified values have the smallest magnitude.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static float MinMagnitude(float value1, float value2)
	{
		return MathF.MinMagnitude(value1, value2);
	}

	/// <summary>
	/// Returns whichever of the two specified values have the smallest magnitude.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static long MinMagnitude(long value1, long value2)
	{
		if (Abs(value1) >= Abs(value2))
		{
			return value2;
		}
		return value1;
	}

	/// <summary>
	/// Returns whichever of the two specified values have the smallest magnitude.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static int MinMagnitude(int value1, int value2)
	{
		if (Abs(value1) >= Abs(value2))
		{
			return value2;
		}
		return value1;
	}

	/// <summary>
	/// Returns whichever of the two specified values have the smallest magnitude.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static short MinMagnitude(short value1, short value2)
	{
		if (Abs(value1) >= Abs(value2))
		{
			return value2;
		}
		return value1;
	}

	/// <summary>
	/// Returns whichever of the two specified values have the smallest magnitude.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static sbyte MinMagnitude(sbyte value1, sbyte value2)
	{
		if (Abs(value1) >= Abs(value2))
		{
			return value2;
		}
		return value1;
	}

	/// <summary>
	/// Returns -1, 0, or 1 indicating the sign of the specified number.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static int Sign(double value)
	{
		return Math.Sign(value);
	}

	/// <summary>
	/// Returns -1, 0, or 1 indicating the sign of the specified number.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static int Sign(float value)
	{
		return Math.Sign(value);
	}

	/// <summary>
	/// Returns -1, 0, or 1 indicating the sign of the specified number.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static int Sign(long value)
	{
		return Math.Sign(value);
	}

	/// <summary>
	/// Returns -1, 0, or 1 indicating the sign of the specified number.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static int Sign(int value)
	{
		return Math.Sign(value);
	}

	/// <summary>
	/// Returns -1, 0, or 1 indicating the sign of the specified number.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static int Sign(short value)
	{
		return Math.Sign(value);
	}

	/// <summary>
	/// Returns -1, 0, or 1 indicating the sign of the specified number.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static int Sign(sbyte value)
	{
		return Math.Sign(value);
	}

	/// <summary>
	/// Shifts the specified value's bits to the left or right with looping.
	/// This is always an unsigned shift operation.
	/// </summary>
	/// <param name="value">The value whose bits will be shifted.</param>
	/// <param name="rightShiftBits">The number of bits to shift the value rightwards. Use negative to shift leftwards.</param>
	/// <param name="loopBits">The size of the looping region.</param>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static byte BitShiftWrapped(byte value, int rightShiftBits, int loopBits = 8)
	{
		if (loopBits < 0 || loopBits > 8)
		{
			throw new ArgumentOutOfRangeException("loopBits");
		}
		return (byte)BitShiftWrapped((uint)value, rightShiftBits, loopBits);
	}

	/// <summary>
	/// Shifts the specified value's bits to the left or right with looping.
	/// This is always an unsigned shift operation.
	/// </summary>
	/// <param name="value">The value whose bits will be shifted.</param>
	/// <param name="rightShiftBits">The number of bits to shift the value rightwards. Use negative to shift leftwards.</param>
	/// <param name="loopBits">The size of the looping region.</param>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static sbyte BitShiftWrapped(sbyte value, int rightShiftBits, int loopBits = 8)
	{
		if (loopBits < 0 || loopBits > 8)
		{
			throw new ArgumentOutOfRangeException("loopBits");
		}
		return (sbyte)BitShiftWrapped((uint)value, rightShiftBits, loopBits);
	}

	/// <summary>
	/// Shifts the specified value's bits to the left or right with looping.
	/// This is always an unsigned shift operation.
	/// </summary>
	/// <param name="value">The value whose bits will be shifted.</param>
	/// <param name="rightShiftBits">The number of bits to shift the value rightwards. Use negative to shift leftwards.</param>
	/// <param name="loopBits">The size of the looping region.</param>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static ushort BitShiftWrapped(ushort value, int rightShiftBits, int loopBits = 16)
	{
		if (loopBits < 0 || loopBits > 16)
		{
			throw new ArgumentOutOfRangeException("loopBits");
		}
		return (ushort)BitShiftWrapped((uint)value, rightShiftBits, loopBits);
	}

	/// <summary>
	/// Shifts the specified value's bits to the left or right with looping.
	/// This is always an unsigned shift operation.
	/// </summary>
	/// <param name="value">The value whose bits will be shifted.</param>
	/// <param name="rightShiftBits">The number of bits to shift the value rightwards. Use negative to shift leftwards.</param>
	/// <param name="loopBits">The size of the looping region.</param>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static short BitShiftWrapped(short value, int rightShiftBits, int loopBits = 16)
	{
		if (loopBits < 0 || loopBits > 16)
		{
			throw new ArgumentOutOfRangeException("loopBits");
		}
		return (short)BitShiftWrapped((uint)value, rightShiftBits, loopBits);
	}

	/// <summary>
	/// Shifts the specified value's bits to the left or right with looping.
	/// This is always an unsigned shift operation.
	/// </summary>
	/// <param name="value">The value whose bits will be shifted.</param>
	/// <param name="rightShiftBits">The number of bits to shift the value rightwards. Use negative to shift leftwards.</param>
	/// <param name="loopBits">The size of the looping region.</param>
	public static int BitShiftWrapped(int value, int rightShiftBits, int loopBits = 32)
	{
		return (int)BitShiftWrapped((uint)value, rightShiftBits, loopBits);
	}

	/// <summary>
	/// Shifts the specified value's bits to the left or right with looping.
	/// This is always an unsigned shift operation.
	/// </summary>
	/// <param name="value">The value whose bits will be shifted.</param>
	/// <param name="rightShiftBits">The number of bits to shift the value rightwards. Use negative to shift leftwards.</param>
	/// <param name="loopBits">The size of the looping region.</param>
	public static uint BitShiftWrapped(uint value, int rightShiftBits, int loopBits = 32)
	{
		if (loopBits < 0 || loopBits > 32)
		{
			throw new ArgumentOutOfRangeException("loopBits");
		}
		if (rightShiftBits > 0)
		{
			rightShiftBits = Wrap(rightShiftBits, loopBits);
			uint loopMask = (uint)((1 << loopBits) - 1);
			uint overhangMask = (uint)((1 << rightShiftBits) - 1);
			uint shifted = (value & loopMask) >> rightShiftBits;
			uint overhang = (value & overhangMask) << loopBits - rightShiftBits;
			uint unchanged = value & ~loopMask;
			return shifted | overhang | unchanged;
		}
		if (rightShiftBits < 0)
		{
			int leftShiftBits = Wrap(-rightShiftBits, loopBits);
			uint loopMask2 = (uint)((1 << loopBits) - 1);
			uint overhangMask2 = (uint)((1 << leftShiftBits) - 1 << loopBits - leftShiftBits);
			uint shifted2 = (value << leftShiftBits) & loopMask2;
			uint overhang2 = (value & overhangMask2) >> loopBits - leftShiftBits;
			uint unchanged2 = value & ~loopMask2;
			return shifted2 | overhang2 | unchanged2;
		}
		return value;
	}

	/// <summary>
	/// Shifts the specified value's bits to the left or right with looping.
	/// This is always an unsigned shift operation.
	/// </summary>
	/// <param name="value">The value whose bits will be shifted.</param>
	/// <param name="rightShiftBits">The number of bits to shift the value rightwards. Use negative to shift leftwards.</param>
	/// <param name="loopBits">The size of the looping region.</param>
	public static long BitShiftWrapped(long value, int rightShiftBits, int loopBits = 32)
	{
		return (long)BitShiftWrapped((ulong)value, rightShiftBits, loopBits);
	}

	/// <summary>
	/// Shifts the specified value's bits to the left or right with looping.
	/// This is always an unsigned shift operation.
	/// </summary>
	/// <param name="value">The value whose bits will be shifted.</param>
	/// <param name="rightShiftBits">The number of bits to shift the value rightwards. Use negative to shift leftwards.</param>
	/// <param name="loopBits">The size of the looping region.</param>
	public static ulong BitShiftWrapped(ulong value, int rightShiftBits, int loopBits = 64)
	{
		if (loopBits < 0 || loopBits > 64)
		{
			throw new ArgumentOutOfRangeException("loopBits");
		}
		if (rightShiftBits > 0)
		{
			rightShiftBits = Wrap(rightShiftBits, loopBits);
			ulong loopMask = (uint)((1 << loopBits) - 1);
			ulong overhangMask = (uint)((1 << rightShiftBits) - 1);
			ulong shifted = (value & loopMask) >> rightShiftBits;
			ulong overhang = (value & overhangMask) << loopBits - rightShiftBits;
			ulong unchanged = value & ~loopMask;
			return shifted | overhang | unchanged;
		}
		if (rightShiftBits < 0)
		{
			int leftShiftBits = Wrap(-rightShiftBits, loopBits);
			ulong loopMask2 = (uint)((1 << loopBits) - 1);
			ulong overhangMask2 = (uint)((1 << leftShiftBits) - 1 << loopBits - leftShiftBits);
			ulong shifted2 = (value << leftShiftBits) & loopMask2;
			ulong overhang2 = (value & overhangMask2) >> loopBits - leftShiftBits;
			ulong unchanged2 = value & ~loopMask2;
			return shifted2 | overhang2 | unchanged2;
		}
		return value;
	}

	/// <summary>
	/// Returns 'value' clamped to the inclusive range bounded by 'min' and 'max'.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static double Clamp(double value, double min, double max)
	{
		return Math.Clamp(value, min, max);
	}

	/// <summary>
	/// Returns 'value' clamped to the inclusive 'range'.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static double Clamp(double value, Range<double> range)
	{
		return Clamp(value, range.Min, range.Max);
	}

	/// <summary>
	/// Returns 'value' clamped to the inclusive range bounded by 'min' and 'max'.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static float Clamp(float value, float min, float max)
	{
		return Math.Clamp(value, min, max);
	}

	/// <summary>
	/// Returns 'value' clamped to the inclusive 'range'.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static float Clamp(float value, Range<float> range)
	{
		return Clamp(value, range.Min, range.Max);
	}

	/// <summary>
	/// Returns 'value' clamped to the inclusive range bounded by 'min' and 'max'.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static long Clamp(long value, long min, long max)
	{
		return Math.Clamp(value, min, max);
	}

	/// <summary>
	/// Returns 'value' clamped to the inclusive 'range'.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static long Clamp(long value, Range<long> range)
	{
		return Clamp(value, range.Min, range.Max);
	}

	/// <summary>
	/// Returns 'value' clamped to the inclusive range bounded by 'min' and 'max'.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static ulong Clamp(ulong value, ulong min, ulong max)
	{
		return Math.Clamp(value, min, max);
	}

	/// <summary>
	/// Returns 'value' clamped to the inclusive 'range'.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static ulong Clamp(ulong value, Range<ulong> range)
	{
		return Clamp(value, range.Min, range.Max);
	}

	/// <summary>
	/// Returns 'value' clamped to the inclusive range bounded by 'min' and 'max'.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static int Clamp(int value, int min, int max)
	{
		return Math.Clamp(value, min, max);
	}

	/// <summary>
	/// Returns 'value' clamped to the inclusive 'range'.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static int Clamp(int value, Range<int> range)
	{
		return Clamp(value, range.Min, range.Max);
	}

	/// <summary>
	/// Returns 'value' clamped to the inclusive range bounded by 'min' and 'max'.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static uint Clamp(uint value, uint min, uint max)
	{
		return Math.Clamp(value, min, max);
	}

	/// <summary>
	/// Returns 'value' clamped to the inclusive 'range'.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static uint Clamp(uint value, Range<uint> range)
	{
		return Clamp(value, range.Min, range.Max);
	}

	/// <summary>
	/// Returns 'value' clamped to the inclusive range bounded by 'min' and 'max'.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static short Clamp(short value, short min, short max)
	{
		return Math.Clamp(value, min, max);
	}

	/// <summary>
	/// Returns 'value' clamped to the inclusive 'range'.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static short Clamp(short value, Range<short> range)
	{
		return Clamp(value, range.Min, range.Max);
	}

	/// <summary>
	/// Returns 'value' clamped to the inclusive range bounded by 'min' and 'max'.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static ushort Clamp(ushort value, ushort min, ushort max)
	{
		return Math.Clamp(value, min, max);
	}

	/// <summary>
	/// Returns 'value' clamped to the inclusive 'range'.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static ushort Clamp(ushort value, Range<ushort> range)
	{
		return Clamp(value, range.Min, range.Max);
	}

	/// <summary>
	/// Returns 'value' clamped to the inclusive range bounded by 'min' and 'max'.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static byte Clamp(byte value, byte min, byte max)
	{
		return Math.Clamp(value, min, max);
	}

	/// <summary>
	/// Returns 'value' clamped to the inclusive 'range'.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static byte Clamp(byte value, Range<byte> range)
	{
		return Clamp(value, range.Min, range.Max);
	}

	/// <summary>
	/// Returns 'value' clamped to the inclusive range bounded by 'min' and 'max'.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static sbyte Clamp(sbyte value, sbyte min, sbyte max)
	{
		return Math.Clamp(value, min, max);
	}

	/// <summary>
	/// Returns 'value' clamped to the inclusive 'range'.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static sbyte Clamp(sbyte value, Range<sbyte> range)
	{
		return Clamp(value, range.Min, range.Max);
	}

	/// <summary>
	/// Returns 'value' clamped to the range between 0 and 1 inclusive.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static double Clamp01(double value)
	{
		return Math.Clamp(value, 0.0, 1.0);
	}

	/// <summary>
	/// Returns 'value' clamped to the range between 0 and 1 inclusive.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static float Clamp01(float value)
	{
		return Math.Clamp(value, 0f, 1f);
	}

	/// <summary>
	/// Returns the square root of the specified value.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static double Sqrt(double value)
	{
		return Math.Sqrt(value);
	}

	/// <summary>
	/// Returns the square root of the specified value.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static float Sqrt(float value)
	{
		return MathF.Sqrt(value);
	}

	/// <summary>
	/// Returns the cube root of the specified value.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveOptimization)]
	public static double Cbrt(double value)
	{
		double t = 0.0;
		__extractWords(out int hx, out int low, ref value);
		int sign = hx & int.MinValue;
		hx ^= sign;
		if (hx >= 2146435072)
		{
			return value + value;
		}
		if (hx < 1048576)
		{
			if ((hx | low) == 0)
			{
				return value;
			}
			__setHighWord(ref t, 1129316352);
			t *= value;
			int high = __getHighWord(ref t);
			t = __insertWords(sign | ((high & 0x7FFFFFFF) / 3 + 696219795), 0);
		}
		else
		{
			t = __insertWords(sign | (hx / 3 + 715094163), 0);
		}
		double r = t * t * (t / value);
		t *= 1.87595182427177 + r * (-1.8849797954337717 + r * 1.6214297201053545) + r * r * r * (-0.758397934778766 + r * 0.14599619288661245);
		long bits = BitConverter.DoubleToInt64Bits(t);
		t = BitConverter.Int64BitsToDouble((bits + 2147483648u) & -1073741824);
		double s = t * t;
		r = value / s;
		double w = t + t;
		r = (r - t) / (w + r);
		return t + t * r;
	}

	/// <summary>
	/// Returns the cube root of the specified value.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveOptimization)]
	public static float Cbrt(float value)
	{
		int hx = BitConverter.SingleToInt32Bits(value);
		int sign = hx & int.MinValue;
		hx ^= sign;
		if (hx >= 2139095040)
		{
			return value + value;
		}
		float t;
		if (hx < 8388608)
		{
			if (hx == 0)
			{
				return value;
			}
			t = BitConverter.Int32BitsToSingle(1266679808);
			t *= value;
			int high = BitConverter.SingleToInt32Bits(t);
			t = BitConverter.Int32BitsToSingle(sign | ((high & 0x7FFFFFFF) / 3 + 642849266));
		}
		else
		{
			t = BitConverter.Int32BitsToSingle(sign | (hx / 3 + 709958130));
		}
		double T = t;
		double r = T * T * T;
		T = T * ((double)value + (double)value + r) / ((double)value + r + r);
		r = T * T * T;
		T = T * ((double)value + (double)value + r) / ((double)value + r + r);
		return (float)T;
	}

	/// <summary>
	/// Returns E raised to the specified power.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveOptimization)]
	public static double Exp(double value)
	{
		double hi = 0.0;
		double lo = 0.0;
		int k = 0;
		uint hx = (uint)__getHighWord(ref value);
		int xsb = (int)((hx >> 31) & 1);
		hx &= 0x7FFFFFFF;
		if (hx >= 1082535490)
		{
			if (hx >= 2146435072)
			{
				uint lx = (uint)__getLowWord(ref value);
				if (((hx & 0xFFFFF) | lx) != 0)
				{
					return value + value;
				}
				if (xsb != 0)
				{
					return 0.0;
				}
				return value;
			}
			if (value > 709.782712893384)
			{
				return double.PositiveInfinity;
			}
			if (value < -745.1332191019411)
			{
				return 0.0;
			}
		}
		if (value == 1.0)
		{
			return Math.E;
		}
		double t;
		if (hx > 1071001154)
		{
			if (hx < 1072734898)
			{
				hi = value - ((xsb == 0) ? 0.6931471803691238 : (-0.6931471803691238));
				lo = ((xsb == 0) ? 1.9082149292705877E-10 : (-1.9082149292705877E-10));
				k = 1 - xsb - xsb;
			}
			else
			{
				k = (int)(1.4426950408889634 * value + ((xsb == 0) ? 0.5 : (-0.5)));
				t = k;
				hi = value - t * 0.6931471803691238;
				lo = t * 1.9082149292705877E-10;
			}
			value = hi - lo;
		}
		else if (hx < 1043333120)
		{
			if (1E+300 + value > 1.0)
			{
				return 1.0 + value;
			}
		}
		else
		{
			k = 0;
		}
		t = value * value;
		double twopk = ((k < -1021) ? __insertWords(1072693248 + (k + 1000 << 20), 0) : __insertWords(1072693248 + (k << 20), 0));
		double c = value - t * (0.16666666666666602 + t * (-0.0027777777777015593 + t * (6.613756321437934E-05 + t * (-1.6533902205465252E-06 + t * 4.1381367970572385E-08))));
		if (k == 0)
		{
			return 1.0 - (value * c / (c - 2.0) - value);
		}
		double y = 1.0 - (lo - value * c / (2.0 - c) - hi);
		if (k >= -1021)
		{
			if (k == 1024)
			{
				return y * 2.0 * 8.98846567431158E+307;
			}
			return y * twopk;
		}
		return y * twopk * 9.332636185032189E-302;
	}

	/// <summary>
	/// Returns E raised to the specified power.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveOptimization)]
	public static float Exp(float value)
	{
		float hi = 0f;
		float lo = 0f;
		int k = 0;
		uint hx = (uint)BitConverter.SingleToInt32Bits(value);
		int xsb = (int)((hx >> 31) & 1);
		hx &= 0x7FFFFFFF;
		if (hx >= 1118925336)
		{
			if (hx > 2139095040)
			{
				return value + value;
			}
			if (hx == 2139095040)
			{
				if (xsb != 0)
				{
					return 0f;
				}
				return value;
			}
			if (value > 88.72168f)
			{
				return float.PositiveInfinity;
			}
			if (value < -103.972084f)
			{
				return 0f;
			}
		}
		float t;
		if (hx > 1051816472)
		{
			if (hx < 1065686418)
			{
				hi = value - ((xsb == 0) ? 0.69314575f : (-0.69314575f));
				lo = ((xsb == 0) ? 1.4286068E-06f : (-1.4286068E-06f));
				k = 1 - xsb - xsb;
			}
			else
			{
				k = (int)(1.442695f * value + ((xsb == 0) ? 0.5f : (-0.5f)));
				t = k;
				hi = value - t * 0.69314575f;
				lo = t * 1.4286068E-06f;
			}
			value = hi - lo;
		}
		else if (hx < 956301312)
		{
			if (1E+30f + value > 1f)
			{
				return 1f + value;
			}
		}
		else
		{
			k = 0;
		}
		t = value * value;
		float twopk = ((k < -125) ? BitConverter.Int32BitsToSingle(1065353216 + (k + 100 << 23)) : BitConverter.Int32BitsToSingle(1065353216 + (k << 23)));
		float c = value - t * (0.16666625f + t * -0.0027667333f);
		if (k == 0)
		{
			return 1f - (value * c / (c - 2f) - value);
		}
		float y = 1f - (lo - value * c / (2f - c) - hi);
		if (k >= -125)
		{
			if (k == 128)
			{
				return y * 2f * 1.7014118E+38f;
			}
			return y * twopk;
		}
		return y * twopk * 7.888609E-31f;
	}

	/// <summary>
	/// Return 'value' raised to the power of 'exponent'.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveOptimization)]
	public static double Pow(double value, double exponent)
	{
		__extractWords(out int hx, out int lx, ref value);
		__extractWords(out int hy, out int ly, ref exponent);
		int ix = hx & 0x7FFFFFFF;
		int iy = hy & 0x7FFFFFFF;
		if ((iy | ly) == 0)
		{
			return 1.0;
		}
		if (hx == 1072693248 && lx == 0)
		{
			return 1.0;
		}
		if (ix > 2146435072 || (ix == 2146435072 && lx != 0) || iy > 2146435072 || (iy == 2146435072 && ly != 0))
		{
			return value + 0.0 + (exponent + 0.0);
		}
		int yisint = 0;
		int k;
		int j;
		if (hx < 0)
		{
			if (iy >= 1128267776)
			{
				yisint = 2;
			}
			else if (iy >= 1072693248)
			{
				k = (iy >> 20) - 1023;
				if (k > 20)
				{
					j = ly >> 52 - k;
					if (j << 52 - k == ly)
					{
						yisint = 2 - (j & 1);
					}
				}
				else if (ly == 0)
				{
					j = iy >> 20 - k;
					if (j << 20 - k == iy)
					{
						yisint = 2 - (j & 1);
					}
				}
			}
		}
		double u;
		if (ly == 0)
		{
			switch (iy)
			{
			case 2146435072:
				if (((ix - 1072693248) | lx) == 0)
				{
					return 1.0;
				}
				if (ix >= 1072693248)
				{
					if (hy < 0)
					{
						return 0.0;
					}
					return exponent;
				}
				if (hy >= 0)
				{
					return 0.0;
				}
				return 0.0 - exponent;
			case 1072693248:
				if (hy < 0)
				{
					return 1.0 / value;
				}
				return value;
			}
			switch (hy)
			{
			case 1073741824:
				return value * value;
			case 1074266112:
				return value * value * value;
			case 1074790400:
				u = value * value;
				return u * u;
			case 1071644672:
				if (hx >= 0)
				{
					return Sqrt(value);
				}
				break;
			}
		}
		double ax = Abs(value);
		double z;
		if (lx == 0 && (ix == 2146435072 || ix == 0 || ix == 1072693248))
		{
			z = ax;
			if (hy < 0)
			{
				z = 1.0 / z;
			}
			if (hx < 0)
			{
				if (((ix - 1072693248) | yisint) == 0)
				{
					z = (z - z) / (z - z);
				}
				else if (yisint == 1)
				{
					z = 0.0 - z;
				}
			}
			return z;
		}
		int n = (hx >> 31) + 1;
		if ((n | yisint) == 0)
		{
			return (value - value) / (value - value);
		}
		double s = 1.0;
		if ((n | (yisint - 1)) == 0)
		{
			s = -1.0;
		}
		double t3;
		double p_l;
		double p_h;
		double v;
		double w;
		double t;
		double t2;
		double r;
		if (iy > 1105199104)
		{
			if (iy > 1139802112)
			{
				if (ix <= 1072693247)
				{
					if (hy >= 0)
					{
						return 0.0;
					}
					return double.PositiveInfinity;
				}
				if (ix >= 1072693248)
				{
					if (hy <= 0)
					{
						return 0.0;
					}
					return double.PositiveInfinity;
				}
			}
			if (ix < 1072693247)
			{
				if (hy >= 0)
				{
					return s * 1E-300 * 1E-300;
				}
				return s * 1E+300 * 1E+300;
			}
			if (ix > 1072693248)
			{
				if (hy <= 0)
				{
					return s * 1E-300 * 1E-300;
				}
				return s * 1E+300 * 1E+300;
			}
			t = ax - 1.0;
			w = t * t * (0.5 - t * (1.0 / 3.0 - t * 0.25));
			u = 1.4426950216293335 * t;
			v = t * 1.9259629911266175E-08 - w * 1.4426950408889634;
			t2 = u + v;
			__setLowWord(ref t2, 0);
			t3 = v - (t2 - u);
		}
		else
		{
			n = 0;
			if (ix < 1048576)
			{
				ax *= 9007199254740992.0;
				n -= 53;
				ix = __getHighWord(ref ax);
			}
			n += (ix >> 20) - 1023;
			j = ix & 0xFFFFF;
			ix = j | 0x3FF00000;
			if (j <= 235662)
			{
				k = 0;
			}
			else if (j < 767610)
			{
				k = 1;
			}
			else
			{
				k = 0;
				n++;
				ix -= 1048576;
			}
			__setHighWord(ref ax, ix);
			double bpk = ((k == 0) ? 1.0 : 1.5);
			u = ax - bpk;
			v = 1.0 / (ax + bpk);
			double ss = u * v;
			double s_h = ss;
			__setLowWord(ref s_h, 0);
			double t_h = 0.0;
			__setHighWord(ref t_h, ((ix >> 1) | 0x20000000) + 524288 + (k << 18));
			double t_l = ax - (t_h - bpk);
			double s_l = v * (u - s_h * t_h - s_h * t_l);
			double s2 = ss * ss;
			r = s2 * s2 * (0.5999999999999946 + s2 * (0.4285714285785502 + s2 * (0.33333332981837743 + s2 * (0.272728123808534 + s2 * (0.23066074577556175 + s2 * 0.20697501780033842)))));
			r += s_l * (s_h + ss);
			s2 = s_h * s_h;
			t_h = 3.0 + s2 + r;
			__setLowWord(ref t_h, 0);
			t_l = r - (t_h - 3.0 - s2);
			u = s_h * t_h;
			v = s_l * t_h + t_l * ss;
			p_h = u + v;
			__setLowWord(ref p_h, 0);
			p_l = v - (p_h - u);
			double z_h = 0.9617967009544373 * p_h;
			double dp_lk = ((k == 0) ? 0.0 : 1.350039202129749E-08);
			double z_l = -7.028461650952758E-09 * p_h + p_l * 0.9617966939259756 + dp_lk;
			t = n;
			double dp_hk = ((k == 0) ? 0.0 : 0.5849624872207642);
			t2 = z_h + z_l + dp_hk + t;
			__setLowWord(ref t2, 0);
			t3 = z_l - (t2 - t - dp_hk - z_h);
		}
		double y1 = exponent;
		__setLowWord(ref y1, 0);
		p_l = (exponent - y1) * t2 + exponent * t3;
		p_h = y1 * t2;
		z = p_l + p_h;
		__extractWords(out j, out int i, ref z);
		if (j >= 1083179008)
		{
			if (((j - 1083179008) | i) != 0)
			{
				return s * 1E+300 * 1E+300;
			}
			if (p_l + 8.008566259537294E-17 > z - p_h)
			{
				return s * 1E+300 * 1E+300;
			}
		}
		else if ((j & 0x7FFFFFFF) >= 1083231232)
		{
			if (((j - -1064252416) | i) != 0)
			{
				return s * 1E-300 * 1E-300;
			}
			if (p_l <= z - p_h)
			{
				return s * 1E-300 * 1E-300;
			}
		}
		i = j & 0x7FFFFFFF;
		k = (i >> 20) - 1023;
		n = 0;
		if (i > 1071644672)
		{
			n = j + (1048576 >> k + 1);
			k = ((n & 0x7FFFFFFF) >> 20) - 1023;
			t = 0.0;
			__setHighWord(ref t, n & ~(1048575 >> k));
			n = ((n & 0xFFFFF) | 0x100000) >> 20 - k;
			if (j < 0)
			{
				n = -n;
			}
			p_h -= t;
		}
		t = p_l + p_h;
		__setLowWord(ref t, 0);
		u = t * 0.6931471824645996;
		v = (p_l - (t - p_h)) * 0.6931471805599453 + t * -1.904654299957768E-09;
		z = u + v;
		w = v - (z - u);
		t = z * z;
		t2 = z - t * (0.16666666666666602 + t * (-0.0027777777777015593 + t * (6.613756321437934E-05 + t * (-1.6533902205465252E-06 + t * 4.1381367970572385E-08))));
		r = z * t2 / (t2 - 2.0) - (w + z * w);
		z = 1.0 - (r - z);
		j = __getHighWord(ref z);
		j += n << 20;
		if (j >> 20 <= 0)
		{
			z = __scalbn(z, n);
		}
		else
		{
			__setHighWord(ref z, j);
		}
		return s * z;
	}

	/// <summary>
	/// Return 'value' raised to the power of 'exponent'.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveOptimization)]
	public static float Pow(float value, float exponent)
	{
		int hx = BitConverter.SingleToInt32Bits(value);
		int hy = BitConverter.SingleToInt32Bits(exponent);
		int ix = hx & 0x7FFFFFFF;
		int iy = hy & 0x7FFFFFFF;
		if (iy == 0)
		{
			return 1f;
		}
		if (hx == 1065353216)
		{
			return 1f;
		}
		if (ix > 2139095040 || iy > 2139095040)
		{
			return value + 0f + (exponent + 0f);
		}
		int yisint = 0;
		if (hx < 0)
		{
			if (iy >= 1266679808)
			{
				yisint = 2;
			}
			else if (iy >= 1065353216)
			{
				int k = (iy >> 23) - 127;
				int j = iy >> 23 - k;
				if (j << 23 - k == iy)
				{
					yisint = 2 - (j & 1);
				}
			}
		}
		switch (iy)
		{
		case 2139095040:
			if (ix == 1065353216)
			{
				return 1f;
			}
			if (ix > 1065353216)
			{
				if (hy < 0)
				{
					return 0f;
				}
				return exponent;
			}
			if (hy >= 0)
			{
				return 0f;
			}
			return 0f - exponent;
		case 1065353216:
			if (hy < 0)
			{
				return 1f / value;
			}
			return value;
		default:
		{
			float u;
			switch (hy)
			{
			case 1073741824:
				return value * value;
			case 1077936128:
				return value * value * value;
			case 1082130432:
				u = value * value;
				return u * u;
			case 1056964608:
				if (hx >= 0)
				{
					return Sqrt(value);
				}
				break;
			}
			float ax = Abs(value);
			float z;
			if (ix == 2139095040 || ix == 0 || ix == 1065353216)
			{
				z = ax;
				if (hy < 0)
				{
					z = 1f / z;
				}
				if (hx < 0)
				{
					if (((ix - 1065353216) | yisint) == 0)
					{
						z = (z - z) / (z - z);
					}
					else if (yisint == 1)
					{
						z = 0f - z;
					}
				}
				return z;
			}
			int n = (hx >>> 31) - 1;
			if ((n | yisint) == 0)
			{
				return (value - value) / (value - value);
			}
			float sn = 1f;
			if ((n | (yisint - 1)) == 0)
			{
				sn = -1f;
			}
			float t3;
			float p_l;
			float p_h;
			int k;
			int @is;
			float v;
			float w;
			float t;
			float t2;
			float r;
			int j;
			if (iy > 1291845632)
			{
				if (ix < 1065353208)
				{
					if (hy >= 0)
					{
						return sn * 1E-30f * 1E-30f;
					}
					return sn * 1E+30f * 1E+30f;
				}
				if (ix > 1065353223)
				{
					if (hy <= 0)
					{
						return sn * 1E-30f * 1E-30f;
					}
					return sn * 1E+30f * 1E+30f;
				}
				t = ax - 1f;
				w = t * t * (0.5f - t * (1f / 3f - t * 0.25f));
				u = 1.442688f * t;
				v = t * 7.0526075E-06f - w * 1.442695f;
				t2 = u + v;
				@is = BitConverter.SingleToInt32Bits(t2);
				t2 = BitConverter.Int32BitsToSingle(@is & -4096);
				t3 = v - (t2 - u);
			}
			else
			{
				n = 0;
				if (ix < 8388608)
				{
					ax *= 16777216f;
					n -= 24;
					ix = BitConverter.SingleToInt32Bits(ax);
				}
				n += (ix >> 23) - 127;
				j = ix & 0x7FFFFF;
				ix = j | 0x3F800000;
				if (j <= 1885297)
				{
					k = 0;
				}
				else if (j < 6140887)
				{
					k = 1;
				}
				else
				{
					k = 0;
					n++;
					ix -= 8388608;
				}
				ax = BitConverter.Int32BitsToSingle(ix);
				float bpk = ((k == 0) ? 1f : 1.5f);
				u = ax - bpk;
				v = 1f / (ax + bpk);
				float s = u * v;
				float s_h = s;
				@is = BitConverter.SingleToInt32Bits(s_h);
				s_h = BitConverter.Int32BitsToSingle(@is & -4096);
				@is = ((ix >> 1) & -4096) | 0x20000000;
				float t_h = BitConverter.Int32BitsToSingle(@is + 4194304 + (k << 21));
				float t_l = ax - (t_h - bpk);
				float s_l = v * (u - s_h * t_h - s_h * t_l);
				float s2 = s * s;
				r = s2 * s2 * (0.6f + s2 * (1755f / 4095f + s2 * (1f / 3f + s2 * (0.27272812f + s2 * (0.23066075f + s2 * 0.20697501f)))));
				r += s_l * (s_h + s);
				s2 = s_h * s_h;
				t_h = 3f + s2 + r;
				@is = BitConverter.SingleToInt32Bits(t_h);
				t_h = BitConverter.Int32BitsToSingle(@is & -4096);
				t_l = r - (t_h - 3f - s2);
				u = s_h * t_h;
				v = s_l * t_h + t_l * s;
				p_h = u + v;
				@is = BitConverter.SingleToInt32Bits(p_h);
				p_h = BitConverter.Int32BitsToSingle(@is & -4096);
				p_l = v - (p_h - u);
				float z_h = 985f / 1024f * p_h;
				float dp_lk = ((k == 0) ? 0f : 1.5632208E-06f);
				float z_l = -0.000117368574f * p_h + p_l * 0.9617967f + dp_lk;
				t = n;
				float dp_hk = ((k == 0) ? 0f : (599f / 1024f));
				t2 = z_h + z_l + dp_hk + t;
				@is = BitConverter.SingleToInt32Bits(t2);
				t2 = BitConverter.Int32BitsToSingle(@is & -4096);
				t3 = z_l - (t2 - t - dp_hk - z_h);
			}
			@is = BitConverter.SingleToInt32Bits(exponent);
			float y1 = BitConverter.Int32BitsToSingle(@is & -4096);
			p_l = (exponent - y1) * t2 + exponent * t3;
			p_h = y1 * t2;
			z = p_l + p_h;
			j = BitConverter.SingleToInt32Bits(z);
			if (j > 1124073472)
			{
				return sn * 1E+30f * 1E+30f;
			}
			if (j == 1124073472)
			{
				if (p_l + 4.2995666E-08f > z - p_h)
				{
					return sn * 1E+30f * 1E+30f;
				}
			}
			else
			{
				if ((j & 0x7FFFFFFF) > 1125515264)
				{
					return sn * 1E-30f * 1E-30f;
				}
				if (j == -1021968384 && p_l <= z - p_h)
				{
					return sn * 1E-30f * 1E-30f;
				}
			}
			int i = j & 0x7FFFFFFF;
			k = (i >> 23) - 127;
			n = 0;
			if (i > 1056964608)
			{
				n = j + (8388608 >> k + 1);
				k = ((n & 0x7FFFFFFF) >> 23) - 127;
				t = BitConverter.Int32BitsToSingle(n & ~(8388607 >> k));
				n = ((n & 0x7FFFFF) | 0x800000) >> 23 - k;
				if (j < 0)
				{
					n = -n;
				}
				p_h -= t;
			}
			t = p_l + p_h;
			@is = BitConverter.SingleToInt32Bits(t);
			t = BitConverter.Int32BitsToSingle(@is & -32768);
			u = t * 0.69314575f;
			v = (p_l - (t - p_h)) * 0.6931472f + t * 1.4286065E-06f;
			z = u + v;
			w = v - (z - u);
			t = z * z;
			t2 = z - t * (1f / 6f + t * (-0.0027777778f + t * (6.613756E-05f + t * (-1.6533902E-06f + t * 4.138137E-08f))));
			r = z * t2 / (t2 - 2f) - (w + z * w);
			z = 1f - (r - z);
			j = BitConverter.SingleToInt32Bits(z);
			j += n << 23;
			z = ((j >> 23 > 0) ? BitConverter.Int32BitsToSingle(j) : __scalbnf(z, n));
			return sn * z;
		}
		}
	}

	/// <summary>
	/// If 'value' is not a power of 2, rounds it up to the next power of 2 and returns that value.
	/// Otherwise, returns 'value'.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static int Pow2Ceiling(int value)
	{
		if (value == 0)
		{
			return 1;
		}
		value--;
		value |= value >> 1;
		value |= value >> 2;
		value |= value >> 4;
		value |= value >> 8;
		value |= value >> 16;
		return value + 1;
	}

	/// <summary>
	/// If 'value' is not a power of 2, rounds it up to the next power of 2 and returns that value.
	/// Otherwise, returns 'value'.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static uint Pow2Ceiling(uint value)
	{
		if (value == 0)
		{
			return 1u;
		}
		value--;
		value |= value >> 1;
		value |= value >> 2;
		value |= value >> 4;
		value |= value >> 8;
		value |= value >> 16;
		return value + 1;
	}

	/// <summary>
	/// If 'value' is not a power of 2, rounds it up to the next power of 2 and returns that value.
	/// Otherwise, returns 'value'.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static long Pow2Ceiling(long value)
	{
		if (value == 0L)
		{
			return 1L;
		}
		value--;
		value |= value >> 1;
		value |= value >> 2;
		value |= value >> 4;
		value |= value >> 8;
		value |= value >> 16;
		value |= value >> 32;
		return value + 1;
	}

	/// <summary>
	/// If 'value' is not a power of 2, rounds it up to the next power of 2 and returns that value.
	/// Otherwise, returns 'value'.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static ulong Pow2Ceiling(ulong value)
	{
		if (value == 0L)
		{
			return 1uL;
		}
		value--;
		value |= value >> 1;
		value |= value >> 2;
		value |= value >> 4;
		value |= value >> 8;
		value |= value >> 16;
		value |= value >> 32;
		return value + 1;
	}

	/// <summary>
	/// If 'value' is not a power of 2, rounds it up to the next power of 2 and returns that value.
	/// Otherwise, returns 'value'.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static short Pow2Ceiling(short value)
	{
		if (value == 0)
		{
			return 1;
		}
		value--;
		value = (short)((ushort)value | (ushort)(value >> 1));
		value = (short)((ushort)value | (ushort)(value >> 2));
		value = (short)((ushort)value | (ushort)(value >> 4));
		value = (short)((ushort)value | (ushort)(value >> 8));
		return (short)(value + 1);
	}

	/// <summary>
	/// If 'value' is not a power of 2, rounds it up to the next power of 2 and returns that value.
	/// Otherwise, returns 'value'.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static ushort Pow2Ceiling(ushort value)
	{
		if (value == 0)
		{
			return 1;
		}
		value--;
		value |= (ushort)(value >> 1);
		value |= (ushort)(value >> 2);
		value |= (ushort)(value >> 4);
		value |= (ushort)(value >> 8);
		return (ushort)(value + 1);
	}

	/// <summary>
	/// If 'value' is not a power of 2, rounds it up to the next power of 2 and returns that value.
	/// Otherwise, returns 'value'.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static byte Pow2Ceiling(byte value)
	{
		if (value == 0)
		{
			return 1;
		}
		value--;
		value |= (byte)(value >> 1);
		value |= (byte)(value >> 2);
		value |= (byte)(value >> 4);
		return (byte)(value + 1);
	}

	/// <summary>
	/// If 'value' is not a power of 2, rounds it up to the next power of 2 and returns that value.
	/// Otherwise, returns 'value'.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static sbyte Pow2Ceiling(sbyte value)
	{
		if (value == 0)
		{
			return 1;
		}
		value--;
		value = (sbyte)((byte)value | (byte)(value >> 1));
		value = (sbyte)((byte)value | (byte)(value >> 2));
		value = (sbyte)((byte)value | (byte)(value >> 4));
		return (sbyte)(value + 1);
	}

	/// <summary>
	/// If 'value' is not a power of 2, rounds it down to the next-lowest power of 2 and returns the value.
	/// Otherwise, returns 'value'.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static int Pow2Floor(int value)
	{
		value |= value >> 1;
		value |= value >> 2;
		value |= value >> 4;
		value |= value >> 8;
		value |= value >> 16;
		return value - (value >> 1);
	}

	/// <summary>
	/// If 'value' is not a power of 2, rounds it down to the next-lowest power of 2 and returns the value.
	/// Otherwise, returns 'value'.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static uint Pow2Floor(uint value)
	{
		value |= value >> 1;
		value |= value >> 2;
		value |= value >> 4;
		value |= value >> 8;
		value |= value >> 16;
		return value - (value >> 1);
	}

	/// <summary>
	/// If 'value' is not a power of 2, rounds it down to the next-lowest power of 2 and returns the value.
	/// Otherwise, returns 'value'.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static long Pow2Floor(long value)
	{
		value |= value >> 1;
		value |= value >> 2;
		value |= value >> 4;
		value |= value >> 8;
		value |= value >> 16;
		return value - (value >> 1);
	}

	/// <summary>
	/// If 'value' is not a power of 2, rounds it down to the next-lowest power of 2 and returns the value.
	/// Otherwise, returns 'value'.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static ulong Pow2Floor(ulong value)
	{
		value |= value >> 1;
		value |= value >> 2;
		value |= value >> 4;
		value |= value >> 8;
		value |= value >> 16;
		return value - (value >> 1);
	}

	/// <summary>
	/// If 'value' is not a power of 2, rounds it down to the next-lowest power of 2 and returns the value.
	/// Otherwise, returns 'value'.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static short Pow2Floor(short value)
	{
		value = (short)((ushort)value | (ushort)(value >> 1));
		value = (short)((ushort)value | (ushort)(value >> 2));
		value = (short)((ushort)value | (ushort)(value >> 4));
		value = (short)((ushort)value | (ushort)(value >> 8));
		return (short)(value - (short)(value >> 1));
	}

	/// <summary>
	/// If 'value' is not a power of 2, rounds it down to the next-lowest power of 2 and returns the value.
	/// Otherwise, returns 'value'.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static ushort Pow2Floor(ushort value)
	{
		value |= (ushort)(value >> 1);
		value |= (ushort)(value >> 2);
		value |= (ushort)(value >> 4);
		value |= (ushort)(value >> 8);
		return (ushort)(value - (ushort)(value >> 1));
	}

	/// <summary>
	/// If 'value' is not a power of 2, rounds it down to the next-lowest power of 2 and returns the value.
	/// Otherwise, returns 'value'.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static byte Pow2Floor(byte value)
	{
		value |= (byte)(value >> 1);
		value |= (byte)(value >> 2);
		value |= (byte)(value >> 4);
		return (byte)(value - (byte)(value >> 1));
	}

	/// <summary>
	/// If 'value' is not a power of 2, rounds it down to the next-lowest power of 2 and returns the value.
	/// Otherwise, returns 'value'.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static sbyte Pow2Floor(sbyte value)
	{
		value = (sbyte)((byte)value | (byte)(value >> 1));
		value = (sbyte)((byte)value | (byte)(value >> 2));
		value = (sbyte)((byte)value | (byte)(value >> 4));
		return (sbyte)(value - (sbyte)(value >> 1));
	}

	/// <summary>
	/// Returns whether the specified value is a power of 2.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static bool IsPowerOf2(int value)
	{
		if (value != 0)
		{
			return (value & (value - 1)) == 0;
		}
		return false;
	}

	/// <summary>
	/// Returns whether the specified value is a power of 2.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static bool IsPowerOf2(uint value)
	{
		if (value != 0)
		{
			return (value & (value - 1)) == 0;
		}
		return false;
	}

	/// <summary>
	/// Returns whether the specified value is a power of 2.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static bool IsPowerOf2(long value)
	{
		if (value != 0L)
		{
			return (value & (value - 1)) == 0;
		}
		return false;
	}

	/// <summary>
	/// Returns whether the specified value is a power of 2.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static bool IsPowerOf2(ulong value)
	{
		if (value != 0L)
		{
			return (value & (value - 1)) == 0;
		}
		return false;
	}

	/// <summary>
	/// Returns whether the specified value is a power of 2.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static bool IsPowerOf2(short value)
	{
		if (value != 0)
		{
			return (value & (value - 1)) == 0;
		}
		return false;
	}

	/// <summary>
	/// Returns whether the specified value is a power of 2.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static bool IsPowerOf2(ushort value)
	{
		if (value != 0)
		{
			return (value & (value - 1)) == 0;
		}
		return false;
	}

	/// <summary>
	/// Returns whether the specified value is a power of 2.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static bool IsPowerOf2(byte value)
	{
		if (value != 0)
		{
			return (value & (value - 1)) == 0;
		}
		return false;
	}

	/// <summary>
	/// Returns whether the specified value is a power of 2.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static bool IsPowerOf2(sbyte value)
	{
		if (value != 0)
		{
			return (value & (value - 1)) == 0;
		}
		return false;
	}

	[MethodImpl(MethodImplOptions.AggressiveInlining | MethodImplOptions.AggressiveOptimization)]
	private static double __kernel_sin(double x, double y, int iy)
	{
		double z = x * x;
		double w = z * z;
		double r = 0.00833333333332249 + z * (-0.0001984126982985795 + z * 2.7557313707070068E-06) + z * w * (-2.5050760253406863E-08 + z * 1.58969099521155E-10);
		double v = z * x;
		if (iy == 0)
		{
			return x + v * (-0.16666666666666632 + z * r);
		}
		return x - (z * (0.5 * y - v * r) - y - v * -0.16666666666666632);
	}

	[MethodImpl(MethodImplOptions.AggressiveInlining | MethodImplOptions.AggressiveOptimization)]
	private static float __kernel_sindf(double x)
	{
		double z = x * x;
		double w = z * z;
		double r = -0.00019839334836096632 + z * 2.718311493989822E-06;
		double s = z * x;
		return (float)(x + s * (-0.16666666641626524 + z * 0.008333329385889463) + s * w * r);
	}

	[MethodImpl(MethodImplOptions.AggressiveInlining | MethodImplOptions.AggressiveOptimization)]
	private static double __kernel_cos(double x, double y)
	{
		double z = x * x;
		double w = z * z;
		double r = z * (0.0416666666666666 + z * (-0.001388888888887411 + z * 2.480158728947673E-05)) + w * w * (-2.7557314351390663E-07 + z * (2.087572321298175E-09 + z * -1.1359647557788195E-11));
		double hz = 0.5 * z;
		w = 1.0 - hz;
		return w + (1.0 - w - hz + (z * r - x * y));
	}

	[MethodImpl(MethodImplOptions.AggressiveInlining | MethodImplOptions.AggressiveOptimization)]
	private static float __kernel_cosdf(double x)
	{
		double z = x * x;
		double w = z * z;
		double r = -0.001388676377460993 + z * 2.439044879627741E-05;
		return (float)(1.0 + z * -0.499999997251031 + w * 0.04166662332373906 + w * z * r);
	}

	[MethodImpl(MethodImplOptions.AggressiveInlining | MethodImplOptions.AggressiveOptimization)]
	private static void __kernel_sincos(double x, double y, int iy, out double k_s, out double k_c)
	{
		double z = x * x;
		double w = z * z;
		double r = z * (0.0416666666666666 + z * (-0.001388888888887411 + z * 2.480158728947673E-05)) + w * w * (-2.7557314351390663E-07 + z * (2.087572321298175E-09 + z * -1.1359647557788195E-11));
		double hz = 0.5 * z;
		double v = 1.0 - hz;
		k_c = v + (1.0 - v - hz + (z * r - x * y));
		r = 0.00833333333332249 + z * (-0.0001984126982985795 + z * 2.7557313707070068E-06) + z * w * (-2.5050760253406863E-08 + z * 1.58969099521155E-10);
		v = z * x;
		if (iy == 0)
		{
			k_s = x + v * (-0.16666666666666632 + z * r);
		}
		else
		{
			k_s = x - (z * (0.5 * y - v * r) - y - v * -0.16666666666666632);
		}
	}

	[MethodImpl(MethodImplOptions.AggressiveInlining | MethodImplOptions.AggressiveOptimization)]
	private static void __kernel_sincosdf(double x, out float s, out float c)
	{
		double z = x * x;
		double w = z * z;
		double r = -0.001388676377460993 + z * 2.439044879627741E-05;
		double k_c = 1.0 + z * -0.499999997251031 + w * 0.04166662332373906 + w * z * r;
		r = -0.00019839334836096632 + z * 2.718311493989822E-06;
		double v = z * x;
		double k_s = x + v * (-0.16666666641626524 + z * 0.008333329385889463) + v * w * r;
		c = (float)k_c;
		s = (float)k_s;
	}

	[MethodImpl(MethodImplOptions.AggressiveInlining | MethodImplOptions.AggressiveOptimization)]
	private static double __kernel_tan(double x, double y, int iy)
	{
		int hx = __getHighWord(ref x);
		int ix = hx & 0x7FFFFFFF;
		double w;
		double z;
		if (ix >= 1072010280)
		{
			if (hx < 0)
			{
				x = 0.0 - x;
				y = 0.0 - y;
			}
			z = Math.PI / 4.0 - x;
			w = 3.061616997868383E-17 - y;
			x = z + w;
			y = 0.0;
		}
		z = x * x;
		w = z * z;
		double r = 0.13333333333320124 + w * (0.021869488294859542 + w * (0.0035920791075913124 + w * (0.0005880412408202641 + w * (7.817944429395571E-05 + w * -1.8558637485527546E-05))));
		double v = z * (0.05396825397622605 + w * (0.0088632398235993 + w * (0.0014562094543252903 + w * (0.0002464631348184699 + w * (7.140724913826082E-05 + w * 2.590730518636337E-05)))));
		double s = z * x;
		r = y + z * (s * (r + v) + y);
		r += 0.3333333333333341 * s;
		w = x + r;
		if (ix >= 1072010280)
		{
			v = iy;
			return (double)(1 - ((hx >> 30) & 2)) * (v - 2.0 * (x - (w * w / (w + v) - r)));
		}
		if (iy == 1)
		{
			return w;
		}
		z = w;
		__setLowWord(ref z, 0);
		v = r - (z - x);
		double a;
		double t = (a = -1.0 / w);
		__setLowWord(ref t, 0);
		s = 1.0 + t * z;
		return t + a * (s + t * v);
	}

	[MethodImpl(MethodImplOptions.AggressiveInlining | MethodImplOptions.AggressiveOptimization)]
	private static float __kernel_tandf(double x, int iy)
	{
		double z = x * x;
		double r = 0.002974357433599673 + z * 0.009465647849436732;
		double t = 0.05338123784456704 + z * 0.024528318116654728;
		double w = z * z;
		double s = z * x;
		double u = 0.3333313950307914 + z * 0.13339200271297674;
		r = x + s * u + s * w * (t + w * r);
		if (iy == 1)
		{
			return (float)r;
		}
		return (float)(-1.0 / r);
	}

	[MethodImpl(MethodImplOptions.AggressiveOptimization)]
	private unsafe static int __ieee754_rem_pio2(double x, out double y0, out double y1)
	{
		int hx = __getHighWord(ref x);
		int ix = hx & 0x7FFFFFFF;
		int n;
		int i;
		if (ix <= 1074752122)
		{
			if ((ix & 0xFFFFF) != 598523)
			{
				double z;
				if (ix <= 1073928572)
				{
					if (hx > 0)
					{
						z = x - 1.5707963267341256;
						y0 = z - 6.077100506506192E-11;
						y1 = z - y0 - 6.077100506506192E-11;
						return 1;
					}
					z = x + 1.5707963267341256;
					y0 = z + 6.077100506506192E-11;
					y1 = z - y0 + 6.077100506506192E-11;
					return -1;
				}
				if (hx > 0)
				{
					z = x - 3.1415926534682512;
					y0 = z - 1.2154201013012384E-10;
					y1 = z - y0 - 1.2154201013012384E-10;
					return 2;
				}
				z = x + 3.1415926534682512;
				y0 = z + 1.2154201013012384E-10;
				y1 = z - y0 + 1.2154201013012384E-10;
				return -2;
			}
		}
		else if (ix <= 1075594811)
		{
			if (ix <= 1075183036)
			{
				if (ix != 1074977148)
				{
					double z;
					if (hx > 0)
					{
						z = x - 4.712388980202377;
						y0 = z - 1.8231301519518578E-10;
						y1 = z - y0 - 1.8231301519518578E-10;
						return 3;
					}
					z = x + 4.712388980202377;
					y0 = z + 1.8231301519518578E-10;
					y1 = z - y0 + 1.8231301519518578E-10;
					return -3;
				}
			}
			else if (ix != 1075388923)
			{
				double z;
				if (hx > 0)
				{
					z = x - 6.2831853069365025;
					y0 = z - 2.430840202602477E-10;
					y1 = z - y0 - 2.430840202602477E-10;
					return 4;
				}
				z = x + 6.2831853069365025;
				y0 = z + 2.430840202602477E-10;
				y1 = z - y0 + 2.430840202602477E-10;
				return -4;
			}
		}
		else if (ix >= 1094263291)
		{
			if (ix >= 2146435072)
			{
				y0 = (y1 = x - x);
				return 0;
			}
			int low = __getLowWord(ref x);
			int e0 = (ix >> 20) - 1046;
			double z = __insertWords(ix - (e0 << 20), low);
			double* txy = stackalloc double[5];
			double* tx = txy;
			for (i = 0; i < 2; i++)
			{
				tx[i] = (int)z;
				z = (z - tx[i]) * 16777216.0;
			}
			tx[2] = z;
			int nx = 3;
			while (tx[nx - 1] == 0.0)
			{
				nx--;
			}
			double* ty = txy + 3;
			n = __kernel_rem_pio2(tx, ty, e0, nx, 1);
			if (hx < 0)
			{
				y0 = 0.0 - *ty;
				y1 = 0.0 - ty[1];
				return -n;
			}
			y0 = *ty;
			y1 = ty[1];
			return n;
		}
		double fn = x * (2.0 / Math.PI) + 6755399441055744.0;
		fn -= 6755399441055744.0;
		n = (int)fn;
		double r = x - fn * 1.5707963267341256;
		double w = fn * 6.077100506506192E-11;
		int j = ix >> 20;
		y0 = r - w;
		int high = __getHighWord(ref y0);
		i = j - ((high >> 20) & 0x7FF);
		if (i > 16)
		{
			double t = r;
			w = fn * 6.077100506303966E-11;
			r = t - w;
			w = fn * 2.0222662487959506E-21 - (t - r - w);
			y0 = r - w;
			high = __getHighWord(ref y0);
			i = j - ((high >> 20) & 0x7FF);
			if (i > 49)
			{
				t = r;
				w = fn * 2.0222662487111665E-21;
				r = t - w;
				w = fn * 8.4784276603689E-32 - (t - r - w);
				y0 = r - w;
			}
		}
		y1 = r - y0 - w;
		return n;
	}

	[MethodImpl(MethodImplOptions.AggressiveOptimization)]
	private unsafe static int __ieee754_rem_pio2f(float x, out double y)
	{
		int hx = BitConverter.SingleToInt32Bits(x);
		int ix = hx & 0x7FFFFFFF;
		int n;
		if (ix < 1305022427)
		{
			double fn = (double)x * (2.0 / Math.PI) + 6755399441055744.0;
			fn -= 6755399441055744.0;
			n = (int)fn;
			double r = (double)x - fn * 1.5707963109016418;
			double w = fn * 1.5893254773528196E-08;
			y = r - w;
			return n;
		}
		if (ix >= 2139095040)
		{
			y = x - x;
			return 0;
		}
		int e0 = (ix >> 23) - 150;
		float z = BitConverter.Int32BitsToSingle(ix - (e0 << 23));
		double tx = z;
		double ty = default;
		n = __kernel_rem_pio2(&tx, &ty, e0, 1, 0);
		if (hx < 0)
		{
			y = 0.0 - ty;
			return -n;
		}
		y = ty;
		return n;
	}

	/// <summary>
	/// PI/2 remainder kernel function.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveOptimization)]
	private unsafe static int __kernel_rem_pio2(double* x, double* y, int e0, int nx, int prec)
	{
		int* iq = stackalloc int[20];
		double* f = stackalloc double[20];
		double* fq = stackalloc double[20];
		double* q = stackalloc double[20];
		int jk = init_jk[prec];
		int jp = jk;
		int jx = nx - 1;
		int jv = (e0 - 3) / 24;
		if (jv < 0)
		{
			jv = 0;
		}
		int q2 = e0 - 24 * (jv + 1);
		int j = jv - jx;
		int m = jx + jk;
		int i = 0;
		while (i <= m)
		{
			f[i] = ((j < 0) ? 0.0 : ((double)ipio2[j]));
			i++;
			j++;
		}
		double fw;
		for (i = 0; i <= jk; i++)
		{
			j = 0;
			fw = 0.0;
			for (; j <= jx; j++)
			{
				fw += x[j] * f[jx + i - j];
			}
			q[i] = fw;
		}
		int jz = jk;
		int n;
		int ih;
		double z;
		while (true)
		{
			i = 0;
			j = jz;
			z = q[jz];
			while (j > 0)
			{
				fw = (int)(5.960464477539063E-08 * z);
				iq[i] = (int)(z - 16777216.0 * fw);
				z = q[j - 1] + fw;
				i++;
				j--;
			}
			z = __scalbn(z, q2);
			z -= 8.0 * Floor(z * 0.125);
			n = (int)z;
			z -= (double)n;
			ih = 0;
			if (q2 > 0)
			{
				i = iq[jz - 1] >> 24 - q2;
				n += i;
				iq[jz - 1] -= i << 24 - q2;
				ih = iq[jz - 1] >> 23 - q2;
			}
			else if (q2 == 0)
			{
				ih = iq[jz - 1] >> 23;
			}
			else if (z >= 0.5)
			{
				ih = 2;
			}
			if (ih > 0)
			{
				n++;
				int carry = 0;
				for (i = 0; i < jz; i++)
				{
					j = iq[i];
					if (carry == 0)
					{
						if (j != 0)
						{
							carry = 1;
							iq[i] = 16777216 - j;
						}
					}
					else
					{
						iq[i] = 16777215 - j;
					}
				}
				switch (q2)
				{
				case 1:
					iq[jz - 1] &= 8388607;
					break;
				case 2:
					iq[jz - 1] &= 4194303;
					break;
				}
				if (ih == 2)
				{
					z = 1.0 - z;
					if (carry != 0)
					{
						z -= __scalbn(1.0, q2);
					}
				}
			}
			if (z != 0.0)
			{
				break;
			}
			j = 0;
			for (i = jz - 1; i >= jk; i--)
			{
				j |= iq[i];
			}
			if (j != 0)
			{
				break;
			}
			int k;
			for (k = 1; iq[jk - k] == 0; k++)
			{
			}
			for (i = jz + 1; i <= jz + k; i++)
			{
				f[jx + i] = ipio2[jv + i];
				j = 0;
				fw = 0.0;
				for (; j <= jx; j++)
				{
					fw += x[j] * f[jx + i - j];
				}
				q[i] = fw;
			}
			jz += k;
		}
		if (z == 0.0)
		{
			jz--;
			q2 -= 24;
			while (iq[jz] == 0)
			{
				jz--;
				q2 -= 24;
			}
		}
		else
		{
			z = __scalbn(z, -q2);
			if (z >= 16777216.0)
			{
				fw = (int)(5.960464477539063E-08 * z);
				iq[jz] = (int)(z - 16777216.0 * fw);
				jz++;
				q2 += 24;
				iq[jz] = (int)fw;
			}
			else
			{
				iq[jz] = (int)z;
			}
		}
		fw = __scalbn(1.0, q2);
		for (i = jz; i >= 0; i--)
		{
			q[i] = fw * (double)iq[i];
			fw *= 5.960464477539063E-08;
		}
		for (i = jz; i >= 0; i--)
		{
			fw = 0.0;
			for (int k = 0; k <= jp && k <= jz - i; k++)
			{
				fw += PIo2[k] * q[i + k];
			}
			fq[jz - i] = fw;
		}
		switch (prec)
		{
		case 0:
			fw = 0.0;
			for (i = jz; i >= 0; i--)
			{
				fw += fq[i];
			}
			*y = ((ih == 0) ? fw : (0.0 - fw));
			break;
		case 1:
		case 2:
			fw = 0.0;
			for (i = jz; i >= 0; i--)
			{
				fw += fq[i];
			}
			*y = ((ih == 0) ? fw : (0.0 - fw));
			fw = *fq - fw;
			for (i = 1; i <= jz; i++)
			{
				fw += fq[i];
			}
			y[1] = ((ih == 0) ? fw : (0.0 - fw));
			break;
		case 3:
			for (i = jz; i > 0; i--)
			{
				fw = fq[i - 1] + fq[i];
				fq[i] += fq[i - 1] - fw;
				fq[i - 1] = fw;
			}
			for (i = jz; i > 1; i--)
			{
				fw = fq[i - 1] + fq[i];
				fq[i] += fq[i - 1] - fw;
				fq[i - 1] = fw;
			}
			fw = 0.0;
			for (i = jz; i >= 2; i--)
			{
				fw += fq[i];
			}
			if (ih == 0)
			{
				*y = *fq;
				y[1] = fq[1];
				y[2] = fw;
			}
			else
			{
				*y = 0.0 - *fq;
				y[1] = 0.0 - fq[1];
				y[2] = 0.0 - fw;
			}
			break;
		}
		return n & 7;
	}

	[MethodImpl(MethodImplOptions.AggressiveOptimization)]
	private static double __scalbn(double x, int n)
	{
		__extractWords(out int hx, out int lx, ref x);
		int k = (hx & 0x7FF00000) >> 20;
		if (k == 0)
		{
			if ((lx | (hx & 0x7FFFFFFF)) == 0)
			{
				return x;
			}
			x *= 18014398509481984.0;
			hx = __getHighWord(ref x);
			k = ((hx & 0x7FF00000) >> 20) - 54;
			if (n < -50000)
			{
				return 1E-300 * x;
			}
		}
		if (k == 2047)
		{
			return x + x;
		}
		k += n;
		if (k > 2046)
		{
			return 1E+300 * CopySign(1E+300, x);
		}
		if (k > 0)
		{
			__setHighWord(ref x, (hx & -2146435073) | (k << 20));
			return x;
		}
		if (k <= -54)
		{
			if (n > 50000)
			{
				return 1E+300 * CopySign(1E+300, x);
			}
			return 1E-300 * CopySign(1E-300, x);
		}
		k += 54;
		__setHighWord(ref x, (hx & -2146435073) | (k << 20));
		return x * 5.551115123125783E-17;
	}

	[MethodImpl(MethodImplOptions.AggressiveOptimization)]
	private static float __scalbnf(float x, int n)
	{
		int ix = BitConverter.SingleToInt32Bits(x);
		int k = (ix & 0x7F800000) >> 23;
		if (k == 0)
		{
			if ((ix & 0x7FFFFFFF) == 0)
			{
				return x;
			}
			x *= 33554432f;
			ix = BitConverter.SingleToInt32Bits(x);
			k = ((ix & 0x7F800000) >> 23) - 25;
			if (n < -50000)
			{
				return 1E-30f * x;
			}
		}
		if (k == 255)
		{
			return x + x;
		}
		k += n;
		if (k > 254)
		{
			return 1E+30f * CopySign(1E+30f, x);
		}
		if (k > 0)
		{
			x = BitConverter.Int32BitsToSingle((ix & -2139095041) | (k << 23));
			return x;
		}
		if (k <= -25)
		{
			if (n > 50000)
			{
				return 1E+30f * CopySign(1E+30f, x);
			}
			return 1E-30f * CopySign(1E-30f, x);
		}
		k += 25;
		x = BitConverter.Int32BitsToSingle((ix & -2139095041) | (k << 23));
		return x * 2.9802322E-08f;
	}

	[MethodImpl(MethodImplOptions.AggressiveOptimization)]
	private static double __log1p(double x)
	{
		double f = 0.0;
		double c = 0.0;
		int hu = 0;
		int hx = __getHighWord(ref x);
		int ax = hx & 0x7FFFFFFF;
		int k = 1;
		if (hx < 1071284858)
		{
			if (ax >= 1072693248)
			{
				if (x == -1.0)
				{
					return double.NegativeInfinity;
				}
				return (x - x) / (x - x);
			}
			if (ax < 1042284544)
			{
				if (18014398509481984.0 + x > 0.0 && ax < 1016070144)
				{
					return x;
				}
				return x - x * x * 0.5;
			}
			if (hx > 0 || hx <= -1076707644)
			{
				k = 0;
				f = x;
				hu = 1;
			}
		}
		if (hx >= 2146435072)
		{
			return x + x;
		}
		if (k != 0)
		{
			double u;
			if (hx < 1128267776)
			{
				u = 1.0 + x;
				hu = __getHighWord(ref u);
				k = (hu >> 20) - 1023;
				c = ((k > 0) ? (1.0 - (u - x)) : (x - (u - 1.0)));
				c /= u;
			}
			else
			{
				u = x;
				hu = __getHighWord(ref u);
				k = (hu >> 20) - 1023;
				c = 0.0;
			}
			hu &= 0xFFFFF;
			if (hu < 434334)
			{
				__setHighWord(ref u, hu | 0x3FF00000);
			}
			else
			{
				k++;
				__setHighWord(ref u, hu | 0x3FE00000);
				hu = 1048576 - hu >> 2;
			}
			f = u - 1.0;
		}
		double hfsq = 0.5 * f * f;
		double R;
		if (hu == 0)
		{
			if (f == 0.0)
			{
				if (k == 0)
				{
					return 0.0;
				}
				c += (double)k * 1.9082149292705877E-10;
				return (double)k * 0.6931471803691238 + c;
			}
			R = hfsq * (1.0 - 2.0 / 3.0 * f);
			if (k == 0)
			{
				return f - R;
			}
			return (double)k * 0.6931471803691238 - (R - ((double)k * 1.9082149292705877E-10 + c) - f);
		}
		double s = f / (2.0 + f);
		double z = s * s;
		R = z * (0.6666666666666735 + z * (0.3999999999940942 + z * (0.2857142874366239 + z * (0.22222198432149784 + z * (0.1818357216161805 + z * (0.15313837699209373 + z * 0.14798198605116586))))));
		if (k == 0)
		{
			return f - (hfsq - s * (hfsq + R));
		}
		return (double)k * 0.6931471803691238 - (hfsq - (s * (hfsq + R) + ((double)k * 1.9082149292705877E-10 + c)) - f);
	}

	[MethodImpl(MethodImplOptions.AggressiveOptimization)]
	private static float __log1pf(float x)
	{
		float f = 0f;
		float c = 0f;
		int hu = 0;
		int hx = BitConverter.SingleToInt32Bits(x);
		int ax = hx & 0x7FFFFFFF;
		int k = 1;
		if (hx < 1054086096)
		{
			if (ax >= 1065353216)
			{
				if (x == -1f)
				{
					return float.NegativeInfinity;
				}
				return (x - x) / (x - x);
			}
			if (ax < 939524096)
			{
				if (33554432f + x > 0f && ax < 864026624)
				{
					return x;
				}
				return x - x * x * 0.5f;
			}
			if (hx > 0 || hx <= -1097468391)
			{
				k = 0;
				f = x;
				hu = 1;
			}
		}
		if (hx >= 2139095040)
		{
			return x + x;
		}
		if (k != 0)
		{
			float u;
			if (hx < 1509949440)
			{
				u = 1f + x;
				hu = BitConverter.SingleToInt32Bits(u);
				k = (hu >> 23) - 127;
				c = ((k > 0) ? (1f - (u - x)) : (x - (u - 1f)));
				c /= u;
			}
			else
			{
				u = x;
				hu = BitConverter.SingleToInt32Bits(u);
				k = (hu >> 23) - 127;
				c = 0f;
			}
			hu &= 0x7FFFFF;
			if (hu < 3474676)
			{
				u = BitConverter.Int32BitsToSingle(hu | 0x3F800000);
			}
			else
			{
				k++;
				u = BitConverter.Int32BitsToSingle(hu | 0x3F000000);
				hu = 8388608 - hu >> 2;
			}
			f = u - 1f;
		}
		float hfsq = 0.5f * f * f;
		float R;
		if (hu == 0)
		{
			if (f == 0f)
			{
				if (k == 0)
				{
					return 0f;
				}
				c += (float)k * 9.058001E-06f;
				return (float)k * 0.6931381f + c;
			}
			R = hfsq * (1f - 2f / 3f * f);
			if (k == 0)
			{
				return f - R;
			}
			return (float)k * 0.6931381f - (R - ((float)k * 9.058001E-06f + c) - f);
		}
		float s = f / (2f + f);
		float z = s * s;
		R = z * (2f / 3f + z * (0.4f + z * (0.2857143f + z * (0.22222199f + z * (0.18183573f + z * (0.15313838f + z * 0.14798199f))))));
		if (k == 0)
		{
			return f - (hfsq - s * (hfsq + R));
		}
		return (float)k * 0.6931381f - (hfsq - (s * (hfsq + R) + ((float)k * 9.058001E-06f + c)) - f);
	}

	[MethodImpl(MethodImplOptions.AggressiveInlining | MethodImplOptions.AggressiveOptimization)]
	private static double __k_log1p(double f)
	{
		double s = f / (2.0 + f);
		double z = s * s;
		double w = z * z;
		double t1 = w * (0.3999999999940942 + w * (0.22222198432149784 + w * 0.15313837699209373));
		double t2 = z * (0.6666666666666735 + w * (0.2857142874366239 + w * (0.1818357216161805 + w * 0.14798198605116586)));
		double R = t2 + t1;
		double hfsq = 0.5 * f * f;
		return s * (hfsq + R);
	}

	[MethodImpl(MethodImplOptions.AggressiveInlining | MethodImplOptions.AggressiveOptimization)]
	private static float __k_log1pf(float f)
	{
		float s = f / (2f + f);
		float z = s * s;
		float w = z * z;
		float t1 = w * (0.40000972f + w * 0.24279079f);
		float t2 = z * (0.6666666f + w * 0.28498787f);
		float R = t2 + t1;
		float hfsq = 0.5f * f * f;
		return s * (hfsq + R);
	}

	[MethodImpl(MethodImplOptions.AggressiveOptimization)]
	private static double __expm1(double x)
	{
		double c = 0.0;
		uint hx = (uint)__getHighWord(ref x);
		int xsb = (int)hx & int.MinValue;
		hx &= 0x7FFFFFFF;
		if (hx >= 1078159482)
		{
			if (hx >= 1082535490)
			{
				if (hx >= 2146435072)
				{
					uint low = (uint)__getLowWord(ref x);
					if (((hx & 0xFFFFF) | low) != 0)
					{
						return x + x;
					}
					if (xsb != 0)
					{
						return -1.0;
					}
					return x;
				}
				if (x > 709.782712893384)
				{
					return double.PositiveInfinity;
				}
			}
			if (xsb != 0 && x + 1E-300 < 0.0)
			{
				return -1.0;
			}
		}
		int k;
		double t;
		if (hx > 1071001154)
		{
			double hi;
			double lo;
			if (hx < 1072734898)
			{
				if (xsb == 0)
				{
					hi = x - 0.6931471803691238;
					lo = 1.9082149292705877E-10;
					k = 1;
				}
				else
				{
					hi = x + 0.6931471803691238;
					lo = -1.9082149292705877E-10;
					k = -1;
				}
			}
			else
			{
				k = (int)(1.4426950408889634 * x + ((xsb == 0) ? 0.5 : (-0.5)));
				t = k;
				hi = x - t * 0.6931471803691238;
				lo = t * 1.9082149292705877E-10;
			}
			x = hi - lo;
			c = hi - x - lo;
		}
		else
		{
			if (hx < 1016070144)
			{
				t = 1E+300 + x;
				return x - (t - (1E+300 + x));
			}
			k = 0;
		}
		double hfx = 0.5 * x;
		double hxs = x * hfx;
		double r1 = 1.0 + hxs * (-0.03333333333333313 + hxs * (0.0015873015872548146 + hxs * (-7.93650757867488E-05 + hxs * (4.008217827329362E-06 + hxs * -2.0109921818362437E-07))));
		t = 3.0 - r1 * hfx;
		double e = hxs * ((r1 - t) / (6.0 - x * t));
		if (k == 0)
		{
			return x - (x * e - hxs);
		}
		double twopk = __insertWords(1072693248 + (k << 20), 0);
		e = x * (e - c) - c;
		e -= hxs;
		switch (k)
		{
		case -1:
			return 0.5 * (x - e) - 0.5;
		case 1:
			if (x < -0.25)
			{
				return -2.0 * (e - (x + 0.5));
			}
			return 1.0 + 2.0 * (x - e);
		default:
		{
			double y = 1.0 - (e - x);
			y = ((k != 1024) ? (y * twopk) : (y * 2.0 * 8.98846567431158E+307));
			return y - 1.0;
		}
		case 0:
		case 2:
		case 3:
		case 4:
		case 5:
		case 6:
		case 7:
		case 8:
		case 9:
		case 10:
		case 11:
		case 12:
		case 13:
		case 14:
		case 15:
		case 16:
		case 17:
		case 18:
		case 19:
		case 20:
		case 21:
		case 22:
		case 23:
		case 24:
		case 25:
		case 26:
		case 27:
		case 28:
		case 29:
		case 30:
		case 31:
		case 32:
		case 33:
		case 34:
		case 35:
		case 36:
		case 37:
		case 38:
		case 39:
		case 40:
		case 41:
		case 42:
		case 43:
		case 44:
		case 45:
		case 46:
		case 47:
		case 48:
		case 49:
		case 50:
		case 51:
		case 52:
		case 53:
		case 54:
		case 55:
		case 56:
		{
			t = 1.0;
			double y;
			if (k < 20)
			{
				__setHighWord(ref t, 1072693248 - (2097152 >> k));
				y = t - (e - x);
				return y * twopk;
			}
			__setHighWord(ref t, 1023 - k << 20);
			y = x - (e + t);
			y++;
			return y * twopk;
		}
		}
	}

	[MethodImpl(MethodImplOptions.AggressiveOptimization)]
	private static float __expm1f(float x)
	{
		float c = 1f;
		uint hx = (uint)BitConverter.SingleToInt32Bits(x);
		int xsb = (int)hx & int.MinValue;
		hx &= 0x7FFFFFFF;
		if (hx >= 1100331076)
		{
			if (hx >= 1118925336)
			{
				if (hx > 2139095040)
				{
					return x + x;
				}
				if (hx == 2139095040)
				{
					if (xsb != 0)
					{
						return -1f;
					}
					return x;
				}
				if (x > 88.72168f)
				{
					return float.PositiveInfinity;
				}
			}
			if (xsb != 0 && x + 1E-30f < 0f)
			{
				return -1f;
			}
		}
		int k;
		float t;
		if (hx > 1051816472)
		{
			float hi;
			float lo;
			if (hx < 1065686418)
			{
				if (xsb == 0)
				{
					hi = x - 0.6931381f;
					lo = 9.058001E-06f;
					k = 1;
				}
				else
				{
					hi = x + 0.6931381f;
					lo = -9.058001E-06f;
					k = -1;
				}
			}
			else
			{
				k = (int)(1.442695f * x + ((xsb == 0) ? 0.5f : (-0.5f)));
				t = k;
				hi = x - t * 0.6931381f;
				lo = t * 9.058001E-06f;
			}
			x = hi - lo;
			c = hi - x - lo;
		}
		else
		{
			if (hx < 855638016)
			{
				t = 1E+30f + x;
				return x - (t - (1E+30f + x));
			}
			k = 0;
		}
		float hfx = 0.5f * x;
		float hxs = x * hfx;
		float r1 = 1f + hxs * (-0.033333212f + hxs * 0.001580717f);
		t = 3f - r1 * hfx;
		float e = hxs * ((r1 - t) / (6f - x * t));
		if (k == 0)
		{
			return x - (x * e - hxs);
		}
		float twopk = BitConverter.Int32BitsToSingle(1065353216 + (k << 23));
		e = x * (e - c) - c;
		e -= hxs;
		switch (k)
		{
		case -1:
			return 0.5f * (x - e) - 0.5f;
		case 1:
			if (x < -0.25f)
			{
				return -2f * (e - (x + 0.5f));
			}
			return 1f + 2f * (x - e);
		default:
		{
			float y = 1f - (e - x);
			y = ((k != 128) ? (y * twopk) : (y * 2f * 1.7014118E+38f));
			return y - 1f;
		}
		case 0:
		case 2:
		case 3:
		case 4:
		case 5:
		case 6:
		case 7:
		case 8:
		case 9:
		case 10:
		case 11:
		case 12:
		case 13:
		case 14:
		case 15:
		case 16:
		case 17:
		case 18:
		case 19:
		case 20:
		case 21:
		case 22:
		case 23:
		case 24:
		case 25:
		case 26:
		case 27:
		case 28:
		case 29:
		case 30:
		case 31:
		case 32:
		case 33:
		case 34:
		case 35:
		case 36:
		case 37:
		case 38:
		case 39:
		case 40:
		case 41:
		case 42:
		case 43:
		case 44:
		case 45:
		case 46:
		case 47:
		case 48:
		case 49:
		case 50:
		case 51:
		case 52:
		case 53:
		case 54:
		case 55:
		case 56:
		{
			t = 1f;
			float y;
			if (k < 23)
			{
				t = BitConverter.Int32BitsToSingle(1065353216 - (16777216 >> k));
				y = t - (e - x);
				return y * twopk;
			}
			t = BitConverter.Int32BitsToSingle(127 - k << 23);
			y = x - (e + t);
			y++;
			return y * twopk;
		}
		}
	}

	[MethodImpl(MethodImplOptions.AggressiveInlining | MethodImplOptions.AggressiveOptimization)]
	private static double __ldexp_exp(double x, int expt)
	{
		double exp_x = __frexp_exp(x, out var ex_expt);
		expt += ex_expt;
		double scale = __insertWords(1023 + expt << 20, 0);
		return exp_x * scale;
	}

	[MethodImpl(MethodImplOptions.AggressiveInlining | MethodImplOptions.AggressiveOptimization)]
	private static float __ldexp_expf(float x, int expt)
	{
		float exp_x = __frexp_expf(x, out var ex_expt);
		expt += ex_expt;
		float scale = BitConverter.Int32BitsToSingle(127 + expt << 23);
		return exp_x * scale;
	}

	[MethodImpl(MethodImplOptions.AggressiveInlining | MethodImplOptions.AggressiveOptimization)]
	private static double __frexp_exp(double x, out int expt)
	{
		double exp_x = Exp(x - 1246.9717778273416);
		uint hx = (uint)__getHighWord(ref exp_x);
		expt = (int)((hx >> 20) - 2046 + 1799);
		__setHighWord(ref exp_x, (int)((hx & 0xFFFFF) | 0x7FE00000));
		return exp_x;
	}

	[MethodImpl(MethodImplOptions.AggressiveInlining | MethodImplOptions.AggressiveOptimization)]
	private static float __frexp_expf(float x, out int expt)
	{
		float exp_x = Exp(x - 162.88959f);
		uint hx = (uint)BitConverter.SingleToInt32Bits(exp_x);
		expt = (int)((hx >> 23) - 254 + 235);
		return BitConverter.Int32BitsToSingle((int)((hx & 0x7FFFFF) | 0x7F000000));
	}

	/// <summary>
	/// Extracts the high and low 32-bit words from the specified double.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	private static void __extractWords(out int hx, out int lx, ref double x)
	{
		long bits = BitConverter.DoubleToInt64Bits(x);
		hx = (int)(bits >> 32);
		lx = (int)bits;
	}

	/// <summary>
	/// Extracts the high and low 32-bit words from the specified double.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	private static void __extractWords(out int hx, out uint lx, ref double x)
	{
		long bits = BitConverter.DoubleToInt64Bits(x);
		hx = (int)(bits >> 32);
		lx = (uint)bits;
	}

	/// <summary>
	/// Combines the specified 32-bit words into a double.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	private static double __insertWords(int hx, int lx)
	{
		return BitConverter.Int64BitsToDouble(((long)hx << 32) | (uint)lx);
	}

	/// <summary>
	/// Sets the high word of the specified double.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	private static int __getHighWord(ref double x)
	{
		return (int)(BitConverter.DoubleToInt64Bits(x) >> 32);
	}

	/// <summary>
	/// Sets the high word of the specified double.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	private static int __getLowWord(ref double x)
	{
		return (int)BitConverter.DoubleToInt64Bits(x);
	}

	/// <summary>
	/// Sets the high word of the specified double.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	private static void __setHighWord(ref double x, int hx)
	{
		long bits = BitConverter.DoubleToInt64Bits(x);
		bits = (bits & 0xFFFFFFFFu) | ((long)hx << 32);
		x = BitConverter.Int64BitsToDouble(bits);
	}

	/// <summary>
	/// Sets the low word of the specified double.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	private static void __setLowWord(ref double x, int lx)
	{
		long bits = BitConverter.DoubleToInt64Bits(x);
		bits = (bits & -4294967296L) | (uint)lx;
		x = BitConverter.Int64BitsToDouble(bits);
	}

	/// <summary>
	/// Returns whether the specified number is neither infinity nor NaN.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static bool IsFinite(float val)
	{
		if (!float.IsInfinity(val))
		{
			return !float.IsNaN(val);
		}
		return false;
	}

	/// <summary>
	/// Returns whether the specified number is neither infinity nor NaN.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static bool IsFinite(double val)
	{
		if (!double.IsInfinity(val))
		{
			return !double.IsNaN(val);
		}
		return false;
	}

	/// <summary>
	/// Returns whether the specified number matches the floating-point representation of negative-0.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public unsafe static bool IsNegativeZero(float val)
	{
		float negZero = -0f;
		return *(int*)(&val) == *(int*)(&negZero);
	}

	/// <summary>
	/// Returns whether the specified number matches the floating-point representation of negative-0.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public unsafe static bool IsNegativeZero(double val)
	{
		double negZero = -0.0;
		return *(long*)(&val) == *(long*)(&negZero);
	}

	/// <summary>
	/// Returns the next-largest float value after the specified value.
	/// If infinite or NaN, returns the value unchanged.
	/// If the maximum finite value, returns positive infinity.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static float BitIncrement(float val)
	{
		return MathF.BitIncrement(val);
	}

	/// <summary>
	/// Returns the next-largest double value after the specified value.
	/// If infinite or NaN, returns the value unchanged.
	/// If the maximum finite value, returns positive infinity.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static double BitIncrement(double val)
	{
		return Math.BitIncrement(val);
	}

	/// <summary>
	/// Returns the next-smallest float value before the specified value.
	/// If infinite or NaN, returns the value unchanged.
	/// If the minimum finite value, returns negative infinity.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static float BitDecrement(float val)
	{
		return MathF.BitDecrement(val);
	}

	/// <summary>
	/// Returns the next-smallest double value before the specified value.
	/// If infinite or NaN, returns the value unchanged.
	/// If the minimum finite value, returns negative infinity.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static double BitDecrement(double val)
	{
		return Math.BitDecrement(val);
	}

	/// <summary>
	/// Returns a value with the specified magnitude and sign.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static float CopySign(float magnitude, float sign)
	{
		return MathF.CopySign(magnitude, sign);
	}

	/// <summary>
	/// Returns a value with the specified magnitude and sign.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static double CopySign(double magnitude, double sign)
	{
		return Math.CopySign(magnitude, sign);
	}

	/// <summary>
	/// Returns the result of (x * y) + z rounded as one ternary operation.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static float FusedMultiplyAdd(float x, float y, float z)
	{
		return MathF.FusedMultiplyAdd(x, y, z);
	}

	/// <summary>
	/// Returns the result of (x * y) + z rounded as one ternary operation.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static double FusedMultiplyAdd(double x, double y, double z)
	{
		return Math.FusedMultiplyAdd(x, y, z);
	}

	/// <summary>
	/// Returns x * 2^n computed efficiently.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static double ScaleB(double x, int n)
	{
		return Math.ScaleB(x, n);
	}

	/// <summary>
	/// Returns x * 2^n computed efficiently.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static float ScaleB(float x, int n)
	{
		return MathF.ScaleB(x, n);
	}

	/// <inheritdoc cref="M:Halfling.Mathx.Lerp(System.Single,System.Single,System.Single)" />
	public static T Lerp<T>(T from, T to, float t) where T : IAdditionOperators<T, T, T>, ISubtractionOperators<T, T, T>, IMultiplyOperators<T, float, T>
	{
		t = Min(Max(t, 0f), 1f);
		return from + (to - from) * t;
	}

	/// <inheritdoc cref="M:Halfling.Mathx.Lerp(Halfling.Range{System.Single},System.Single)" />
	public static T Lerp<T>(Range<T> range, float t) where T : IAdditionOperators<T, T, T>, ISubtractionOperators<T, T, T>, IMultiplyOperators<T, float, T>
	{
		return Lerp(range.Min, range.Max, t);
	}

	/// <summary>
	/// Returns 'from' linearly interpolated towards 'to' by 't'.
	/// The 't' field will be clamped to the range [0,1].
	/// If 't' is 0, returns 'from'. If 't' is 1, returns 'to'.
	/// If 't' is .5, returns the average of 'from' and 'to'.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static double Lerp(double from, double to, double t)
	{
		t = Min(Max(t, 0.0), 1.0);
		return from + (to - from) * t;
	}

	/// <summary>
	/// Returns 'range.Min' linearly interpolated towards 'range.Max' by 't'.
	/// The 't' field will be clamped to the range [0,1].
	/// If 't' is 0, returns 'range.Min'. If 't' is 1, returns 'range.Max'.
	/// If 't' is .5, returns the average of 'range.Min' and 'range.Max'.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static double Lerp(Range<double> range, double t)
	{
		return Lerp(range.Min, range.Max, t);
	}

	/// <summary>
	/// Returns 'from' linearly interpolated towards 'to' by 't'.
	/// The 't' field will be clamped to the range [0,1].
	/// If 't' is 0, returns 'from'. If 't' is 1, returns 'to'.
	/// If 't' is .5, returns the average of 'from' and 'to'.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static float Lerp(float from, float to, float t)
	{
		t = Min(Max(t, 0f), 1f);
		return from + (to - from) * t;
	}

	/// <summary>
	/// Returns 'range.Min' linearly interpolated towards 'range.Max' by 't'.
	/// The 't' field will be clamped to the range [0,1].
	/// If 't' is 0, returns 'range.Min'. If 't' is 1, returns 'range.Max'.
	/// If 't' is .5, returns the average of 'range.Min' and 'range.Max'.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static float Lerp(Range<float> range, float t)
	{
		return Lerp(range.Min, range.Max, t);
	}

	/// <summary>
	/// Returns 'from' linearly interpolated towards 'to' by 't'.
	/// The 't' field will be clamped to the range [0,1].
	/// If 't' is 0, returns 'from'. If 't' is 1, returns 'to'.
	/// If 't' is .5, returns the average of 'from' and 'to'.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static decimal Lerp(decimal from, decimal to, decimal t)
	{
		t = Math.Min(Math.Max(t, 0m), 1m);
		return from + (to - from) * t;
	}

	/// <summary>
	/// Returns 'range.Min' linearly interpolated towards 'range.Max' by 't'.
	/// The 't' field will be clamped to the range [0,1].
	/// If 't' is 0, returns 'range.Min'. If 't' is 1, returns 'range.Max'.
	/// If 't' is .5, returns the average of 'range.Min' and 'range.Max'.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static decimal Lerp(Range<decimal> range, decimal t)
	{
		return Lerp(range.Min, range.Max, t);
	}

	/// <summary>
	/// Returns 'from' linearly interpolated towards 'to' by 't'.
	/// The 't' field will be clamped to the range [0,1].
	/// If 't' is 0, returns 'from'. If 't' is 1, returns 'to'.
	/// If 't' is .5, returns the average of 'from' and 'to'.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static long Lerp(long from, long to, double t)
	{
		t = Min(Max(t, 0.0), 1.0);
		return from + (long)((double)(to - from) * t);
	}

	/// <summary>
	/// Returns 'from' linearly interpolated towards 'to' by 't'.
	/// The 't' field will be clamped to the range [0,1].
	/// If 't' is 0, returns 'from'. If 't' is 1, returns 'to'.
	/// If 't' is .5, returns the average of 'from' and 'to'.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static long Lerp(long from, long to, float t)
	{
		t = Min(Max(t, 0f), 1f);
		return from + (long)((float)(to - from) * t);
	}

	/// <summary>
	/// Returns 'range.Min' linearly interpolated towards 'range.Max' by 't'.
	/// The 't' field will be clamped to the range [0,1].
	/// If 't' is 0, returns 'range.Min'. If 't' is 1, returns 'range.Max'.
	/// If 't' is .5, returns the average of 'range.Min' and 'range.Max'.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static long Lerp(Range<long> range, double t)
	{
		return Lerp(range.Min, range.Max, t);
	}

	/// <summary>
	/// Returns 'range.Min' linearly interpolated towards 'range.Max' by 't'.
	/// The 't' field will be clamped to the range [0,1].
	/// If 't' is 0, returns 'range.Min'. If 't' is 1, returns 'range.Max'.
	/// If 't' is .5, returns the average of 'range.Min' and 'range.Max'.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static long Lerp(Range<long> range, float t)
	{
		return Lerp(range.Min, range.Max, t);
	}

	/// <summary>
	/// Returns 'from' linearly interpolated towards 'to' by 't'.
	/// The 't' field will be clamped to the range [0,1].
	/// If 't' is 0, returns 'from'. If 't' is 1, returns 'to'.
	/// If 't' is .5, returns the average of 'from' and 'to'.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static ulong Lerp(ulong from, ulong to, double t)
	{
		t = Min(Max(t, 0.0), 1.0);
		return from + (ulong)((double)(to - from) * t);
	}

	/// <summary>
	/// Returns 'from' linearly interpolated towards 'to' by 't'.
	/// The 't' field will be clamped to the range [0,1].
	/// If 't' is 0, returns 'from'. If 't' is 1, returns 'to'.
	/// If 't' is .5, returns the average of 'from' and 'to'.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static ulong Lerp(ulong from, ulong to, float t)
	{
		t = Min(Max(t, 0f), 1f);
		return from + (ulong)((float)(to - from) * t);
	}

	/// <summary>
	/// Returns 'range.Min' linearly interpolated towards 'range.Max' by 't'.
	/// The 't' field will be clamped to the range [0,1].
	/// If 't' is 0, returns 'range.Min'. If 't' is 1, returns 'range.Max'.
	/// If 't' is .5, returns the average of 'range.Min' and 'range.Max'.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static ulong Lerp(Range<ulong> range, double t)
	{
		return Lerp(range.Min, range.Max, t);
	}

	/// <summary>
	/// Returns 'range.Min' linearly interpolated towards 'range.Max' by 't'.
	/// The 't' field will be clamped to the range [0,1].
	/// If 't' is 0, returns 'range.Min'. If 't' is 1, returns 'range.Max'.
	/// If 't' is .5, returns the average of 'range.Min' and 'range.Max'.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static ulong Lerp(Range<ulong> range, float t)
	{
		return Lerp(range.Min, range.Max, t);
	}

	/// <summary>
	/// Returns 'from' linearly interpolated towards 'to' by 't'.
	/// The 't' field will be clamped to the range [0,1].
	/// If 't' is 0, returns 'from'. If 't' is 1, returns 'to'.
	/// If 't' is .5, returns the average of 'from' and 'to'.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static int Lerp(int from, int to, double t)
	{
		t = Min(Max(t, 0.0), 1.0);
		return from + (int)((double)(to - from) * t);
	}

	/// <summary>
	/// Returns 'from' linearly interpolated towards 'to' by 't'.
	/// The 't' field will be clamped to the range [0,1].
	/// If 't' is 0, returns 'from'. If 't' is 1, returns 'to'.
	/// If 't' is .5, returns the average of 'from' and 'to'.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static int Lerp(int from, int to, float t)
	{
		t = Min(Max(t, 0f), 1f);
		return from + (int)((float)(to - from) * t);
	}

	/// <summary>
	/// Returns 'range.Min' linearly interpolated towards 'range.Max' by 't'.
	/// The 't' field will be clamped to the range [0,1].
	/// If 't' is 0, returns 'range.Min'. If 't' is 1, returns 'range.Max'.
	/// If 't' is .5, returns the average of 'range.Min' and 'range.Max'.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static int Lerp(Range<int> range, double t)
	{
		return Lerp(range.Min, range.Max, t);
	}

	/// <summary>
	/// Returns 'range.Min' linearly interpolated towards 'range.Max' by 't'.
	/// The 't' field will be clamped to the range [0,1].
	/// If 't' is 0, returns 'range.Min'. If 't' is 1, returns 'range.Max'.
	/// If 't' is .5, returns the average of 'range.Min' and 'range.Max'.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static int Lerp(Range<int> range, float t)
	{
		return Lerp(range.Min, range.Max, t);
	}

	/// <summary>
	/// Returns 'from' linearly interpolated towards 'to' by 't'.
	/// The 't' field will be clamped to the range [0,1].
	/// If 't' is 0, returns 'from'. If 't' is 1, returns 'to'.
	/// If 't' is .5, returns the average of 'from' and 'to'.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static uint Lerp(uint from, uint to, double t)
	{
		t = Min(Max(t, 0.0), 1.0);
		return from + (uint)((double)(to - from) * t);
	}

	/// <summary>
	/// Returns 'from' linearly interpolated towards 'to' by 't'.
	/// The 't' field will be clamped to the range [0,1].
	/// If 't' is 0, returns 'from'. If 't' is 1, returns 'to'.
	/// If 't' is .5, returns the average of 'from' and 'to'.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static uint Lerp(uint from, uint to, float t)
	{
		t = Min(Max(t, 0f), 1f);
		return from + (uint)((float)(to - from) * t);
	}

	/// <summary>
	/// Returns 'range.Min' linearly interpolated towards 'range.Max' by 't'.
	/// The 't' field will be clamped to the range [0,1].
	/// If 't' is 0, returns 'range.Min'. If 't' is 1, returns 'range.Max'.
	/// If 't' is .5, returns the average of 'range.Min' and 'range.Max'.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static uint Lerp(Range<uint> range, double t)
	{
		return Lerp(range.Min, range.Max, t);
	}

	/// <summary>
	/// Returns 'range.Min' linearly interpolated towards 'range.Max' by 't'.
	/// The 't' field will be clamped to the range [0,1].
	/// If 't' is 0, returns 'range.Min'. If 't' is 1, returns 'range.Max'.
	/// If 't' is .5, returns the average of 'range.Min' and 'range.Max'.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static uint Lerp(Range<uint> range, float t)
	{
		return Lerp(range.Min, range.Max, t);
	}

	/// <summary>
	/// Returns 'from' linearly interpolated towards 'to' by 't'.
	/// The 't' field will be clamped to the range [0,1].
	/// If 't' is 0, returns 'from'. If 't' is 1, returns 'to'.
	/// If 't' is .5, returns the average of 'from' and 'to'.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static short Lerp(short from, short to, double t)
	{
		return (short)Lerp((int)from, (int)to, t);
	}

	/// <summary>
	/// Returns 'from' linearly interpolated towards 'to' by 't'.
	/// The 't' field will be clamped to the range [0,1].
	/// If 't' is 0, returns 'from'. If 't' is 1, returns 'to'.
	/// If 't' is .5, returns the average of 'from' and 'to'.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static short Lerp(short from, short to, float t)
	{
		return (short)Lerp((int)from, (int)to, t);
	}

	/// <summary>
	/// Returns 'range.Min' linearly interpolated towards 'range.Max' by 't'.
	/// The 't' field will be clamped to the range [0,1].
	/// If 't' is 0, returns 'range.Min'. If 't' is 1, returns 'range.Max'.
	/// If 't' is .5, returns the average of 'range.Min' and 'range.Max'.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static short Lerp(Range<short> range, double t)
	{
		return Lerp(range.Min, range.Max, t);
	}

	/// <summary>
	/// Returns 'range.Min' linearly interpolated towards 'range.Max' by 't'.
	/// The 't' field will be clamped to the range [0,1].
	/// If 't' is 0, returns 'range.Min'. If 't' is 1, returns 'range.Max'.
	/// If 't' is .5, returns the average of 'range.Min' and 'range.Max'.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static short Lerp(Range<short> range, float t)
	{
		return Lerp(range.Min, range.Max, t);
	}

	/// <summary>
	/// Returns 'from' linearly interpolated towards 'to' by 't'.
	/// The 't' field will be clamped to the range [0,1].
	/// If 't' is 0, returns 'from'. If 't' is 1, returns 'to'.
	/// If 't' is .5, returns the average of 'from' and 'to'.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static ushort Lerp(ushort from, ushort to, double t)
	{
		return (ushort)Lerp((uint)from, (uint)to, t);
	}

	/// <summary>
	/// Returns 'from' linearly interpolated towards 'to' by 't'.
	/// The 't' field will be clamped to the range [0,1].
	/// If 't' is 0, returns 'from'. If 't' is 1, returns 'to'.
	/// If 't' is .5, returns the average of 'from' and 'to'.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static ushort Lerp(ushort from, ushort to, float t)
	{
		return (ushort)Lerp((uint)from, (uint)to, t);
	}

	/// <summary>
	/// Returns 'range.Min' linearly interpolated towards 'range.Max' by 't'.
	/// The 't' field will be clamped to the range [0,1].
	/// If 't' is 0, returns 'range.Min'. If 't' is 1, returns 'range.Max'.
	/// If 't' is .5, returns the average of 'range.Min' and 'range.Max'.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static ushort Lerp(Range<ushort> range, double t)
	{
		return Lerp(range.Min, range.Max, t);
	}

	/// <summary>
	/// Returns 'range.Min' linearly interpolated towards 'range.Max' by 't'.
	/// The 't' field will be clamped to the range [0,1].
	/// If 't' is 0, returns 'range.Min'. If 't' is 1, returns 'range.Max'.
	/// If 't' is .5, returns the average of 'range.Min' and 'range.Max'.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static ushort Lerp(Range<ushort> range, float t)
	{
		return Lerp(range.Min, range.Max, t);
	}

	/// <summary>
	/// Returns 'from' linearly interpolated towards 'to' by 't'.
	/// The 't' field will be clamped to the range [0,1].
	/// If 't' is 0, returns 'from'. If 't' is 1, returns 'to'.
	/// If 't' is .5, returns the average of 'from' and 'to'.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static byte Lerp(byte from, byte to, double t)
	{
		return (byte)Lerp((uint)from, (uint)to, t);
	}

	/// <summary>
	/// Returns 'from' linearly interpolated towards 'to' by 't'.
	/// The 't' field will be clamped to the range [0,1].
	/// If 't' is 0, returns 'from'. If 't' is 1, returns 'to'.
	/// If 't' is .5, returns the average of 'from' and 'to'.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static byte Lerp(byte from, byte to, float t)
	{
		return (byte)Lerp((uint)from, (uint)to, t);
	}

	/// <summary>
	/// Returns 'range.Min' linearly interpolated towards 'range.Max' by 't'.
	/// The 't' field will be clamped to the range [0,1].
	/// If 't' is 0, returns 'range.Min'. If 't' is 1, returns 'range.Max'.
	/// If 't' is .5, returns the average of 'range.Min' and 'range.Max'.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static byte Lerp(Range<byte> range, double t)
	{
		return Lerp(range.Min, range.Max, t);
	}

	/// <summary>
	/// Returns 'range.Min' linearly interpolated towards 'range.Max' by 't'.
	/// The 't' field will be clamped to the range [0,1].
	/// If 't' is 0, returns 'range.Min'. If 't' is 1, returns 'range.Max'.
	/// If 't' is .5, returns the average of 'range.Min' and 'range.Max'.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static byte Lerp(Range<byte> range, float t)
	{
		return Lerp(range.Min, range.Max, t);
	}

	/// <summary>
	/// Returns 'from' linearly interpolated towards 'to' by 't'.
	/// The 't' field will be clamped to the range [0,1].
	/// If 't' is 0, returns 'from'. If 't' is 1, returns 'to'.
	/// If 't' is .5, returns the average of 'from' and 'to'.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static sbyte Lerp(sbyte from, sbyte to, double t)
	{
		return (sbyte)Lerp((int)from, (int)to, t);
	}

	/// <summary>
	/// Returns 'from' linearly interpolated towards 'to' by 't'.
	/// The 't' field will be clamped to the range [0,1].
	/// If 't' is 0, returns 'from'. If 't' is 1, returns 'to'.
	/// If 't' is .5, returns the average of 'from' and 'to'.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static sbyte Lerp(sbyte from, sbyte to, float t)
	{
		return (sbyte)Lerp((int)from, (int)to, t);
	}

	/// <summary>
	/// Returns 'range.Min' linearly interpolated towards 'range.Max' by 't'.
	/// The 't' field will be clamped to the range [0,1].
	/// If 't' is 0, returns 'range.Min'. If 't' is 1, returns 'range.Max'.
	/// If 't' is .5, returns the average of 'range.Min' and 'range.Max'.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static sbyte Lerp(Range<sbyte> range, double t)
	{
		return Lerp(range.Min, range.Max, t);
	}

	/// <summary>
	/// Returns 'range.Min' linearly interpolated towards 'range.Max' by 't'.
	/// The 't' field will be clamped to the range [0,1].
	/// If 't' is 0, returns 'range.Min'. If 't' is 1, returns 'range.Max'.
	/// If 't' is .5, returns the average of 'range.Min' and 'range.Max'.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static sbyte Lerp(Range<sbyte> range, float t)
	{
		return Lerp(range.Min, range.Max, t);
	}

	/// <summary>
	/// Returns 'from' linearly interpolated towards 'to' by 't'.
	/// If 't' is 0, returns 'from'. If 't' is 1, returns 'to'.
	/// If 't' is .5, returns the average of 'from' and 'to'.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static double UnclampedLerp(double from, double to, double t)
	{
		return from + (to - from) * t;
	}

	/// <summary>
	/// Returns 'range.Min' linearly interpolated towards 'range.Max' by 't'.
	/// If 't' is 0, returns 'range.Min'. If 't' is 1, returns 'range.Max'.
	/// If 't' is .5, returns the average of 'range.Min' and 'range.Max'.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static double UnclampedLerp(Range<double> range, double t)
	{
		return UnclampedLerp(range.Min, range.Max, t);
	}

	/// <summary>
	/// Returns 'from' linearly interpolated towards 'to' by 't'.
	/// If 't' is 0, returns 'from'. If 't' is 1, returns 'to'.
	/// If 't' is .5, returns the average of 'from' and 'to'.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static float UnclampedLerp(float from, float to, float t)
	{
		return from + (to - from) * t;
	}

	/// <summary>
	/// Returns 'range.Min' linearly interpolated towards 'range.Max' by 't'.
	/// If 't' is 0, returns 'range.Min'. If 't' is 1, returns 'range.Max'.
	/// If 't' is .5, returns the average of 'range.Min' and 'range.Max'.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static float UnclampedLerp(Range<float> range, float t)
	{
		return UnclampedLerp(range.Min, range.Max, t);
	}

	/// <summary>
	/// Returns 'from' linearly interpolated towards 'to' by 't'.
	/// If 't' is 0, returns 'from'. If 't' is 1, returns 'to'.
	/// If 't' is .5, returns the average of 'from' and 'to'.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static decimal UnclampedLerp(decimal from, decimal to, decimal t)
	{
		return from + (to - from) * t;
	}

	/// <summary>
	/// Returns 'range.Min' linearly interpolated towards 'range.Max' by 't'.
	/// If 't' is 0, returns 'range.Min'. If 't' is 1, returns 'range.Max'.
	/// If 't' is .5, returns the average of 'range.Min' and 'range.Max'.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static decimal UnclampedLerp(Range<decimal> range, decimal t)
	{
		return UnclampedLerp(range.Min, range.Max, t);
	}

	/// <summary>
	/// Returns 'from' linearly interpolated towards 'to' by 't'.
	/// If 't' is 0, returns 'from'. If 't' is 1, returns 'to'.
	/// If 't' is .5, returns the average of 'from' and 'to'.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static long UnclampedLerp(long from, long to, double t)
	{
		return from + (long)((double)(to - from) * t);
	}

	/// <summary>
	/// Returns 'from' linearly interpolated towards 'to' by 't'.
	/// If 't' is 0, returns 'from'. If 't' is 1, returns 'to'.
	/// If 't' is .5, returns the average of 'from' and 'to'.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static long UnclampedLerp(long from, long to, float t)
	{
		return from + (long)((float)(to - from) * t);
	}

	/// <summary>
	/// Returns 'range.Min' linearly interpolated towards 'range.Max' by 't'.
	/// If 't' is 0, returns 'range.Min'. If 't' is 1, returns 'range.Max'.
	/// If 't' is .5, returns the average of 'range.Min' and 'range.Max'.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static long UnclampedLerp(Range<long> range, double t)
	{
		return UnclampedLerp(range.Min, range.Max, t);
	}

	/// <summary>
	/// Returns 'range.Min' linearly interpolated towards 'range.Max' by 't'.
	/// If 't' is 0, returns 'range.Min'. If 't' is 1, returns 'range.Max'.
	/// If 't' is .5, returns the average of 'range.Min' and 'range.Max'.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static long UnclampedLerp(Range<long> range, float t)
	{
		return UnclampedLerp(range.Min, range.Max, t);
	}

	/// <summary>
	/// Returns 'from' linearly interpolated towards 'to' by 't'.
	/// If 't' is 0, returns 'from'. If 't' is 1, returns 'to'.
	/// If 't' is .5, returns the average of 'from' and 'to'.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static ulong UnclampedLerp(ulong from, ulong to, double t)
	{
		return from + (ulong)((double)(to - from) * t);
	}

	/// <summary>
	/// Returns 'from' linearly interpolated towards 'to' by 't'.
	/// If 't' is 0, returns 'from'. If 't' is 1, returns 'to'.
	/// If 't' is .5, returns the average of 'from' and 'to'.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static ulong UnclampedLerp(ulong from, ulong to, float t)
	{
		return from + (ulong)((float)(to - from) * t);
	}

	/// <summary>
	/// Returns 'range.Min' linearly interpolated towards 'range.Max' by 't'.
	/// If 't' is 0, returns 'range.Min'. If 't' is 1, returns 'range.Max'.
	/// If 't' is .5, returns the average of 'range.Min' and 'range.Max'.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static ulong UnclampedLerp(Range<ulong> range, double t)
	{
		return UnclampedLerp(range.Min, range.Max, t);
	}

	/// <summary>
	/// Returns 'range.Min' linearly interpolated towards 'range.Max' by 't'.
	/// If 't' is 0, returns 'range.Min'. If 't' is 1, returns 'range.Max'.
	/// If 't' is .5, returns the average of 'range.Min' and 'range.Max'.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static ulong UnclampedLerp(Range<ulong> range, float t)
	{
		return UnclampedLerp(range.Min, range.Max, t);
	}

	/// <summary>
	/// Returns 'from' linearly interpolated towards 'to' by 't'.
	/// If 't' is 0, returns 'from'. If 't' is 1, returns 'to'.
	/// If 't' is .5, returns the average of 'from' and 'to'.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static int UnclampedLerp(int from, int to, double t)
	{
		return from + (int)((double)(to - from) * t);
	}

	/// <summary>
	/// Returns 'from' linearly interpolated towards 'to' by 't'.
	/// If 't' is 0, returns 'from'. If 't' is 1, returns 'to'.
	/// If 't' is .5, returns the average of 'from' and 'to'.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static int UnclampedLerp(int from, int to, float t)
	{
		return from + (int)((float)(to - from) * t);
	}

	/// <summary>
	/// Returns 'range.Min' linearly interpolated towards 'range.Max' by 't'.
	/// If 't' is 0, returns 'range.Min'. If 't' is 1, returns 'range.Max'.
	/// If 't' is .5, returns the average of 'range.Min' and 'range.Max'.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static int UnclampedLerp(Range<int> range, double t)
	{
		return UnclampedLerp(range.Min, range.Max, t);
	}

	/// <summary>
	/// Returns 'range.Min' linearly interpolated towards 'range.Max' by 't'.
	/// If 't' is 0, returns 'range.Min'. If 't' is 1, returns 'range.Max'.
	/// If 't' is .5, returns the average of 'range.Min' and 'range.Max'.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static int UnclampedLerp(Range<int> range, float t)
	{
		return UnclampedLerp(range.Min, range.Max, t);
	}

	/// <summary>
	/// Returns 'from' linearly interpolated towards 'to' by 't'.
	/// If 't' is 0, returns 'from'. If 't' is 1, returns 'to'.
	/// If 't' is .5, returns the average of 'from' and 'to'.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static uint UnclampedLerp(uint from, uint to, double t)
	{
		return from + (uint)((double)(to - from) * t);
	}

	/// <summary>
	/// Returns 'from' linearly interpolated towards 'to' by 't'.
	/// If 't' is 0, returns 'from'. If 't' is 1, returns 'to'.
	/// If 't' is .5, returns the average of 'from' and 'to'.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static uint UnclampedLerp(uint from, uint to, float t)
	{
		return from + (uint)((float)(to - from) * t);
	}

	/// <summary>
	/// Returns 'range.Min' linearly interpolated towards 'range.Max' by 't'.
	/// If 't' is 0, returns 'range.Min'. If 't' is 1, returns 'range.Max'.
	/// If 't' is .5, returns the average of 'range.Min' and 'range.Max'.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static uint UnclampedLerp(Range<uint> range, double t)
	{
		return UnclampedLerp(range.Min, range.Max, t);
	}

	/// <summary>
	/// Returns 'range.Min' linearly interpolated towards 'range.Max' by 't'.
	/// If 't' is 0, returns 'range.Min'. If 't' is 1, returns 'range.Max'.
	/// If 't' is .5, returns the average of 'range.Min' and 'range.Max'.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static uint UnclampedLerp(Range<uint> range, float t)
	{
		return UnclampedLerp(range.Min, range.Max, t);
	}

	/// <summary>
	/// Returns 'from' linearly interpolated towards 'to' by 't'.
	/// If 't' is 0, returns 'from'. If 't' is 1, returns 'to'.
	/// If 't' is .5, returns the average of 'from' and 'to'.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static short UnclampedLerp(short from, short to, double t)
	{
		return (short)UnclampedLerp((int)from, (int)to, t);
	}

	/// <summary>
	/// Returns 'from' linearly interpolated towards 'to' by 't'.
	/// If 't' is 0, returns 'from'. If 't' is 1, returns 'to'.
	/// If 't' is .5, returns the average of 'from' and 'to'.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static short UnclampedLerp(short from, short to, float t)
	{
		return (short)UnclampedLerp((int)from, (int)to, t);
	}

	/// <summary>
	/// Returns 'range.Min' linearly interpolated towards 'range.Max' by 't'.
	/// If 't' is 0, returns 'range.Min'. If 't' is 1, returns 'range.Max'.
	/// If 't' is .5, returns the average of 'range.Min' and 'range.Max'.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static short UnclampedLerp(Range<short> range, double t)
	{
		return UnclampedLerp(range.Min, range.Max, t);
	}

	/// <summary>
	/// Returns 'range.Min' linearly interpolated towards 'range.Max' by 't'.
	/// If 't' is 0, returns 'range.Min'. If 't' is 1, returns 'range.Max'.
	/// If 't' is .5, returns the average of 'range.Min' and 'range.Max'.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static short UnclampedLerp(Range<short> range, float t)
	{
		return UnclampedLerp(range.Min, range.Max, t);
	}

	/// <summary>
	/// Returns 'from' linearly interpolated towards 'to' by 't'.
	/// If 't' is 0, returns 'from'. If 't' is 1, returns 'to'.
	/// If 't' is .5, returns the average of 'from' and 'to'.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static ushort UnclampedLerp(ushort from, ushort to, double t)
	{
		return (ushort)UnclampedLerp((uint)from, (uint)to, t);
	}

	/// <summary>
	/// Returns 'from' linearly interpolated towards 'to' by 't'.
	/// If 't' is 0, returns 'from'. If 't' is 1, returns 'to'.
	/// If 't' is .5, returns the average of 'from' and 'to'.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static ushort UnclampedLerp(ushort from, ushort to, float t)
	{
		return (ushort)UnclampedLerp((uint)from, (uint)to, t);
	}

	/// <summary>
	/// Returns 'range.Min' linearly interpolated towards 'range.Max' by 't'.
	/// If 't' is 0, returns 'range.Min'. If 't' is 1, returns 'range.Max'.
	/// If 't' is .5, returns the average of 'range.Min' and 'range.Max'.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static ushort UnclampedLerp(Range<ushort> range, double t)
	{
		return UnclampedLerp(range.Min, range.Max, t);
	}

	/// <summary>
	/// Returns 'range.Min' linearly interpolated towards 'range.Max' by 't'.
	/// If 't' is 0, returns 'range.Min'. If 't' is 1, returns 'range.Max'.
	/// If 't' is .5, returns the average of 'range.Min' and 'range.Max'.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static ushort UnclampedLerp(Range<ushort> range, float t)
	{
		return UnclampedLerp(range.Min, range.Max, t);
	}

	/// <summary>
	/// Returns 'from' linearly interpolated towards 'to' by 't'.
	/// If 't' is 0, returns 'from'. If 't' is 1, returns 'to'.
	/// If 't' is .5, returns the average of 'from' and 'to'.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static byte UnclampedLerp(byte from, byte to, double t)
	{
		return (byte)UnclampedLerp((uint)from, (uint)to, t);
	}

	/// <summary>
	/// Returns 'from' linearly interpolated towards 'to' by 't'.
	/// If 't' is 0, returns 'from'. If 't' is 1, returns 'to'.
	/// If 't' is .5, returns the average of 'from' and 'to'.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static byte UnclampedLerp(byte from, byte to, float t)
	{
		return (byte)UnclampedLerp((uint)from, (uint)to, t);
	}

	/// <summary>
	/// Returns 'range.Min' linearly interpolated towards 'range.Max' by 't'.
	/// If 't' is 0, returns 'range.Min'. If 't' is 1, returns 'range.Max'.
	/// If 't' is .5, returns the average of 'range.Min' and 'range.Max'.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static byte UnclampedLerp(Range<byte> range, double t)
	{
		return UnclampedLerp(range.Min, range.Max, t);
	}

	/// <summary>
	/// Returns 'range.Min' linearly interpolated towards 'range.Max' by 't'.
	/// If 't' is 0, returns 'range.Min'. If 't' is 1, returns 'range.Max'.
	/// If 't' is .5, returns the average of 'range.Min' and 'range.Max'.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static byte UnclampedLerp(Range<byte> range, float t)
	{
		return UnclampedLerp(range.Min, range.Max, t);
	}

	/// <summary>
	/// Returns 'from' linearly interpolated towards 'to' by 't'.
	/// If 't' is 0, returns 'from'. If 't' is 1, returns 'to'.
	/// If 't' is .5, returns the average of 'from' and 'to'.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static sbyte UnclampedLerp(sbyte from, sbyte to, double t)
	{
		return (sbyte)UnclampedLerp((int)from, (int)to, t);
	}

	/// <summary>
	/// Returns 'from' linearly interpolated towards 'to' by 't'.
	/// If 't' is 0, returns 'from'. If 't' is 1, returns 'to'.
	/// If 't' is .5, returns the average of 'from' and 'to'.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static sbyte UnclampedLerp(sbyte from, sbyte to, float t)
	{
		return (sbyte)UnclampedLerp((int)from, (int)to, t);
	}

	/// <summary>
	/// Returns 'range.Min' linearly interpolated towards 'range.Max' by 't'.
	/// If 't' is 0, returns 'range.Min'. If 't' is 1, returns 'range.Max'.
	/// If 't' is .5, returns the average of 'range.Min' and 'range.Max'.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static sbyte UnclampedLerp(Range<sbyte> range, double t)
	{
		return UnclampedLerp(range.Min, range.Max, t);
	}

	/// <summary>
	/// Returns 'range.Min' linearly interpolated towards 'range.Max' by 't'.
	/// If 't' is 0, returns 'range.Min'. If 't' is 1, returns 'range.Max'.
	/// If 't' is .5, returns the average of 'range.Min' and 'range.Max'.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static sbyte UnclampedLerp(Range<sbyte> range, float t)
	{
		return UnclampedLerp(range.Min, range.Max, t);
	}

	/// <summary>
	/// Returns 'from' interpolated towards 'to' by 't'.
	/// The 't' field will be clamped to the range [0,1].
	/// If 't' is 0, returns 'from'. If 't' is 1, returns 'to'.
	/// The returned value will be "eased in" such that it increases more quickly as 't' increases.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static double EaseIn(double from, double to, double t)
	{
		t = Min(Max(t, 0.0), 1.0);
		return (to - from) * t * t * t + from;
	}

	/// <summary>
	/// Returns 'range.Min' interpolated towards 'range.Max' by 't'.
	/// The 't' field will be clamped to the range [0,1].
	/// If 't' is 0, returns 'range.Min'. If 't' is 1, returns 'range.Max'.
	/// The returned value will be "eased in" such that it increases more quickly as 't' increases.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static double EaseIn(Range<double> range, double t)
	{
		return EaseIn(range.Min, range.Max, t);
	}

	/// <summary>
	/// Returns 'from' interpolated towards 'to' by 't'.
	/// The 't' field will be clamped to the range [0,1].
	/// If 't' is 0, returns 'from'. If 't' is 1, returns 'to'.
	/// The returned value will be "eased in" such that it increases more quickly as 't' increases.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static float EaseIn(float from, float to, float t)
	{
		t = Min(Max(t, 0f), 1f);
		return (to - from) * t * t * t + from;
	}

	/// <summary>
	/// Returns 'range.Min' interpolated towards 'range.Max' by 't'.
	/// The 't' field will be clamped to the range [0,1].
	/// If 't' is 0, returns 'range.Min'. If 't' is 1, returns 'range.Max'.
	/// The returned value will be "eased in" such that it increases more quickly as 't' increases.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static float EaseIn(Range<float> range, float t)
	{
		return EaseIn(range.Min, range.Max, t);
	}

	/// <summary>
	/// Returns 'from' interpolated towards 'to' by 't'.
	/// The 't' field will be clamped to the range [0,1].
	/// If 't' is 0, returns 'from'. If 't' is 1, returns 'to'.
	/// The returned value will be "eased in" such that it increases more quickly as 't' increases.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static long EaseIn(long from, long to, double t)
	{
		t = Min(Max(t, 0.0), 1.0);
		return (long)((double)(to - from) * t * t * t) + from;
	}

	/// <summary>
	/// Returns 'from' interpolated towards 'to' by 't'.
	/// The 't' field will be clamped to the range [0,1].
	/// If 't' is 0, returns 'from'. If 't' is 1, returns 'to'.
	/// The returned value will be "eased in" such that it increases more quickly as 't' increases.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static long EaseIn(long from, long to, float t)
	{
		t = Min(Max(t, 0f), 1f);
		return (long)((float)(to - from) * t * t * t) + from;
	}

	/// <summary>
	/// Returns 'range.Min' interpolated towards 'range.Max' by 't'.
	/// The 't' field will be clamped to the range [0,1].
	/// If 't' is 0, returns 'range.Min'. If 't' is 1, returns 'range.Max'.
	/// The returned value will be "eased in" such that it increases more quickly as 't' increases.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static long EaseIn(Range<long> range, double t)
	{
		return EaseIn(range.Min, range.Max, t);
	}

	/// <summary>
	/// Returns 'range.Min' interpolated towards 'range.Max' by 't'.
	/// The 't' field will be clamped to the range [0,1].
	/// If 't' is 0, returns 'range.Min'. If 't' is 1, returns 'range.Max'.
	/// The returned value will be "eased in" such that it increases more quickly as 't' increases.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static long EaseIn(Range<long> range, float t)
	{
		return EaseIn(range.Min, range.Max, t);
	}

	/// <summary>
	/// Returns 'from' interpolated towards 'to' by 't'.
	/// The 't' field will be clamped to the range [0,1].
	/// If 't' is 0, returns 'from'. If 't' is 1, returns 'to'.
	/// The returned value will be "eased in" such that it increases more quickly as 't' increases.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static ulong EaseIn(ulong from, ulong to, double t)
	{
		t = Min(Max(t, 0.0), 1.0);
		return (ulong)((double)(to - from) * t * t * t) + from;
	}

	/// <summary>
	/// Returns 'from' interpolated towards 'to' by 't'.
	/// The 't' field will be clamped to the range [0,1].
	/// If 't' is 0, returns 'from'. If 't' is 1, returns 'to'.
	/// The returned value will be "eased in" such that it increases more quickly as 't' increases.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static ulong EaseIn(ulong from, ulong to, float t)
	{
		t = Min(Max(t, 0f), 1f);
		return (ulong)((float)(to - from) * t * t * t) + from;
	}

	/// <summary>
	/// Returns 'range.Min' interpolated towards 'range.Max' by 't'.
	/// The 't' field will be clamped to the range [0,1].
	/// If 't' is 0, returns 'range.Min'. If 't' is 1, returns 'range.Max'.
	/// The returned value will be "eased in" such that it increases more quickly as 't' increases.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static ulong EaseIn(Range<ulong> range, double t)
	{
		return EaseIn(range.Min, range.Max, t);
	}

	/// <summary>
	/// Returns 'range.Min' interpolated towards 'range.Max' by 't'.
	/// The 't' field will be clamped to the range [0,1].
	/// If 't' is 0, returns 'range.Min'. If 't' is 1, returns 'range.Max'.
	/// The returned value will be "eased in" such that it increases more quickly as 't' increases.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static ulong EaseIn(Range<ulong> range, float t)
	{
		return EaseIn(range.Min, range.Max, t);
	}

	/// <summary>
	/// Returns 'from' interpolated towards 'to' by 't'.
	/// The 't' field will be clamped to the range [0,1].
	/// If 't' is 0, returns 'from'. If 't' is 1, returns 'to'.
	/// The returned value will be "eased in" such that it increases more quickly as 't' increases.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static int EaseIn(int from, int to, double t)
	{
		t = Min(Max(t, 0.0), 1.0);
		return (int)((double)(to - from) * t * t * t) + from;
	}

	/// <summary>
	/// Returns 'from' interpolated towards 'to' by 't'.
	/// The 't' field will be clamped to the range [0,1].
	/// If 't' is 0, returns 'from'. If 't' is 1, returns 'to'.
	/// The returned value will be "eased in" such that it increases more quickly as 't' increases.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static int EaseIn(int from, int to, float t)
	{
		t = Min(Max(t, 0f), 1f);
		return (int)((float)(to - from) * t * t * t) + from;
	}

	/// <summary>
	/// Returns 'range.Min' interpolated towards 'range.Max' by 't'.
	/// The 't' field will be clamped to the range [0,1].
	/// If 't' is 0, returns 'range.Min'. If 't' is 1, returns 'range.Max'.
	/// The returned value will be "eased in" such that it increases more quickly as 't' increases.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static int EaseIn(Range<int> range, double t)
	{
		return EaseIn(range.Min, range.Max, t);
	}

	/// <summary>
	/// Returns 'range.Min' interpolated towards 'range.Max' by 't'.
	/// The 't' field will be clamped to the range [0,1].
	/// If 't' is 0, returns 'range.Min'. If 't' is 1, returns 'range.Max'.
	/// The returned value will be "eased in" such that it increases more quickly as 't' increases.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static int EaseIn(Range<int> range, float t)
	{
		return EaseIn(range.Min, range.Max, t);
	}

	/// <summary>
	/// Returns 'from' interpolated towards 'to' by 't'.
	/// The 't' field will be clamped to the range [0,1].
	/// If 't' is 0, returns 'from'. If 't' is 1, returns 'to'.
	/// The returned value will be "eased in" such that it increases more quickly as 't' increases.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static uint EaseIn(uint from, uint to, double t)
	{
		t = Min(Max(t, 0.0), 1.0);
		return (uint)((double)(to - from) * t * t * t) + from;
	}

	/// <summary>
	/// Returns 'from' interpolated towards 'to' by 't'.
	/// The 't' field will be clamped to the range [0,1].
	/// If 't' is 0, returns 'from'. If 't' is 1, returns 'to'.
	/// The returned value will be "eased in" such that it increases more quickly as 't' increases.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static uint EaseIn(uint from, uint to, float t)
	{
		t = Min(Max(t, 0f), 1f);
		return (uint)((float)(to - from) * t * t * t) + from;
	}

	/// <summary>
	/// Returns 'range.Min' interpolated towards 'range.Max' by 't'.
	/// The 't' field will be clamped to the range [0,1].
	/// If 't' is 0, returns 'range.Min'. If 't' is 1, returns 'range.Max'.
	/// The returned value will be "eased in" such that it increases more quickly as 't' increases.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static uint EaseIn(Range<uint> range, double t)
	{
		return EaseIn(range.Min, range.Max, t);
	}

	/// <summary>
	/// Returns 'range.Min' interpolated towards 'range.Max' by 't'.
	/// The 't' field will be clamped to the range [0,1].
	/// If 't' is 0, returns 'range.Min'. If 't' is 1, returns 'range.Max'.
	/// The returned value will be "eased in" such that it increases more quickly as 't' increases.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static uint EaseIn(Range<uint> range, float t)
	{
		return EaseIn(range.Min, range.Max, t);
	}

	/// <summary>
	/// Returns 'from' interpolated towards 'to' by 't'.
	/// The 't' field will be clamped to the range [0,1].
	/// If 't' is 0, returns 'from'. If 't' is 1, returns 'to'.
	/// The returned value will be "eased in" such that it increases more quickly as 't' increases.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static short EaseIn(short from, short to, double t)
	{
		return (short)EaseIn((int)from, (int)to, t);
	}

	/// <summary>
	/// Returns 'from' interpolated towards 'to' by 't'.
	/// The 't' field will be clamped to the range [0,1].
	/// If 't' is 0, returns 'from'. If 't' is 1, returns 'to'.
	/// The returned value will be "eased in" such that it increases more quickly as 't' increases.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static short EaseIn(short from, short to, float t)
	{
		return (short)EaseIn((int)from, (int)to, t);
	}

	/// <summary>
	/// Returns 'range.Min' interpolated towards 'range.Max' by 't'.
	/// The 't' field will be clamped to the range [0,1].
	/// If 't' is 0, returns 'range.Min'. If 't' is 1, returns 'range.Max'.
	/// The returned value will be "eased in" such that it increases more quickly as 't' increases.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static short EaseIn(Range<short> range, double t)
	{
		return EaseIn(range.Min, range.Max, t);
	}

	/// <summary>
	/// Returns 'range.Min' interpolated towards 'range.Max' by 't'.
	/// The 't' field will be clamped to the range [0,1].
	/// If 't' is 0, returns 'range.Min'. If 't' is 1, returns 'range.Max'.
	/// The returned value will be "eased in" such that it increases more quickly as 't' increases.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static short EaseIn(Range<short> range, float t)
	{
		return EaseIn(range.Min, range.Max, t);
	}

	/// <summary>
	/// Returns 'from' interpolated towards 'to' by 't'.
	/// The 't' field will be clamped to the range [0,1].
	/// If 't' is 0, returns 'from'. If 't' is 1, returns 'to'.
	/// The returned value will be "eased in" such that it increases more quickly as 't' increases.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static ushort EaseIn(ushort from, ushort to, double t)
	{
		return (ushort)EaseIn((uint)from, (uint)to, t);
	}

	/// <summary>
	/// Returns 'from' interpolated towards 'to' by 't'.
	/// The 't' field will be clamped to the range [0,1].
	/// If 't' is 0, returns 'from'. If 't' is 1, returns 'to'.
	/// The returned value will be "eased in" such that it increases more quickly as 't' increases.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static ushort EaseIn(ushort from, ushort to, float t)
	{
		return (ushort)EaseIn((uint)from, (uint)to, t);
	}

	/// <summary>
	/// Returns 'range.Min' interpolated towards 'range.Max' by 't'.
	/// The 't' field will be clamped to the range [0,1].
	/// If 't' is 0, returns 'range.Min'. If 't' is 1, returns 'range.Max'.
	/// The returned value will be "eased in" such that it increases more quickly as 't' increases.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static ushort EaseIn(Range<ushort> range, double t)
	{
		return EaseIn(range.Min, range.Max, t);
	}

	/// <summary>
	/// Returns 'range.Min' interpolated towards 'range.Max' by 't'.
	/// The 't' field will be clamped to the range [0,1].
	/// If 't' is 0, returns 'range.Min'. If 't' is 1, returns 'range.Max'.
	/// The returned value will be "eased in" such that it increases more quickly as 't' increases.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static ushort EaseIn(Range<ushort> range, float t)
	{
		return EaseIn(range.Min, range.Max, t);
	}

	/// <summary>
	/// Returns 'from' interpolated towards 'to' by 't'.
	/// The 't' field will be clamped to the range [0,1].
	/// If 't' is 0, returns 'from'. If 't' is 1, returns 'to'.
	/// The returned value will be "eased in" such that it increases more quickly as 't' increases.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static byte EaseIn(byte from, byte to, double t)
	{
		return (byte)EaseIn((uint)from, (uint)to, t);
	}

	/// <summary>
	/// Returns 'from' interpolated towards 'to' by 't'.
	/// The 't' field will be clamped to the range [0,1].
	/// If 't' is 0, returns 'from'. If 't' is 1, returns 'to'.
	/// The returned value will be "eased in" such that it increases more quickly as 't' increases.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static byte EaseIn(byte from, byte to, float t)
	{
		return (byte)EaseIn((uint)from, (uint)to, t);
	}

	/// <summary>
	/// Returns 'range.Min' interpolated towards 'range.Max' by 't'.
	/// The 't' field will be clamped to the range [0,1].
	/// If 't' is 0, returns 'range.Min'. If 't' is 1, returns 'range.Max'.
	/// The returned value will be "eased in" such that it increases more quickly as 't' increases.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static byte EaseIn(Range<byte> range, double t)
	{
		return EaseIn(range.Min, range.Max, t);
	}

	/// <summary>
	/// Returns 'range.Min' interpolated towards 'range.Max' by 't'.
	/// The 't' field will be clamped to the range [0,1].
	/// If 't' is 0, returns 'range.Min'. If 't' is 1, returns 'range.Max'.
	/// The returned value will be "eased in" such that it increases more quickly as 't' increases.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static byte EaseIn(Range<byte> range, float t)
	{
		return EaseIn(range.Min, range.Max, t);
	}

	/// <summary>
	/// Returns 'from' interpolated towards 'to' by 't'.
	/// The 't' field will be clamped to the range [0,1].
	/// If 't' is 0, returns 'from'. If 't' is 1, returns 'to'.
	/// The returned value will be "eased in" such that it increases more quickly as 't' increases.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static sbyte EaseIn(sbyte from, sbyte to, double t)
	{
		return (sbyte)EaseIn((int)from, (int)to, t);
	}

	/// <summary>
	/// Returns 'from' interpolated towards 'to' by 't'.
	/// The 't' field will be clamped to the range [0,1].
	/// If 't' is 0, returns 'from'. If 't' is 1, returns 'to'.
	/// The returned value will be "eased in" such that it increases more quickly as 't' increases.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static sbyte EaseIn(sbyte from, sbyte to, float t)
	{
		return (sbyte)EaseIn((int)from, (int)to, t);
	}

	/// <summary>
	/// Returns 'range.Min' interpolated towards 'range.Max' by 't'.
	/// The 't' field will be clamped to the range [0,1].
	/// If 't' is 0, returns 'range.Min'. If 't' is 1, returns 'range.Max'.
	/// The returned value will be "eased in" such that it increases more quickly as 't' increases.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static sbyte EaseIn(Range<sbyte> range, double t)
	{
		return EaseIn(range.Min, range.Max, t);
	}

	/// <summary>
	/// Returns 'range.Min' interpolated towards 'range.Max' by 't'.
	/// The 't' field will be clamped to the range [0,1].
	/// If 't' is 0, returns 'range.Min'. If 't' is 1, returns 'range.Max'.
	/// The returned value will be "eased in" such that it increases more quickly as 't' increases.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static sbyte EaseIn(Range<sbyte> range, float t)
	{
		return EaseIn(range.Min, range.Max, t);
	}

	/// <summary>
	/// Returns 'from' interpolated towards 'to' by 't'.
	/// The 't' field will be clamped to the range [0,1].
	/// If 't' is 0, returns 'from'. If 't' is 1, returns 'to'.
	/// The returned value will be "eased out" such that it increases more slowly as 't' increases.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static double EaseOut(double from, double to, double t)
	{
		t = Min(Max(t, 0.0), 1.0);
		t--;
		return (to - from) * (t * t * t + 1.0) + from;
	}

	/// <summary>
	/// Returns 'range.Min' interpolated towards 'range.Max' by 't'.
	/// The 't' field will be clamped to the range [0,1].
	/// If 't' is 0, returns 'range.Min'. If 't' is 1, returns 'range.Max'.
	/// The returned value will be "eased out" such that it increases more slowly as 't' increases.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static double EaseOut(Range<double> range, double t)
	{
		return EaseOut(range.Min, range.Max, t);
	}

	/// <summary>
	/// Returns 'from' interpolated towards 'to' by 't'.
	/// The 't' field will be clamped to the range [0,1].
	/// If 't' is 0, returns 'from'. If 't' is 1, returns 'to'.
	/// The returned value will be "eased out" such that it increases more slowly as 't' increases.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static float EaseOut(float from, float to, float t)
	{
		t = Min(Max(t, 0f), 1f);
		t--;
		return (to - from) * (t * t * t + 1f) + from;
	}

	/// <summary>
	/// Returns 'range.Min' interpolated towards 'range.Max' by 't'.
	/// The 't' field will be clamped to the range [0,1].
	/// If 't' is 0, returns 'range.Min'. If 't' is 1, returns 'range.Max'.
	/// The returned value will be "eased out" such that it increases more slowly as 't' increases.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static float EaseOut(Range<float> range, float t)
	{
		return EaseOut(range.Min, range.Max, t);
	}

	/// <summary>
	/// Returns 'from' interpolated towards 'to' by 't'.
	/// The 't' field will be clamped to the range [0,1].
	/// If 't' is 0, returns 'from'. If 't' is 1, returns 'to'.
	/// The returned value will be "eased out" such that it increases more slowly as 't' increases.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static long EaseOut(long from, long to, double t)
	{
		t = Min(Max(t, 0.0), 1.0);
		t--;
		return (long)((double)(to - from) * (t * t * t + 1.0)) + from;
	}

	/// <summary>
	/// Returns 'from' interpolated towards 'to' by 't'.
	/// The 't' field will be clamped to the range [0,1].
	/// If 't' is 0, returns 'from'. If 't' is 1, returns 'to'.
	/// The returned value will be "eased out" such that it increases more slowly as 't' increases.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static long EaseOut(long from, long to, float t)
	{
		t = Min(Max(t, 0f), 1f);
		t--;
		return (long)((float)(to - from) * (t * t * t + 1f)) + from;
	}

	/// <summary>
	/// Returns 'range.Min' interpolated towards 'range.Max' by 't'.
	/// The 't' field will be clamped to the range [0,1].
	/// If 't' is 0, returns 'range.Min'. If 't' is 1, returns 'range.Max'.
	/// The returned value will be "eased out" such that it increases more slowly as 't' increases.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static long EaseOut(Range<long> range, double t)
	{
		return EaseOut(range.Min, range.Max, t);
	}

	/// <summary>
	/// Returns 'range.Min' interpolated towards 'range.Max' by 't'.
	/// The 't' field will be clamped to the range [0,1].
	/// If 't' is 0, returns 'range.Min'. If 't' is 1, returns 'range.Max'.
	/// The returned value will be "eased out" such that it increases more slowly as 't' increases.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static long EaseOut(Range<long> range, float t)
	{
		return EaseOut(range.Min, range.Max, t);
	}

	/// <summary>
	/// Returns 'from' interpolated towards 'to' by 't'.
	/// The 't' field will be clamped to the range [0,1].
	/// If 't' is 0, returns 'from'. If 't' is 1, returns 'to'.
	/// The returned value will be "eased out" such that it increases more slowly as 't' increases.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static ulong EaseOut(ulong from, ulong to, double t)
	{
		t = Min(Max(t, 0.0), 1.0);
		t--;
		return (ulong)((double)(to - from) * (t * t * t + 1.0)) + from;
	}

	/// <summary>
	/// Returns 'from' interpolated towards 'to' by 't'.
	/// The 't' field will be clamped to the range [0,1].
	/// If 't' is 0, returns 'from'. If 't' is 1, returns 'to'.
	/// The returned value will be "eased out" such that it increases more slowly as 't' increases.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static ulong EaseOut(ulong from, ulong to, float t)
	{
		t = Min(Max(t, 0f), 1f);
		t--;
		return (ulong)((float)(to - from) * (t * t * t + 1f)) + from;
	}

	/// <summary>
	/// Returns 'range.Min' interpolated towards 'range.Max' by 't'.
	/// The 't' field will be clamped to the range [0,1].
	/// If 't' is 0, returns 'range.Min'. If 't' is 1, returns 'range.Max'.
	/// The returned value will be "eased out" such that it increases more slowly as 't' increases.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static ulong EaseOut(Range<ulong> range, double t)
	{
		return EaseOut(range.Min, range.Max, t);
	}

	/// <summary>
	/// Returns 'range.Min' interpolated towards 'range.Max' by 't'.
	/// The 't' field will be clamped to the range [0,1].
	/// If 't' is 0, returns 'range.Min'. If 't' is 1, returns 'range.Max'.
	/// The returned value will be "eased out" such that it increases more slowly as 't' increases.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static ulong EaseOut(Range<ulong> range, float t)
	{
		return EaseOut(range.Min, range.Max, t);
	}

	/// <summary>
	/// Returns 'from' interpolated towards 'to' by 't'.
	/// The 't' field will be clamped to the range [0,1].
	/// If 't' is 0, returns 'from'. If 't' is 1, returns 'to'.
	/// The returned value will be "eased out" such that it increases more slowly as 't' increases.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static int EaseOut(int from, int to, double t)
	{
		t = Min(Max(t, 0.0), 1.0);
		t--;
		return (int)((double)(to - from) * (t * t * t + 1.0)) + from;
	}

	/// <summary>
	/// Returns 'from' interpolated towards 'to' by 't'.
	/// The 't' field will be clamped to the range [0,1].
	/// If 't' is 0, returns 'from'. If 't' is 1, returns 'to'.
	/// The returned value will be "eased out" such that it increases more slowly as 't' increases.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static int EaseOut(int from, int to, float t)
	{
		t = Min(Max(t, 0f), 1f);
		t--;
		return (int)((float)(to - from) * (t * t * t + 1f)) + from;
	}

	/// <summary>
	/// Returns 'range.Min' interpolated towards 'range.Max' by 't'.
	/// The 't' field will be clamped to the range [0,1].
	/// If 't' is 0, returns 'range.Min'. If 't' is 1, returns 'range.Max'.
	/// The returned value will be "eased out" such that it increases more slowly as 't' increases.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static int EaseOut(Range<int> range, double t)
	{
		return EaseOut(range.Min, range.Max, t);
	}

	/// <summary>
	/// Returns 'range.Min' interpolated towards 'range.Max' by 't'.
	/// The 't' field will be clamped to the range [0,1].
	/// If 't' is 0, returns 'range.Min'. If 't' is 1, returns 'range.Max'.
	/// The returned value will be "eased out" such that it increases more slowly as 't' increases.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static int EaseOut(Range<int> range, float t)
	{
		return EaseOut(range.Min, range.Max, t);
	}

	/// <summary>
	/// Returns 'from' interpolated towards 'to' by 't'.
	/// The 't' field will be clamped to the range [0,1].
	/// If 't' is 0, returns 'from'. If 't' is 1, returns 'to'.
	/// The returned value will be "eased out" such that it increases more slowly as 't' increases.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static uint EaseOut(uint from, uint to, double t)
	{
		t = Min(Max(t, 0.0), 1.0);
		t--;
		return (uint)((double)(to - from) * (t * t * t + 1.0)) + from;
	}

	/// <summary>
	/// Returns 'from' interpolated towards 'to' by 't'.
	/// The 't' field will be clamped to the range [0,1].
	/// If 't' is 0, returns 'from'. If 't' is 1, returns 'to'.
	/// The returned value will be "eased out" such that it increases more slowly as 't' increases.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static uint EaseOut(uint from, uint to, float t)
	{
		t = Min(Max(t, 0f), 1f);
		t--;
		return (uint)((float)(to - from) * (t * t * t + 1f)) + from;
	}

	/// <summary>
	/// Returns 'range.Min' interpolated towards 'range.Max' by 't'.
	/// The 't' field will be clamped to the range [0,1].
	/// If 't' is 0, returns 'range.Min'. If 't' is 1, returns 'range.Max'.
	/// The returned value will be "eased out" such that it increases more slowly as 't' increases.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static uint EaseOut(Range<uint> range, double t)
	{
		return EaseOut(range.Min, range.Max, t);
	}

	/// <summary>
	/// Returns 'range.Min' interpolated towards 'range.Max' by 't'.
	/// The 't' field will be clamped to the range [0,1].
	/// If 't' is 0, returns 'range.Min'. If 't' is 1, returns 'range.Max'.
	/// The returned value will be "eased out" such that it increases more slowly as 't' increases.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static uint EaseOut(Range<uint> range, float t)
	{
		return EaseOut(range.Min, range.Max, t);
	}

	/// <summary>
	/// Returns 'from' interpolated towards 'to' by 't'.
	/// The 't' field will be clamped to the range [0,1].
	/// If 't' is 0, returns 'from'. If 't' is 1, returns 'to'.
	/// The returned value will be "eased out" such that it increases more slowly as 't' increases.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static short EaseOut(short from, short to, double t)
	{
		return (short)EaseOut((int)from, (int)to, t);
	}

	/// <summary>
	/// Returns 'from' interpolated towards 'to' by 't'.
	/// The 't' field will be clamped to the range [0,1].
	/// If 't' is 0, returns 'from'. If 't' is 1, returns 'to'.
	/// The returned value will be "eased out" such that it increases more slowly as 't' increases.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static short EaseOut(short from, short to, float t)
	{
		return (short)EaseOut((int)from, (int)to, t);
	}

	/// <summary>
	/// Returns 'range.Min' interpolated towards 'range.Max' by 't'.
	/// The 't' field will be clamped to the range [0,1].
	/// If 't' is 0, returns 'range.Min'. If 't' is 1, returns 'range.Max'.
	/// The returned value will be "eased out" such that it increases more slowly as 't' increases.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static short EaseOut(Range<short> range, double t)
	{
		return EaseOut(range.Min, range.Max, t);
	}

	/// <summary>
	/// Returns 'range.Min' interpolated towards 'range.Max' by 't'.
	/// The 't' field will be clamped to the range [0,1].
	/// If 't' is 0, returns 'range.Min'. If 't' is 1, returns 'range.Max'.
	/// The returned value will be "eased out" such that it increases more slowly as 't' increases.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static short EaseOut(Range<short> range, float t)
	{
		return EaseOut(range.Min, range.Max, t);
	}

	/// <summary>
	/// Returns 'from' interpolated towards 'to' by 't'.
	/// The 't' field will be clamped to the range [0,1].
	/// If 't' is 0, returns 'from'. If 't' is 1, returns 'to'.
	/// The returned value will be "eased out" such that it increases more slowly as 't' increases.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static ushort EaseOut(ushort from, ushort to, double t)
	{
		return (ushort)EaseOut((uint)from, (uint)to, t);
	}

	/// <summary>
	/// Returns 'from' interpolated towards 'to' by 't'.
	/// The 't' field will be clamped to the range [0,1].
	/// If 't' is 0, returns 'from'. If 't' is 1, returns 'to'.
	/// The returned value will be "eased out" such that it increases more slowly as 't' increases.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static ushort EaseOut(ushort from, ushort to, float t)
	{
		return (ushort)EaseOut((uint)from, (uint)to, t);
	}

	/// <summary>
	/// Returns 'range.Min' interpolated towards 'range.Max' by 't'.
	/// The 't' field will be clamped to the range [0,1].
	/// If 't' is 0, returns 'range.Min'. If 't' is 1, returns 'range.Max'.
	/// The returned value will be "eased out" such that it increases more slowly as 't' increases.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static ushort EaseOut(Range<ushort> range, double t)
	{
		return EaseOut(range.Min, range.Max, t);
	}

	/// <summary>
	/// Returns 'range.Min' interpolated towards 'range.Max' by 't'.
	/// The 't' field will be clamped to the range [0,1].
	/// If 't' is 0, returns 'range.Min'. If 't' is 1, returns 'range.Max'.
	/// The returned value will be "eased out" such that it increases more slowly as 't' increases.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static ushort EaseOut(Range<ushort> range, float t)
	{
		return EaseOut(range.Min, range.Max, t);
	}

	/// <summary>
	/// Returns 'from' interpolated towards 'to' by 't'.
	/// The 't' field will be clamped to the range [0,1].
	/// If 't' is 0, returns 'from'. If 't' is 1, returns 'to'.
	/// The returned value will be "eased out" such that it increases more slowly as 't' increases.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static byte EaseOut(byte from, byte to, double t)
	{
		return (byte)EaseOut((uint)from, (uint)to, t);
	}

	/// <summary>
	/// Returns 'from' interpolated towards 'to' by 't'.
	/// The 't' field will be clamped to the range [0,1].
	/// If 't' is 0, returns 'from'. If 't' is 1, returns 'to'.
	/// The returned value will be "eased out" such that it increases more slowly as 't' increases.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static byte EaseOut(byte from, byte to, float t)
	{
		return (byte)EaseOut((uint)from, (uint)to, t);
	}

	/// <summary>
	/// Returns 'range.Min' interpolated towards 'range.Max' by 't'.
	/// The 't' field will be clamped to the range [0,1].
	/// If 't' is 0, returns 'range.Min'. If 't' is 1, returns 'range.Max'.
	/// The returned value will be "eased out" such that it increases more slowly as 't' increases.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static byte EaseOut(Range<byte> range, double t)
	{
		return EaseOut(range.Min, range.Max, t);
	}

	/// <summary>
	/// Returns 'range.Min' interpolated towards 'range.Max' by 't'.
	/// The 't' field will be clamped to the range [0,1].
	/// If 't' is 0, returns 'range.Min'. If 't' is 1, returns 'range.Max'.
	/// The returned value will be "eased out" such that it increases more slowly as 't' increases.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static byte EaseOut(Range<byte> range, float t)
	{
		return EaseOut(range.Min, range.Max, t);
	}

	/// <summary>
	/// Returns 'from' interpolated towards 'to' by 't'.
	/// The 't' field will be clamped to the range [0,1].
	/// If 't' is 0, returns 'from'. If 't' is 1, returns 'to'.
	/// The returned value will be "eased out" such that it increases more slowly as 't' increases.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static sbyte EaseOut(sbyte from, sbyte to, double t)
	{
		return (sbyte)EaseOut((int)from, (int)to, t);
	}

	/// <summary>
	/// Returns 'from' interpolated towards 'to' by 't'.
	/// The 't' field will be clamped to the range [0,1].
	/// If 't' is 0, returns 'from'. If 't' is 1, returns 'to'.
	/// The returned value will be "eased out" such that it increases more slowly as 't' increases.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static sbyte EaseOut(sbyte from, sbyte to, float t)
	{
		return (sbyte)EaseOut((int)from, (int)to, t);
	}

	/// <summary>
	/// Returns 'range.Min' interpolated towards 'range.Max' by 't'.
	/// The 't' field will be clamped to the range [0,1].
	/// If 't' is 0, returns 'range.Min'. If 't' is 1, returns 'range.Max'.
	/// The returned value will be "eased out" such that it increases more slowly as 't' increases.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static sbyte EaseOut(Range<sbyte> range, double t)
	{
		return EaseOut(range.Min, range.Max, t);
	}

	/// <summary>
	/// Returns 'range.Min' interpolated towards 'range.Max' by 't'.
	/// The 't' field will be clamped to the range [0,1].
	/// If 't' is 0, returns 'range.Min'. If 't' is 1, returns 'range.Max'.
	/// The returned value will be "eased out" such that it increases more slowly as 't' increases.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static sbyte EaseOut(Range<sbyte> range, float t)
	{
		return EaseOut(range.Min, range.Max, t);
	}

	/// <summary>
	/// Returns 'from' interpolated towards 'to' by 't'.
	/// The 't' field will be clamped to the range [0,1].
	/// If 't' is 0, returns 'from'. If 't' is 1, returns 'to'.
	/// The returned value will be "eased in and out" such that it increases slowly when t is near 0 or near 1.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static double EaseInOut(double from, double to, double t)
	{
		return Lerp(from, to, t * t * (3.0 - 2.0 * t));
	}

	/// <summary>
	/// Returns 'range.Min' interpolated towards 'range.Max' by 't'.
	/// The 't' field will be clamped to the range [0,1].
	/// If 't' is 0, returns 'range.Min'. If 't' is 1, returns 'range.Max'.
	/// The returned value will be "eased in and out" such that it increases slowly when t is near 0 or near 1.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static double EaseInOut(Range<double> range, double t)
	{
		return EaseInOut(range.Min, range.Max, t);
	}

	/// <summary>
	/// Returns 'from' interpolated towards 'to' by 't'.
	/// The 't' field will be clamped to the range [0,1].
	/// If 't' is 0, returns 'from'. If 't' is 1, returns 'to'.
	/// The returned value will be "eased in and out" such that it increases slowly when t is near 0 or near 1.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static float EaseInOut(float from, float to, float t)
	{
		return Lerp(from, to, t * t * (3f - 2f * t));
	}

	/// <summary>
	/// Returns 'range.Min' interpolated towards 'range.Max' by 't'.
	/// The 't' field will be clamped to the range [0,1].
	/// If 't' is 0, returns 'range.Min'. If 't' is 1, returns 'range.Max'.
	/// The returned value will be "eased in and out" such that it increases slowly when t is near 0 or near 1.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static float EaseInOut(Range<float> range, float t)
	{
		return EaseInOut(range.Min, range.Max, t);
	}

	/// <summary>
	/// Returns 'from' interpolated towards 'to' by 't'.
	/// The 't' field will be clamped to the range [0,1].
	/// If 't' is 0, returns 'from'. If 't' is 1, returns 'to'.
	/// The returned value will be "eased in and out" such that it increases slowly when t is near 0 or near 1.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static long EaseInOut(long from, long to, double t)
	{
		return Lerp(from, to, t * t * (3.0 - 2.0 * t));
	}

	/// <summary>
	/// Returns 'from' interpolated towards 'to' by 't'.
	/// The 't' field will be clamped to the range [0,1].
	/// If 't' is 0, returns 'from'. If 't' is 1, returns 'to'.
	/// The returned value will be "eased in and out" such that it increases slowly when t is near 0 or near 1.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static long EaseInOut(long from, long to, float t)
	{
		return Lerp(from, to, t * t * (3f - 2f * t));
	}

	/// <summary>
	/// Returns 'range.Min' interpolated towards 'range.Max' by 't'.
	/// The 't' field will be clamped to the range [0,1].
	/// If 't' is 0, returns 'range.Min'. If 't' is 1, returns 'range.Max'.
	/// The returned value will be "eased in and out" such that it increases slowly when t is near 0 or near 1.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static long EaseInOut(Range<long> range, double t)
	{
		return EaseInOut(range.Min, range.Max, t);
	}

	/// <summary>
	/// Returns 'range.Min' interpolated towards 'range.Max' by 't'.
	/// The 't' field will be clamped to the range [0,1].
	/// If 't' is 0, returns 'range.Min'. If 't' is 1, returns 'range.Max'.
	/// The returned value will be "eased in and out" such that it increases slowly when t is near 0 or near 1.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static long EaseInOut(Range<long> range, float t)
	{
		return EaseInOut(range.Min, range.Max, t);
	}

	/// <summary>
	/// Returns 'from' interpolated towards 'to' by 't'.
	/// The 't' field will be clamped to the range [0,1].
	/// If 't' is 0, returns 'from'. If 't' is 1, returns 'to'.
	/// The returned value will be "eased in and out" such that it increases slowly when t is near 0 or near 1.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static ulong EaseInOut(ulong from, ulong to, double t)
	{
		return Lerp(from, to, t * t * (3.0 - 2.0 * t));
	}

	/// <summary>
	/// Returns 'from' interpolated towards 'to' by 't'.
	/// The 't' field will be clamped to the range [0,1].
	/// If 't' is 0, returns 'from'. If 't' is 1, returns 'to'.
	/// The returned value will be "eased in and out" such that it increases slowly when t is near 0 or near 1.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static ulong EaseInOut(ulong from, ulong to, float t)
	{
		return Lerp(from, to, t * t * (3f - 2f * t));
	}

	/// <summary>
	/// Returns 'range.Min' interpolated towards 'range.Max' by 't'.
	/// The 't' field will be clamped to the range [0,1].
	/// If 't' is 0, returns 'range.Min'. If 't' is 1, returns 'range.Max'.
	/// The returned value will be "eased in and out" such that it increases slowly when t is near 0 or near 1.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static ulong EaseInOut(Range<ulong> range, double t)
	{
		return EaseInOut(range.Min, range.Max, t);
	}

	/// <summary>
	/// Returns 'range.Min' interpolated towards 'range.Max' by 't'.
	/// The 't' field will be clamped to the range [0,1].
	/// If 't' is 0, returns 'range.Min'. If 't' is 1, returns 'range.Max'.
	/// The returned value will be "eased in and out" such that it increases slowly when t is near 0 or near 1.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static ulong EaseInOut(Range<ulong> range, float t)
	{
		return EaseInOut(range.Min, range.Max, t);
	}

	/// <summary>
	/// Returns 'from' interpolated towards 'to' by 't'.
	/// The 't' field will be clamped to the range [0,1].
	/// If 't' is 0, returns 'from'. If 't' is 1, returns 'to'.
	/// The returned value will be "eased in and out" such that it increases slowly when t is near 0 or near 1.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static int EaseInOut(int from, int to, double t)
	{
		return Lerp(from, to, t * t * (3.0 - 2.0 * t));
	}

	/// <summary>
	/// Returns 'from' interpolated towards 'to' by 't'.
	/// The 't' field will be clamped to the range [0,1].
	/// If 't' is 0, returns 'from'. If 't' is 1, returns 'to'.
	/// The returned value will be "eased in and out" such that it increases slowly when t is near 0 or near 1.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static int EaseInOut(int from, int to, float t)
	{
		return Lerp(from, to, t * t * (3f - 2f * t));
	}

	/// <summary>
	/// Returns 'range.Min' interpolated towards 'range.Max' by 't'.
	/// The 't' field will be clamped to the range [0,1].
	/// If 't' is 0, returns 'range.Min'. If 't' is 1, returns 'range.Max'.
	/// The returned value will be "eased in and out" such that it increases slowly when t is near 0 or near 1.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static int EaseInOut(Range<int> range, double t)
	{
		return EaseInOut(range.Min, range.Max, t);
	}

	/// <summary>
	/// Returns 'range.Min' interpolated towards 'range.Max' by 't'.
	/// The 't' field will be clamped to the range [0,1].
	/// If 't' is 0, returns 'range.Min'. If 't' is 1, returns 'range.Max'.
	/// The returned value will be "eased in and out" such that it increases slowly when t is near 0 or near 1.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static int EaseInOut(Range<int> range, float t)
	{
		return EaseInOut(range.Min, range.Max, t);
	}

	/// <summary>
	/// Returns 'from' interpolated towards 'to' by 't'.
	/// The 't' field will be clamped to the range [0,1].
	/// If 't' is 0, returns 'from'. If 't' is 1, returns 'to'.
	/// The returned value will be "eased in and out" such that it increases slowly when t is near 0 or near 1.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static uint EaseInOut(uint from, uint to, double t)
	{
		return Lerp(from, to, t * t * (3.0 - 2.0 * t));
	}

	/// <summary>
	/// Returns 'from' interpolated towards 'to' by 't'.
	/// The 't' field will be clamped to the range [0,1].
	/// If 't' is 0, returns 'from'. If 't' is 1, returns 'to'.
	/// The returned value will be "eased in and out" such that it increases slowly when t is near 0 or near 1.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static uint EaseInOut(uint from, uint to, float t)
	{
		return Lerp(from, to, t * t * (3f - 2f * t));
	}

	/// <summary>
	/// Returns 'range.Min' interpolated towards 'range.Max' by 't'.
	/// The 't' field will be clamped to the range [0,1].
	/// If 't' is 0, returns 'range.Min'. If 't' is 1, returns 'range.Max'.
	/// The returned value will be "eased in and out" such that it increases slowly when t is near 0 or near 1.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static uint EaseInOut(Range<uint> range, double t)
	{
		return EaseInOut(range.Min, range.Max, t);
	}

	/// <summary>
	/// Returns 'range.Min' interpolated towards 'range.Max' by 't'.
	/// The 't' field will be clamped to the range [0,1].
	/// If 't' is 0, returns 'range.Min'. If 't' is 1, returns 'range.Max'.
	/// The returned value will be "eased in and out" such that it increases slowly when t is near 0 or near 1.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static uint EaseInOut(Range<uint> range, float t)
	{
		return EaseInOut(range.Min, range.Max, t);
	}

	/// <summary>
	/// Returns 'from' interpolated towards 'to' by 't'.
	/// The 't' field will be clamped to the range [0,1].
	/// If 't' is 0, returns 'from'. If 't' is 1, returns 'to'.
	/// The returned value will be "eased in and out" such that it increases slowly when t is near 0 or near 1.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static short EaseInOut(short from, short to, double t)
	{
		return Lerp(from, to, t * t * (3.0 - 2.0 * t));
	}

	/// <summary>
	/// Returns 'from' interpolated towards 'to' by 't'.
	/// The 't' field will be clamped to the range [0,1].
	/// If 't' is 0, returns 'from'. If 't' is 1, returns 'to'.
	/// The returned value will be "eased in and out" such that it increases slowly when t is near 0 or near 1.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static short EaseInOut(short from, short to, float t)
	{
		return Lerp(from, to, t * t * (3f - 2f * t));
	}

	/// <summary>
	/// Returns 'range.Min' interpolated towards 'range.Max' by 't'.
	/// The 't' field will be clamped to the range [0,1].
	/// If 't' is 0, returns 'range.Min'. If 't' is 1, returns 'range.Max'.
	/// The returned value will be "eased in and out" such that it increases slowly when t is near 0 or near 1.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static short EaseInOut(Range<short> range, double t)
	{
		return EaseInOut(range.Min, range.Max, t);
	}

	/// <summary>
	/// Returns 'range.Min' interpolated towards 'range.Max' by 't'.
	/// The 't' field will be clamped to the range [0,1].
	/// If 't' is 0, returns 'range.Min'. If 't' is 1, returns 'range.Max'.
	/// The returned value will be "eased in and out" such that it increases slowly when t is near 0 or near 1.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static short EaseInOut(Range<short> range, float t)
	{
		return EaseInOut(range.Min, range.Max, t);
	}

	/// <summary>
	/// Returns 'from' interpolated towards 'to' by 't'.
	/// The 't' field will be clamped to the range [0,1].
	/// If 't' is 0, returns 'from'. If 't' is 1, returns 'to'.
	/// The returned value will be "eased in and out" such that it increases slowly when t is near 0 or near 1.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static ushort EaseInOut(ushort from, ushort to, double t)
	{
		return Lerp(from, to, t * t * (3.0 - 2.0 * t));
	}

	/// <summary>
	/// Returns 'from' interpolated towards 'to' by 't'.
	/// The 't' field will be clamped to the range [0,1].
	/// If 't' is 0, returns 'from'. If 't' is 1, returns 'to'.
	/// The returned value will be "eased in and out" such that it increases slowly when t is near 0 or near 1.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static ushort EaseInOut(ushort from, ushort to, float t)
	{
		return Lerp(from, to, t * t * (3f - 2f * t));
	}

	/// <summary>
	/// Returns 'range.Min' interpolated towards 'range.Max' by 't'.
	/// The 't' field will be clamped to the range [0,1].
	/// If 't' is 0, returns 'range.Min'. If 't' is 1, returns 'range.Max'.
	/// The returned value will be "eased in and out" such that it increases slowly when t is near 0 or near 1.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static ushort EaseInOut(Range<ushort> range, double t)
	{
		return EaseInOut(range.Min, range.Max, t);
	}

	/// <summary>
	/// Returns 'range.Min' interpolated towards 'range.Max' by 't'.
	/// The 't' field will be clamped to the range [0,1].
	/// If 't' is 0, returns 'range.Min'. If 't' is 1, returns 'range.Max'.
	/// The returned value will be "eased in and out" such that it increases slowly when t is near 0 or near 1.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static ushort EaseInOut(Range<ushort> range, float t)
	{
		return EaseInOut(range.Min, range.Max, t);
	}

	/// <summary>
	/// Returns 'from' interpolated towards 'to' by 't'.
	/// The 't' field will be clamped to the range [0,1].
	/// If 't' is 0, returns 'from'. If 't' is 1, returns 'to'.
	/// The returned value will be "eased in and out" such that it increases slowly when t is near 0 or near 1.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static byte EaseInOut(byte from, byte to, double t)
	{
		return Lerp(from, to, t * t * (3.0 - 2.0 * t));
	}

	/// <summary>
	/// Returns 'from' interpolated towards 'to' by 't'.
	/// The 't' field will be clamped to the range [0,1].
	/// If 't' is 0, returns 'from'. If 't' is 1, returns 'to'.
	/// The returned value will be "eased in and out" such that it increases slowly when t is near 0 or near 1.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static byte EaseInOut(byte from, byte to, float t)
	{
		return Lerp(from, to, t * t * (3f - 2f * t));
	}

	/// <summary>
	/// Returns 'range.Min' interpolated towards 'range.Max' by 't'.
	/// The 't' field will be clamped to the range [0,1].
	/// If 't' is 0, returns 'range.Min'. If 't' is 1, returns 'range.Max'.
	/// The returned value will be "eased in and out" such that it increases slowly when t is near 0 or near 1.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static byte EaseInOut(Range<byte> range, double t)
	{
		return EaseInOut(range.Min, range.Max, t);
	}

	/// <summary>
	/// Returns 'range.Min' interpolated towards 'range.Max' by 't'.
	/// The 't' field will be clamped to the range [0,1].
	/// If 't' is 0, returns 'range.Min'. If 't' is 1, returns 'range.Max'.
	/// The returned value will be "eased in and out" such that it increases slowly when t is near 0 or near 1.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static byte EaseInOut(Range<byte> range, float t)
	{
		return EaseInOut(range.Min, range.Max, t);
	}

	/// <summary>
	/// Returns 'from' interpolated towards 'to' by 't'.
	/// The 't' field will be clamped to the range [0,1].
	/// If 't' is 0, returns 'from'. If 't' is 1, returns 'to'.
	/// The returned value will be "eased in and out" such that it increases slowly when t is near 0 or near 1.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static sbyte EaseInOut(sbyte from, sbyte to, double t)
	{
		return Lerp(from, to, t * t * (3.0 - 2.0 * t));
	}

	/// <summary>
	/// Returns 'from' interpolated towards 'to' by 't'.
	/// The 't' field will be clamped to the range [0,1].
	/// If 't' is 0, returns 'from'. If 't' is 1, returns 'to'.
	/// The returned value will be "eased in and out" such that it increases slowly when t is near 0 or near 1.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static sbyte EaseInOut(sbyte from, sbyte to, float t)
	{
		return Lerp(from, to, t * t * (3f - 2f * t));
	}

	/// <summary>
	/// Returns 'range.Min' interpolated towards 'range.Max' by 't'.
	/// The 't' field will be clamped to the range [0,1].
	/// If 't' is 0, returns 'range.Min'. If 't' is 1, returns 'range.Max'.
	/// The returned value will be "eased in and out" such that it increases slowly when t is near 0 or near 1.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static sbyte EaseInOut(Range<sbyte> range, double t)
	{
		return EaseInOut(range.Min, range.Max, t);
	}

	/// <summary>
	/// Returns 'range.Min' interpolated towards 'range.Max' by 't'.
	/// The 't' field will be clamped to the range [0,1].
	/// If 't' is 0, returns 'range.Min'. If 't' is 1, returns 'range.Max'.
	/// The returned value will be "eased in and out" such that it increases slowly when t is near 0 or near 1.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static sbyte EaseInOut(Range<sbyte> range, float t)
	{
		return EaseInOut(range.Min, range.Max, t);
	}

	/// <summary>
	/// Returns a 't' value that indicates where 'value' exists in the range from 'from' to 'to'.
	/// If 'value' is 'from', returns 0. If 'value' is 'to', returns 1.
	/// If 'value' is halfway between 'from' and 'to', returns .5.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static double InverseLerp(double from, double to, double value)
	{
		if (from == to)
		{
			if (value <= from)
			{
				return 0.0;
			}
			return 1.0;
		}
		double t = (value - from) / (to - from);
		return Min(Max(t, 0.0), 1.0);
	}

	/// <summary>
	/// Returns a 't' value that indicates where 'value' exists in the range from 'range.Min' to 'range.Max'.
	/// If 'value' is 'range.Min', returns 0. If 'value' is 'range.Max', returns 1.
	/// If 'value' is halfway between 'range.Min' and 'range.Max', returns .5.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static double InverseLerp(Range<double> range, double value)
	{
		return InverseLerp(range.Min, range.Max, value);
	}

	/// <summary>
	/// Returns a 't' value that indicates where 'value' exists in the range from 'from' to 'to'.
	/// If 'value' is 'from', returns 0. If 'value' is 'to', returns 1.
	/// If 'value' is halfway between 'from' and 'to', returns .5.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static float InverseLerp(float from, float to, float value)
	{
		if (from == to)
		{
			if (value <= from)
			{
				return 0f;
			}
			return 1f;
		}
		float t = (value - from) / (to - from);
		return Min(Max(t, 0f), 1f);
	}

	/// <summary>
	/// Returns a 't' value that indicates where 'value' exists in the range from 'range.Min' to 'range.Max'.
	/// If 'value' is 'range.Min', returns 0. If 'value' is 'range.Max', returns 1.
	/// If 'value' is halfway between 'range.Min' and 'range.Max', returns .5.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static float InverseLerp(Range<float> range, float value)
	{
		return InverseLerp(range.Min, range.Max, value);
	}

	/// <summary>
	/// Returns a 't' value that indicates where 'value' exists in the range from 'from' to 'to'.
	/// If 'value' is 'from', returns 0. If 'value' is 'to', returns 1.
	/// If 'value' is halfway between 'from' and 'to', returns .5.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static double UnclampedInverseLerp(double from, double to, double value)
	{
		return (value - from) / (to - from);
	}

	/// <summary>
	/// Returns a 't' value that indicates where 'value' exists in the range from 'range.Min' to 'range.Max'.
	/// If 'value' is 'range.Min', returns 0. If 'value' is 'range.Max', returns 1.
	/// If 'value' is halfway between 'range.Min' and 'range.Max', returns .5.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static double UnclampedInverseLerp(Range<double> range, double value)
	{
		return UnclampedInverseLerp(range.Min, range.Max, value);
	}

	/// <summary>
	/// Returns a 't' value that indicates where 'value' exists in the range from 'from' to 'to'.
	/// If 'value' is 'from', returns 0. If 'value' is 'to', returns 1.
	/// If 'value' is halfway between 'from' and 'to', returns .5.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static float UnclampedInverseLerp(float from, float to, float value)
	{
		return (value - from) / (to - from);
	}

	/// <summary>
	/// Returns a 't' value that indicates where 'value' exists in the range from 'range.Min' to 'range.Max'.
	/// If 'value' is 'range.Min', returns 0. If 'value' is 'range.Max', returns 1.
	/// If 'value' is halfway between 'range.Min' and 'range.Max', returns .5.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static float UnclampedInverseLerp(Range<float> range, float value)
	{
		return UnclampedInverseLerp(range.Min, range.Max, value);
	}

	/// <summary>
	/// Returns <paramref name="value" /> mapped from the source range to the target range.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static float Map(float value, float sourceMin, float sourceMax, float targetMin, float targetMax)
	{
		value = Min(sourceMax, Max(sourceMin, value));
		return (value - sourceMin) / (sourceMax - sourceMin) * (targetMax - targetMin) + targetMin;
	}

	/// <summary>
	/// Returns <paramref name="value" /> mapped from the source range to the target range, applying an <paramref name="exponent" /> to the 't' value.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static float Map(float value, float sourceMin, float sourceMax, float targetMin, float targetMax, float exponent)
	{
		value = Min(sourceMax, Max(sourceMin, value));
		return Pow((value - sourceMin) / (sourceMax - sourceMin), exponent) * (targetMax - targetMin) + targetMin;
	}

	/// <summary>
	/// Returns <paramref name="value" /> mapped from the source range to the target range.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static double Map(double value, double sourceMin, double sourceMax, double targetMin, double targetMax)
	{
		value = Min(sourceMax, Max(sourceMin, value));
		return (value - sourceMin) / (sourceMax - sourceMin) * (targetMax - targetMin) + targetMin;
	}

	/// <summary>
	/// Returns <paramref name="value" /> mapped from the source range to the target range, applying an <paramref name="exponent" /> to the 't' value.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static double Map(double value, double sourceMin, double sourceMax, double targetMin, double targetMax, double exponent)
	{
		value = Min(sourceMax, Max(sourceMin, value));
		return Pow((value - sourceMin) / (sourceMax - sourceMin), exponent) * (targetMax - targetMin) + targetMin;
	}

	/// <summary>
	/// Returns <paramref name="value" /> mapped from the source range to the target range, without value clamping.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static float UnclampedMap(float value, float sourceMin, float sourceMax, float targetMin, float targetMax)
	{
		return (value - sourceMin) / (sourceMax - sourceMin) * (targetMax - targetMin) + targetMin;
	}

	/// <summary>
	/// Returns <paramref name="value" /> mapped from the source range to the target range, applying an <paramref name="exponent" /> to the 't' value,
	/// without value clamping.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static float UnclampedMap(float value, float sourceMin, float sourceMax, float targetMin, float targetMax, float exponent)
	{
		return Pow((value - sourceMin) / (sourceMax - sourceMin), exponent) * (targetMax - targetMin) + targetMin;
	}

	/// <summary>
	/// Returns <paramref name="value" /> mapped from the source range to the target range, without value clamping.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static double UnclampedMap(double value, double sourceMin, double sourceMax, double targetMin, double targetMax)
	{
		return (value - sourceMin) / (sourceMax - sourceMin) * (targetMax - targetMin) + targetMin;
	}

	/// <summary>
	/// Returns <paramref name="value" /> mapped from the source range to the target range, applying an <paramref name="exponent" /> to the 't' value,
	/// without value clamping.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static double UnclampedMap(double value, double sourceMin, double sourceMax, double targetMin, double targetMax, double exponent)
	{
		return Pow((value - sourceMin) / (sourceMax - sourceMin), exponent) * (targetMax - targetMin) + targetMin;
	}

	/// <summary>
	/// Returns the logarithm of the specified value in the specified base.
	/// </summary>
	public static double Log(double value, double logBase)
	{
		if (double.IsNaN(value))
		{
			return value;
		}
		if (double.IsNaN(logBase))
		{
			return logBase;
		}
		if (logBase == 1.0)
		{
			return double.NaN;
		}
		if (value != 1.0 && (logBase == 0.0 || double.IsPositiveInfinity(logBase)))
		{
			return double.NaN;
		}
		return Log(value) / Log(logBase);
	}

	/// <summary>
	/// Returns the logarithm of the specified value in the specified base.
	/// </summary>
	public static float Log(float value, float logBase)
	{
		if (float.IsNaN(value))
		{
			return value;
		}
		if (float.IsNaN(logBase))
		{
			return logBase;
		}
		if (logBase == 1f)
		{
			return float.NaN;
		}
		if (value != 1f && (logBase == 0f || double.IsPositiveInfinity(logBase)))
		{
			return float.NaN;
		}
		return Log(value) / Log(logBase);
	}

	/// <summary>
	/// Returns the base-E (natural) logarithm of the specified number.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveOptimization)]
	public static double Log(double value)
	{
		__extractWords(out int hx, out int lx, ref value);
		int k = 0;
		if (hx < 1048576)
		{
			if (((hx & 0x7FFFFFFF) | lx) == 0)
			{
				return double.NegativeInfinity;
			}
			if (hx < 0)
			{
				return (value - value) / 0.0;
			}
			k -= 54;
			value *= 18014398509481984.0;
			hx = __getHighWord(ref value);
		}
		if (hx >= 2146435072)
		{
			return value + value;
		}
		k += (hx >> 20) - 1023;
		hx &= 0xFFFFF;
		int i = (hx + 614244) & 0x100000;
		__setHighWord(ref value, hx | (i ^ 0x3FF00000));
		k += i >> 20;
		double f = value - 1.0;
		double dk;
		double R;
		if ((0xFFFFF & (2 + hx)) < 3)
		{
			if (f == 0.0)
			{
				if (k == 0)
				{
					return 0.0;
				}
				dk = k;
				return dk * 0.6931471803691238 + dk * 1.9082149292705877E-10;
			}
			R = f * f * (0.5 - 1.0 / 3.0 * f);
			if (k == 0)
			{
				return f - R;
			}
			dk = k;
			return dk * 0.6931471803691238 - (R - dk * 1.9082149292705877E-10 - f);
		}
		double s = f / (2.0 + f);
		dk = k;
		double z = s * s;
		i = hx - 398458;
		double w = z * z;
		int j = 440401 - hx;
		double t1 = w * (0.3999999999940942 + w * (0.22222198432149784 + w * 0.15313837699209373));
		double t2 = z * (0.6666666666666735 + w * (0.2857142874366239 + w * (0.1818357216161805 + w * 0.14798198605116586)));
		i |= j;
		R = t2 + t1;
		if (i > 0)
		{
			double hfsq = 0.5 * f * f;
			if (k == 0)
			{
				return f - (hfsq - s * (hfsq + R));
			}
			return dk * 0.6931471803691238 - (hfsq - (s * (hfsq + R) + dk * 1.9082149292705877E-10) - f);
		}
		if (k == 0)
		{
			return f - s * (f - R);
		}
		return dk * 0.6931471803691238 - (s * (f - R) - dk * 1.9082149292705877E-10 - f);
	}

	/// <summary>
	/// Returns the base-E (natural) logarithm of the specified number.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveOptimization)]
	public static float Log(float value)
	{
		int ix = BitConverter.SingleToInt32Bits(value);
		int k = 0;
		if (ix < 8388608)
		{
			if ((ix & 0x7FFFFFFF) == 0)
			{
				return float.NegativeInfinity;
			}
			if (ix < 0)
			{
				return (value - value) / 0f;
			}
			k -= 25;
			value *= 33554432f;
			ix = BitConverter.SingleToInt32Bits(value);
		}
		if (ix >= 2139095040)
		{
			return value + value;
		}
		k += (ix >> 23) - 127;
		ix &= 0x7FFFFF;
		int i = (ix + 4913952) & 0x800000;
		value = BitConverter.Int32BitsToSingle(ix | (i ^ 0x3F800000));
		k += i >> 23;
		float f = value - 1f;
		float dk;
		float R;
		if ((0x7FFFFF & (32768 + ix)) < 49152)
		{
			if (f == 0f)
			{
				if (k == 0)
				{
					return 0f;
				}
				dk = k;
				return dk * 0.6931381f + dk * 9.058001E-06f;
			}
			R = f * f * (0.5f - 1f / 3f * f);
			if (k == 0)
			{
				return f - R;
			}
			dk = k;
			return dk * 0.6931381f - (R - dk * 9.058001E-06f - f);
		}
		float s = f / (2f + f);
		dk = k;
		float z = s * s;
		i = ix - 3187664;
		float w = z * z;
		int j = 3523208 - ix;
		float t1 = w * (0.40000972f + w * 0.24279079f);
		float t2 = z * (0.6666666f + w * 0.28498787f);
		i |= j;
		R = t2 + t1;
		if (i > 0)
		{
			float hfsq = 0.5f * f * f;
			if (k == 0)
			{
				return f - (hfsq - s * (hfsq + R));
			}
			return dk * 0.6931381f - (hfsq - (s * (hfsq + R) + dk * 9.058001E-06f) - f);
		}
		if (k == 0)
		{
			return f - s * (f - R);
		}
		return dk * 0.6931381f - (s * (f - R) - dk * 9.058001E-06f - f);
	}

	/// <summary>
	/// Returns the base-10 logarithm of the specified number.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveOptimization)]
	public static double Log10(double value)
	{
		__extractWords(out int hx, out int lx, ref value);
		int k = 0;
		if (hx < 1048576)
		{
			if (((hx & 0x7FFFFFFF) | lx) == 0)
			{
				return double.NegativeInfinity;
			}
			if (hx < 0)
			{
				return (value - value) / 0.0;
			}
			k -= 54;
			value *= 18014398509481984.0;
			hx = __getHighWord(ref value);
		}
		if (hx >= 2146435072)
		{
			return value + value;
		}
		if (hx == 1072693248 && lx == 0)
		{
			return 0.0;
		}
		k += (hx >> 20) - 1023;
		hx &= 0xFFFFF;
		int i = (hx + 614244) & 0x100000;
		__setHighWord(ref value, hx | (i ^ 0x3FF00000));
		k += i >> 20;
		double y = k;
		double f = value - 1.0;
		double hfsq = 0.5 * f * f;
		double r = __k_log1p(f);
		double hi = f - hfsq;
		__setLowWord(ref hi, 0);
		double lo = f - hi - hfsq + r;
		double val_hi = hi * 0.4342944818781689;
		double y2 = y * 0.30102999566361177;
		double val_lo = y * 3.694239077158931E-13 + (lo + hi) * 2.5082946711645275E-11 + lo * 0.4342944818781689;
		double w = y2 + val_hi;
		val_lo += y2 - w + val_hi;
		val_hi = w;
		return val_lo + val_hi;
	}

	/// <summary>
	/// Returns the base-10 logarithm of the specified number.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveOptimization)]
	public static float Log10(float value)
	{
		int hx = BitConverter.SingleToInt32Bits(value);
		int k = 0;
		if (hx < 8388608)
		{
			if ((hx & 0x7FFFFFFF) == 0)
			{
				return float.NegativeInfinity;
			}
			if (hx < 0)
			{
				return (value - value) / 0f;
			}
			k -= 25;
			value *= 33554432f;
			hx = BitConverter.SingleToInt32Bits(value);
		}
		if (hx >= 2139095040)
		{
			return value + value;
		}
		if (hx == 1065353216)
		{
			return 0f;
		}
		k += (hx >> 23) - 127;
		hx &= 0x7FFFFF;
		int i = (hx + 4913933) & 0x800000;
		value = BitConverter.Int32BitsToSingle(hx | (i ^ 0x3F800000));
		k += i >> 23;
		float y = k;
		float f = value - 1f;
		float hfsq = 0.5f * f * f;
		float r = __k_log1pf(f);
		float hi = f - hfsq;
		hx = BitConverter.SingleToInt32Bits(hi);
		hi = BitConverter.Int32BitsToSingle(hx & -4096);
		float lo = f - hi - hfsq + r;
		return y * 7.903415E-07f + (lo + hi) * -3.168997E-05f + lo * 0.43432617f + hi * 0.43432617f + y * 0.3010292f;
	}

	/// <summary>
	/// Returns the base-2 logarithm of the specified number.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveOptimization)]
	public static double Log2(double value)
	{
		__extractWords(out int hx, out int lx, ref value);
		int k = 0;
		if (hx < 1048576)
		{
			if (((hx & 0x7FFFFFFF) | lx) == 0)
			{
				return double.NegativeInfinity;
			}
			if (hx < 0)
			{
				return (value - value) / 0.0;
			}
			k -= 54;
			value *= 18014398509481984.0;
			hx = __getHighWord(ref value);
		}
		if (hx >= 2146435072)
		{
			return value + value;
		}
		if (hx == 1072693248 && lx == 0)
		{
			return 0.0;
		}
		k += (hx >> 20) - 1023;
		hx &= 0xFFFFF;
		int i = (hx + 614244) & 0x100000;
		__setHighWord(ref value, hx | (i ^ 0x3FF00000));
		k += i >> 20;
		double y = k;
		double f = value - 1.0;
		double hfsq = 0.5 * f * f;
		double r = __k_log1p(f);
		double hi = f - hfsq;
		__setLowWord(ref hi, 0);
		double lo = f - hi - hfsq + r;
		double val_hi = hi * 1.4426950407214463;
		double val_lo = (lo + hi) * 1.6751713164886512E-10 + lo * 1.4426950407214463;
		double w = y + val_hi;
		val_lo += y - w + val_hi;
		val_hi = w;
		return val_lo + val_hi;
	}

	/// <summary>
	/// Returns the base-2 logarithm of the specified number.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveOptimization)]
	public static float Log2(float value)
	{
		int hx = BitConverter.SingleToInt32Bits(value);
		int k = 0;
		if (hx < 8388608)
		{
			if ((hx & 0x7FFFFFFF) == 0)
			{
				return float.NegativeInfinity;
			}
			if (hx < 0)
			{
				return (value - value) / 0f;
			}
			k -= 25;
			value *= 33554432f;
			hx = BitConverter.SingleToInt32Bits(value);
		}
		if (hx >= 2139095040)
		{
			return value + value;
		}
		if (hx == 1065353216)
		{
			return 0f;
		}
		k += (hx >> 23) - 127;
		hx &= 0x7FFFFF;
		int i = (hx + 4913933) & 0x800000;
		value = BitConverter.Int32BitsToSingle(hx | (i ^ 0x3F800000));
		k += i >> 23;
		float y = k;
		float f = value - 1f;
		float hfsq = 0.5f * f * f;
		float r = __k_log1pf(f);
		float hi = f - hfsq;
		hx = BitConverter.SingleToInt32Bits(hi);
		hi = BitConverter.Int32BitsToSingle(hx & -4096);
		float lo = f - hi - hfsq + r;
		return (lo + hi) * -0.00017605285f + lo * 1.4428711f + hi * 1.4428711f + y;
	}

	/// <summary>
	/// Returns the base-2 integer logarithm of the specified number.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveOptimization)]
	public static long Log2(long value)
	{
		if (value <= 0)
		{
			return -1L;
		}
		int i = 0;
		if (value >= 4294967296L)
		{
			i += 32;
			value >>= 32;
		}
		if (value >= 65536)
		{
			i += 16;
			value >>= 16;
		}
		if (value >= 256)
		{
			i += 8;
			value >>= 8;
		}
		if (value >= 16)
		{
			i += 4;
			value >>= 4;
		}
		if (value >= 4)
		{
			i += 2;
			value >>= 2;
		}
		if (value >= 2)
		{
			i++;
		}
		return i;
	}

	/// <summary>
	/// Returns the base-2 integer logarithm of the specified number.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveOptimization)]
	public static ulong Log2(ulong value)
	{
		if (value == 0)
		{
			return ulong.MaxValue;
		}
		uint i = 0u;
		if (value >= 4294967296L)
		{
			i += 32;
			value >>= 32;
		}
		if (value >= 65536)
		{
			i += 16;
			value >>= 16;
		}
		if (value >= 256)
		{
			i += 8;
			value >>= 8;
		}
		if (value >= 16)
		{
			i += 4;
			value >>= 4;
		}
		if (value >= 4)
		{
			i += 2;
			value >>= 2;
		}
		if (value >= 2)
		{
			i++;
		}
		return i;
	}

	/// <summary>
	/// Returns the base-2 integer logarithm of the specified number.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveOptimization)]
	public static int Log2(int value)
	{
		if (value <= 0)
		{
			return -1;
		}
		int i = 0;
		if (value >= 65536)
		{
			i += 16;
			value >>= 16;
		}
		if (value >= 256)
		{
			i += 8;
			value >>= 8;
		}
		if (value >= 16)
		{
			i += 4;
			value >>= 4;
		}
		if (value >= 4)
		{
			i += 2;
			value >>= 2;
		}
		if (value >= 2)
		{
			i++;
		}
		return i;
	}

	/// <summary>
	/// Returns the base-2 integer logarithm of the specified number.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveOptimization)]
	public static uint Log2(uint value)
	{
		if (value == 0)
		{
			return uint.MaxValue;
		}
		uint i = 0u;
		if (value >= 65536)
		{
			i += 16;
			value >>= 16;
		}
		if (value >= 256)
		{
			i += 8;
			value >>= 8;
		}
		if (value >= 16)
		{
			i += 4;
			value >>= 4;
		}
		if (value >= 4)
		{
			i += 2;
			value >>= 2;
		}
		if (value >= 2)
		{
			i++;
		}
		return i;
	}

	/// <summary>
	/// Returns the base 2 integer logarithm of the specified number.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static int ILogB(double value)
	{
		return Math.ILogB(value);
	}

	/// <summary>
	/// Returns the base 2 integer logarithm of the specified number.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static int ILogB(float value)
	{
		return MathF.ILogB(value);
	}

	/// <summary>
	/// Returns a 't' value that represents a lerp factor to smooth values towards a goal over time.
	/// </summary>
	/// <param name="dt">The current delta-time.</param>
	/// <param name="oneSecondFactor">
	/// The factor of the difference between the values by which the old value will have been moved towards the
	/// new value over a period of one second.
	/// </param>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static double SmoothDamp(Time dt, double oneSecondFactor)
	{
		return 1.0 - Pow(1.0 - oneSecondFactor, dt);
	}

	/// <summary>
	/// Returns a 't' value that represents a lerp factor to smooth values towards a goal over time.
	/// </summary>
	/// <param name="dt">The current delta-time.</param>
	/// <param name="oneSecondFactor">
	/// The factor of the difference between the values by which the old value will have been moved towards the
	/// new value over a period of one second.
	/// </param>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static float SmoothDamp(Time dt, float oneSecondFactor)
	{
		return 1f - Pow(1f - oneSecondFactor, dt);
	}

	/// <summary>
	/// <inheritdoc cref="M:Halfling.Mathx.SmoothDamp(Halfling.Timing.Time,System.Double)" />
	/// </summary>
	/// <param name="dt"><inheritdoc cref="M:Halfling.Mathx.SmoothDamp(Halfling.Timing.Time,System.Double)" /></param>
	/// <param name="halfLife">The time it takes in seconds for the original value to have moved half-way to the new value.</param>
	/// <remarks><paramref name="halfLife" /> can be converted to a one-second factor with: `factor = -log(halfLife)/(2 log(2) - log(3))`</remarks>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static double SmoothDampHalfLife(Time dt, double halfLife)
	{
		return 1.0 - Exp(-0.69314718056 * (double)dt / halfLife);
	}

	/// <inheritdoc cref="M:Halfling.Mathx.SmoothDampHalfLife(Halfling.Timing.Time,System.Double)" />
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static float SmoothDampHalfLife(Time dt, float halfLife)
	{
		return 1f - Exp(-0.6931472f * (float)dt / halfLife);
	}

	/// <summary>
	/// Returns the result of moving 'current' towards 'target' by 'delta'.
	/// The returned value will never move past 'target' even if 'delta' is greater than the difference of 'target' and 'current'.
	/// If 'delta' is negative, 'current' will move away from 'target'.
	/// If 'current' and 'target' are equal, then the value of 'delta' is irrelevant regardless of its sign.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static double MoveToward(double current, double target, double delta)
	{
		double diff = target - current;
		int signDiff = Sign(diff);
		double absDiff = Abs(diff);
		return current + (double)signDiff * Min(delta, absDiff);
	}

	/// <summary>
	/// Returns the result of moving 'current' towards 'target' by 'delta'.
	/// The returned value will never move past 'target' even if 'delta' is greater than the difference of 'target' and 'current'.
	/// If 'delta' is negative, 'current' will move away from 'target'.
	/// If 'current' and 'target' are equal, then the value of 'delta' is irrelevant regardless of its sign.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static float MoveToward(float current, float target, float delta)
	{
		float diff = target - current;
		int signDiff = Sign(diff);
		float absDiff = Abs(diff);
		return current + (float)signDiff * Min(delta, absDiff);
	}

	/// <summary>
	/// Returns the result of moving 'current' towards 'target' by 'delta'.
	/// The returned value will never move past 'target' even if 'delta' is greater than the difference of 'target' and 'current'.
	/// If 'delta' is negative, 'current' will move away from 'target'.
	/// If 'current' and 'target' are equal, then the value of 'delta' is irrelevant regardless of its sign.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static long MoveToward(long current, long target, long delta)
	{
		long diff = target - current;
		int signDiff = Sign(diff);
		long absDiff = Abs(diff);
		return current + signDiff * Min(delta, absDiff);
	}

	/// <summary>
	/// Returns the result of moving 'current' towards 'target' by 'delta'.
	/// The returned value will never move past 'target' even if 'delta' is greater than the difference of 'target' and 'current'.
	/// If 'delta' is negative, 'current' will move away from 'target'.
	/// If 'current' and 'target' are equal, then the value of 'delta' is irrelevant regardless of its sign.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static ulong MoveToward(ulong current, ulong target, long delta)
	{
		long diff = (long)(target - current);
		int signDiff = Sign(diff);
		long absDiff = Abs(diff);
		return current + (ulong)(signDiff * Min(delta, absDiff));
	}

	/// <summary>
	/// Returns the result of moving 'current' towards 'target' by 'delta'.
	/// The returned value will never move past 'target' even if 'delta' is greater than the difference of 'target' and 'current'.
	/// If 'delta' is negative, 'current' will move away from 'target'.
	/// If 'current' and 'target' are equal, then the value of 'delta' is irrelevant regardless of its sign.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static int MoveToward(int current, int target, int delta)
	{
		int diff = target - current;
		int signDiff = Sign(diff);
		int absDiff = Abs(diff);
		return current + signDiff * Min(delta, absDiff);
	}

	/// <summary>
	/// Returns the result of moving 'current' towards 'target' by 'delta'.
	/// The returned value will never move past 'target' even if 'delta' is greater than the difference of 'target' and 'current'.
	/// If 'delta' is negative, 'current' will move away from 'target'.
	/// If 'current' and 'target' are equal, then the value of 'delta' is irrelevant regardless of its sign.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static uint MoveToward(uint current, uint target, int delta)
	{
		int diff = (int)(target - current);
		int signDiff = Sign(diff);
		int absDiff = Abs(diff);
		return current + (uint)(signDiff * Min(delta, absDiff));
	}

	/// <summary>
	/// Returns the result of moving 'current' towards 'target' by 'delta'.
	/// The returned value will never move past 'target' even if 'delta' is greater than the difference of 'target' and 'current'.
	/// If 'delta' is negative, 'current' will move away from 'target'.
	/// If 'current' and 'target' are equal, then the value of 'delta' is irrelevant regardless of its sign.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static short MoveToward(short current, short target, short delta)
	{
		return (short)MoveToward((int)current, (int)target, (int)delta);
	}

	/// <summary>
	/// Returns the result of moving 'current' towards 'target' by 'delta'.
	/// The returned value will never move past 'target' even if 'delta' is greater than the difference of 'target' and 'current'.
	/// If 'delta' is negative, 'current' will move away from 'target'.
	/// If 'current' and 'target' are equal, then the value of 'delta' is irrelevant regardless of its sign.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static ushort MoveToward(ushort current, ushort target, short delta)
	{
		return (ushort)MoveToward((uint)current, (uint)target, (int)delta);
	}

	/// <summary>
	/// Returns the result of moving 'current' towards 'target' by 'delta'.
	/// The returned value will never move past 'target' even if 'delta' is greater than the difference of 'target' and 'current'.
	/// If 'delta' is negative, 'current' will move away from 'target'.
	/// If 'current' and 'target' are equal, then the value of 'delta' is irrelevant regardless of its sign.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static byte MoveToward(byte current, byte target, sbyte delta)
	{
		return (byte)MoveToward((uint)current, (uint)target, (int)delta);
	}

	/// <summary>
	/// Returns the result of moving 'current' towards 'target' by 'delta'.
	/// The returned value will never move past 'target' even if 'delta' is greater than the difference of 'target' and 'current'.
	/// If 'delta' is negative, 'current' will move away from 'target'.
	/// If 'current' and 'target' are equal, then the value of 'delta' is irrelevant regardless of its sign.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static sbyte MoveToward(sbyte current, sbyte target, sbyte delta)
	{
		return (sbyte)MoveToward((int)current, (int)target, (int)delta);
	}

	/// <summary>
	/// Returns the result of moving 'current' by 'delta', but not past 'target', and not any further away from 'target'.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static double ReconcileToward(double current, double target, double delta)
	{
		if (delta > 0.0)
		{
			return Max(Min(current + delta, target), current);
		}
		return Min(Max(current + delta, target), current);
	}

	/// <summary>
	/// Returns the result of moving 'current' by 'delta', but not past 'target', and not any further away from 'target'.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static float ReconcileToward(float current, float target, float delta)
	{
		if (delta > 0f)
		{
			return Max(Min(current + delta, target), current);
		}
		return Min(Max(current + delta, target), current);
	}

	/// <summary>
	/// Returns the result of moving 'current' by 'delta', but not past 'target', and not any further away from 'target'.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static long ReconcileToward(long current, long target, long delta)
	{
		if (delta > 0)
		{
			return Max(Min(current + delta, target), current);
		}
		return Min(Max(current + delta, target), current);
	}

	/// <summary>
	/// Returns the result of moving 'current' by 'delta', but not past 'target', and not any further away from 'target'.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static ulong ReconcileToward(ulong current, ulong target, long delta)
	{
		if (delta > 0)
		{
			return Max(Min(current + (ulong)delta, target), current);
		}
		return Min(Max(current + (ulong)delta, target), current);
	}

	/// <summary>
	/// Returns the result of moving 'current' by 'delta', but not past 'target', and not any further away from 'target'.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static int ReconcileToward(int current, int target, int delta)
	{
		if (delta > 0)
		{
			return Max(Min(current + delta, target), current);
		}
		return Min(Max(current + delta, target), current);
	}

	/// <summary>
	/// Returns the result of moving 'current' by 'delta', but not past 'target', and not any further away from 'target'.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static uint ReconcileToward(uint current, uint target, int delta)
	{
		if (delta > 0)
		{
			return Max(Min(current + (uint)delta, target), current);
		}
		return Min(Max(current + (uint)delta, target), current);
	}

	/// <summary>
	/// Returns the result of moving 'current' by 'delta', but not past 'target', and not any further away from 'target'.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static short ReconcileToward(short current, short target, short delta)
	{
		return (short)ReconcileToward((int)current, (int)target, (int)delta);
	}

	/// <summary>
	/// Returns the result of moving 'current' by 'delta', but not past 'target', and not any further away from 'target'.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static ushort ReconcileToward(ushort current, ushort target, short delta)
	{
		return (ushort)ReconcileToward((uint)current, (uint)target, (int)delta);
	}

	/// <summary>
	/// Returns the result of moving 'current' by 'delta', but not past 'target', and not any further away from 'target'.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static byte ReconcileToward(byte current, byte target, sbyte delta)
	{
		return (byte)ReconcileToward((uint)current, (uint)target, (int)delta);
	}

	/// <summary>
	/// Returns the result of moving 'current' by 'delta', but not past 'target', and not any further away from 'target'.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static sbyte ReconcileToward(sbyte current, sbyte target, sbyte delta)
	{
		return (sbyte)ReconcileToward((int)current, (int)target, (int)delta);
	}

	/// <summary>
	/// Returns the value of 't' ping-ponged over the period from 'start' to 'end' such that it is
	/// always greater than or equal to 'start' and always less than 'end'.
	/// The graph of the returned value will reverse its slope every other iteration.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static double PingPong(double t, double start, double end)
	{
		double period = end - start;
		double twicePeriod = period * 2.0;
		double t2 = (t - start) % twicePeriod;
		if (t2 < period)
		{
			return t2 + start;
		}
		return twicePeriod - t2 + start;
	}

	/// <summary>
	/// Returns the value of 't' ping-ponged over the period from 'range.Min' to 'range.Max' such that it is
	/// always greater than or equal to 'range.Min' and always less than 'range.Max'.
	/// The graph of the returned value will reverse its slope every other iteration.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static double PingPong(double t, Range<double> range)
	{
		return PingPong(t, range.Min, range.Max);
	}

	/// <summary>
	/// Returns the value of 't' ping-ponged over the period from 'start' to 'end' such that it is
	/// always greater than or equal to 'start' and always less than 'end'.
	/// The graph of the returned value will reverse its slope every other iteration.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static float PingPong(float t, float start, float end)
	{
		float period = end - start;
		float twicePeriod = period * 2f;
		float t2 = (t - start) % twicePeriod;
		if (t2 < period)
		{
			return t2 + start;
		}
		return twicePeriod - t2 + start;
	}

	/// <summary>
	/// Returns the value of 't' ping-ponged over the period from 'range.Min' to 'range.Max' such that it is
	/// always greater than or equal to 'range.Min' and always less than 'range.Max'.
	/// The graph of the returned value will reverse its slope every other iteration.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static float PingPong(float t, Range<float> range)
	{
		return PingPong(t, range.Min, range.Max);
	}

	/// <summary>
	/// Returns the value of 't' ping-ponged over the period from 'start' to 'end' such that it is
	/// always greater than or equal to 'start' and always less than 'end'.
	/// The graph of the returned value will reverse its slope every other iteration.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static long PingPong(long t, long start, long end)
	{
		long period = end - start;
		long twicePeriod = period * 2;
		long t2 = (t - start) % twicePeriod;
		if (t2 < period)
		{
			return t2 + start;
		}
		return twicePeriod - t2 + start;
	}

	/// <summary>
	/// Returns the value of 't' ping-ponged over the period from 'range.Min' to 'range.Max' such that it is
	/// always greater than or equal to 'range.Min' and always less than 'range.Max'.
	/// The graph of the returned value will reverse its slope every other iteration.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static long PingPong(long t, Range<long> range)
	{
		return PingPong(t, range.Min, range.Max);
	}

	/// <summary>
	/// Returns the value of 't' ping-ponged over the period from 'start' to 'end' such that it is
	/// always greater than or equal to 'start' and always less than 'end'.
	/// The graph of the returned value will reverse its slope every other iteration.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static ulong PingPong(ulong t, ulong start, ulong end)
	{
		long period = (long)(end - start);
		long twicePeriod = period * 2;
		long t2 = (long)(t - start) % twicePeriod;
		if (t2 < period)
		{
			return (ulong)t2 + start;
		}
		return (ulong)(twicePeriod - t2) + start;
	}

	/// <summary>
	/// Returns the value of 't' ping-ponged over the period from 'range.Min' to 'range.Max' such that it is
	/// always greater than or equal to 'range.Min' and always less than 'range.Max'.
	/// The graph of the returned value will reverse its slope every other iteration.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static ulong PingPong(ulong t, Range<ulong> range)
	{
		return PingPong(t, range.Min, range.Max);
	}

	/// <summary>
	/// Returns the value of 't' ping-ponged over the period from 'start' to 'end' such that it is
	/// always greater than or equal to 'start' and always less than 'end'.
	/// The graph of the returned value will reverse its slope every other iteration.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static int PingPong(int t, int start, int end)
	{
		int period = end - start;
		int twicePeriod = period * 2;
		int t2 = (t - start) % twicePeriod;
		if (t2 < period)
		{
			return t2 + start;
		}
		return twicePeriod - t2 + start;
	}

	/// <summary>
	/// Returns the value of 't' ping-ponged over the period from 'range.Min' to 'range.Max' such that it is
	/// always greater than or equal to 'range.Min' and always less than 'range.Max'.
	/// The graph of the returned value will reverse its slope every other iteration.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static int PingPong(int t, Range<int> range)
	{
		return PingPong(t, range.Min, range.Max);
	}

	/// <summary>
	/// Returns the value of 't' ping-ponged over the period from 'start' to 'end' such that it is
	/// always greater than or equal to 'start' and always less than 'end'.
	/// The graph of the returned value will reverse its slope every other iteration.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static uint PingPong(uint t, uint start, uint end)
	{
		int period = (int)(end - start);
		int twicePeriod = period * 2;
		int t2 = (int)(t - start) % twicePeriod;
		if (t2 < period)
		{
			return (uint)t2 + start;
		}
		return (uint)(twicePeriod - t2) + start;
	}

	/// <summary>
	/// Returns the value of 't' ping-ponged over the period from 'range.Min' to 'range.Max' such that it is
	/// always greater than or equal to 'range.Min' and always less than 'range.Max'.
	/// The graph of the returned value will reverse its slope every other iteration.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static uint PingPong(uint t, Range<uint> range)
	{
		return PingPong(t, range.Min, range.Max);
	}

	/// <summary>
	/// Returns the value of 't' ping-ponged over the period from 'start' to 'end' such that it is
	/// always greater than or equal to 'start' and always less than 'end'.
	/// The graph of the returned value will reverse its slope every other iteration.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static short PingPong(short t, short start, short end)
	{
		return (short)PingPong((int)t, (int)start, (int)end);
	}

	/// <summary>
	/// Returns the value of 't' ping-ponged over the period from 'range.Min' to 'range.Max' such that it is
	/// always greater than or equal to 'range.Min' and always less than 'range.Max'.
	/// The graph of the returned value will reverse its slope every other iteration.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static short PingPong(short t, Range<short> range)
	{
		return PingPong(t, range.Min, range.Max);
	}

	/// <summary>
	/// Returns the value of 't' ping-ponged over the period from 'start' to 'end' such that it is
	/// always greater than or equal to 'start' and always less than 'end'.
	/// The graph of the returned value will reverse its slope every other iteration.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static ushort PingPong(ushort t, ushort start, ushort end)
	{
		return (ushort)PingPong((uint)t, (uint)start, (uint)end);
	}

	/// <summary>
	/// Returns the value of 't' ping-ponged over the period from 'range.Min' to 'range.Max' such that it is
	/// always greater than or equal to 'range.Min' and always less than 'range.Max'.
	/// The graph of the returned value will reverse its slope every other iteration.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static ushort PingPong(ushort t, Range<ushort> range)
	{
		return PingPong(t, range.Min, range.Max);
	}

	/// <summary>
	/// Returns the value of 't' ping-ponged over the period from 'start' to 'end' such that it is
	/// always greater than or equal to 'start' and always less than 'end'.
	/// The graph of the returned value will reverse its slope every other iteration.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static byte PingPong(byte t, byte start, byte end)
	{
		return (byte)PingPong((uint)t, (uint)start, (uint)end);
	}

	/// <summary>
	/// Returns the value of 't' ping-ponged over the period from 'range.Min' to 'range.Max' such that it is
	/// always greater than or equal to 'range.Min' and always less than 'range.Max'.
	/// The graph of the returned value will reverse its slope every other iteration.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static byte PingPong(byte t, Range<byte> range)
	{
		return PingPong(t, range.Min, range.Max);
	}

	/// <summary>
	/// Returns the value of 't' ping-ponged over the period from 'start' to 'end' such that it is
	/// always greater than or equal to 'start' and always less than 'end'.
	/// The graph of the returned value will reverse its slope every other iteration.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static sbyte PingPong(sbyte t, sbyte start, sbyte end)
	{
		return (sbyte)PingPong((int)t, (int)start, (int)end);
	}

	/// <summary>
	/// Returns the value of 't' ping-ponged over the period from 'range.Min' to 'range.Max' such that it is
	/// always greater than or equal to 'range.Min' and always less than 'range.Max'.
	/// The graph of the returned value will reverse its slope every other iteration.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static sbyte PingPong(sbyte t, Range<sbyte> range)
	{
		return PingPong(t, range.Min, range.Max);
	}

	/// <summary>
	/// Returns a sine wave value between 0 and 1 based on the specified current 't' time and 'interval'.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static double Wave(double t, double interval)
	{
		return (Cos(t / interval * (Math.PI * 2.0)) - 1.0) / -2.0;
	}

	/// <summary>
	/// Returns a sine wave value between 0 and 1 based on the specified current 't' time and 'interval'.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static float Wave(float t, float interval)
	{
		return (Cos(t / interval * ((float)Math.PI * 2f)) - 1f) / -2f;
	}

	/// <summary>
	/// Returns a sine wave value between -1 and 1 based on the specified current 't' time and 'interval'.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static double MirrorWave(double t, double interval)
	{
		return Cos(t / interval * (Math.PI * 2.0));
	}

	/// <summary>
	/// Returns a sine wave value between -1 and 1 based on the specified current 't' time and 'interval'.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static float MirrorWave(float t, float interval)
	{
		return Cos(t / interval * ((float)Math.PI * 2f));
	}

	/// <summary>
	/// Returns either 0.0 or 1.0 depending on the specified current 't' and the duration of on (1.0) and off (0.0).
	/// </summary>
	public static double Blink(double t, double onDuration, double offDuration, int maxBlinks = int.MaxValue)
	{
		if (t < 0.0)
		{
			return 0.0;
		}
		double period = onDuration + offDuration;
		double prevCount = t / period;
		if (prevCount >= (double)maxBlinks)
		{
			return 0.0;
		}
		double t2 = t % period;
		return (t2 < onDuration) ? 1 : 0;
	}

	/// <summary>
	/// Returns either 0.0 or 1.0 depending on the specified current 't' and the duration of on (1.0) and off (0.0).
	/// </summary>
	public static float Blink(float t, float onDuration, float offDuration, int maxBlinks = int.MaxValue)
	{
		if (t < 0f)
		{
			return 0f;
		}
		float period = onDuration + offDuration;
		float prevCount = t / period;
		if (prevCount >= (float)maxBlinks)
		{
			return 0f;
		}
		float t2 = t % period;
		return (t2 < onDuration) ? 1 : 0;
	}

	/// <summary>
	/// Returns either 0 or 1 depending on the specified current 't' and the duration of on (1) and off (0).
	/// </summary>
	public static long Blink(long t, long onDuration, long offDuration, long maxBlinks = long.MaxValue)
	{
		if (t < 0)
		{
			return 0L;
		}
		long period = onDuration + offDuration;
		long prevCount = t / period;
		if (prevCount >= maxBlinks)
		{
			return 0L;
		}
		long t2 = t % period;
		return (t2 < onDuration) ? 1 : 0;
	}

	/// <summary>
	/// Returns either 0 or 1 depending on the specified current 't' and the duration of on (1) and off (0).
	/// </summary>
	public static ulong Blink(ulong t, ulong onDuration, ulong offDuration, ulong maxBlinks = ulong.MaxValue)
	{
		ulong period = onDuration + offDuration;
		ulong prevCount = t / period;
		if (prevCount >= maxBlinks)
		{
			return 0uL;
		}
		ulong t2 = t % period;
		return (t2 < onDuration) ? 1uL : 0uL;
	}

	/// <summary>
	/// Returns either 0 or 1 depending on the specified current 't' and the duration of on (1) and off (0).
	/// </summary>
	public static int Blink(int t, int onDuration, int offDuration, int maxBlinks = int.MaxValue)
	{
		if (t < 0)
		{
			return 0;
		}
		int period = onDuration + offDuration;
		int prevCount = t / period;
		if (prevCount >= maxBlinks)
		{
			return 0;
		}
		int t2 = t % period;
		return (t2 < onDuration) ? 1 : 0;
	}

	/// <summary>
	/// Returns either 0 or 1 depending on the specified current 't' and the duration of on (1) and off (0).
	/// </summary>
	public static uint Blink(uint t, uint onDuration, uint offDuration, uint maxBlinks = uint.MaxValue)
	{
		uint period = onDuration + offDuration;
		uint prevCount = t / period;
		if (prevCount >= maxBlinks)
		{
			return 0u;
		}
		uint t2 = t % period;
		return (t2 < onDuration) ? 1u : 0u;
	}

	/// <summary>
	/// Returns either 0 or 1 depending on the specified current 't' and the duration of on (1) and off (0).
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static short Blink(short t, short onDuration, short offDuration, short maxBlinks = short.MaxValue)
	{
		return (short)Blink((int)t, (int)onDuration, (int)offDuration, (int)maxBlinks);
	}

	/// <summary>
	/// Returns either 0 or 1 depending on the specified current 't' and the duration of on (1) and off (0).
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static ushort Blink(ushort t, ushort onDuration, ushort offDuration, ushort maxBlinks = ushort.MaxValue)
	{
		return (ushort)Blink((uint)t, (uint)onDuration, (uint)offDuration, (uint)maxBlinks);
	}

	/// <summary>
	/// Returns either 0 or 1 depending on the specified current 't' and the duration of on (1) and off (0).
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static byte Blink(byte t, byte onDuration, byte offDuration, byte maxBlinks = byte.MaxValue)
	{
		return (byte)Blink((uint)t, (uint)onDuration, (uint)offDuration, (uint)maxBlinks);
	}

	/// <summary>
	/// Returns either 0 or 1 depending on the specified current 't' and the duration of on (1) and off (0).
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static sbyte Blink(sbyte t, sbyte onDuration, sbyte offDuration, sbyte maxBlinks = sbyte.MaxValue)
	{
		return (sbyte)Blink((int)t, (int)onDuration, (int)offDuration, (int)maxBlinks);
	}

	/// <summary>
	/// Returns the result of wrapping the specified angle until it is within the range [-PI, PI).
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static float WrapAngle(float val)
	{
		if (val < -(float)Math.PI)
		{
			return (float)Math.PI - (-(float)Math.PI - val) % ((float)Math.PI * 2f);
		}
		if (val >= (float)Math.PI)
		{
			return -(float)Math.PI + (val - -(float)Math.PI) % ((float)Math.PI * 2f);
		}
		return val;
	}

	/// <summary>
	/// Returns the result of wrapping the specified angle until it is within the range [-PI, PI).
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static double WrapAngle(double val)
	{
		if (val < -Math.PI)
		{
			return Math.PI - (-Math.PI - val) % (Math.PI * 2.0);
		}
		if (val >= 3.1415927410125732)
		{
			return -Math.PI + (val - -Math.PI) % (Math.PI * 2.0);
		}
		return val;
	}

	/// <summary>
	/// Returns the result of wrapping the specified value until it is between the specified bounds.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static float Wrap(float val, float low, float high)
	{
		if (val < low)
		{
			return high - (low - val) % (high - low);
		}
		if (val >= high)
		{
			return low + (val - low) % (high - low);
		}
		return val;
	}

	/// <summary>
	/// Returns the result of wrapping the specified value until it is within the specified range.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static float Wrap(float val, Range<float> range)
	{
		return Wrap(val, range.Min, range.Max);
	}

	/// <summary>
	/// Returns the result of wrapping the specified value until it is between the specified bounds.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static double Wrap(double val, double low, double high)
	{
		if (val < low)
		{
			return high - (low - val) % (high - low);
		}
		if (val >= high)
		{
			return low + (val - low) % (high - low);
		}
		return val;
	}

	/// <summary>
	/// Returns the result of wrapping the specified value until it is within the specified range.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static double Wrap(double val, Range<double> range)
	{
		return Wrap(val, range.Min, range.Max);
	}

	/// <summary>
	/// Returns the result of wrapping the specified value until it is between the specified inclusive bounds.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static long Wrap(long val, long low, long high)
	{
		long range = high - low + 1;
		val = (val - low) % range;
		if (val < 0)
		{
			return high + 1 + val;
		}
		return low + val;
	}

	/// <summary>
	/// Returns the result of wrapping the specified value until it is within the specified inclusive range.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static long Wrap(long val, Range<long> range)
	{
		return Wrap(val, range.Min, range.Max);
	}

	/// <summary>
	/// Returns the result of wrapping the specified value until it is between the specified inclusive bounds.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static ulong Wrap(ulong val, ulong low, ulong high)
	{
		return (ulong)Wrap((long)val, (long)low, (long)high);
	}

	/// <summary>
	/// Returns the result of wrapping the specified value until it is within the specified inclusive range.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static ulong Wrap(ulong val, Range<ulong> range)
	{
		return Wrap(val, range.Min, range.Max);
	}

	/// <summary>
	/// Returns the result of wrapping the specified value until it is between the specified inclusive bounds.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static int Wrap(int val, int low, int high)
	{
		int range = high - low + 1;
		val = (val - low) % range;
		if (val < 0)
		{
			return high + 1 + val;
		}
		return low + val;
	}

	/// <summary>
	/// Returns the result of wrapping the specified value until it is within the specified inclusive range.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static int Wrap(int val, Range<int> range)
	{
		return Wrap(val, range.Min, range.Max);
	}

	/// <summary>
	/// Returns the result of wrapping the specified value until it is between the specified inclusive bounds.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static uint Wrap(uint val, uint low, uint high)
	{
		return (uint)Wrap((int)val, (int)low, (int)high);
	}

	/// <summary>
	/// Returns the result of wrapping the specified value until it is within the specified inclusive range.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static uint Wrap(uint val, Range<uint> range)
	{
		return Wrap(val, range.Min, range.Max);
	}

	/// <summary>
	/// Returns the result of wrapping the specified value until it is between the specified inclusive bounds.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static short Wrap(short val, short low, short high)
	{
		return (short)Wrap((int)val, (int)low, (int)high);
	}

	/// <summary>
	/// Returns the result of wrapping the specified value until it is within the specified inclusive range.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static short Wrap(short val, Range<short> range)
	{
		return Wrap(val, range.Min, range.Max);
	}

	/// <summary>
	/// Returns the result of wrapping the specified value until it is between the specified inclusive bounds.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static ushort Wrap(ushort val, ushort low, ushort high)
	{
		return (ushort)Wrap((int)val, (int)low, (int)high);
	}

	/// <summary>
	/// Returns the result of wrapping the specified value until it is within the specified inclusive range.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static ushort Wrap(ushort val, Range<ushort> range)
	{
		return Wrap(val, range.Min, range.Max);
	}

	/// <summary>
	/// Returns the result of wrapping the specified value until it is between the specified inclusive bounds.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static byte Wrap(byte val, byte low, byte high)
	{
		return (byte)Wrap((int)val, (int)low, (int)high);
	}

	/// <summary>
	/// Returns the result of wrapping the specified value until it is within the specified inclusive range.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static byte Wrap(byte val, Range<byte> range)
	{
		return Wrap(val, range.Min, range.Max);
	}

	/// <summary>
	/// Returns the result of wrapping the specified value until it is between the specified inclusive bounds.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static sbyte Wrap(sbyte val, sbyte low, sbyte high)
	{
		return (sbyte)Wrap((int)val, (int)low, (int)high);
	}

	/// <summary>
	/// Returns the result of wrapping the specified value until it is within the specified inclusive range.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static sbyte Wrap(sbyte val, Range<sbyte> range)
	{
		return Wrap(val, range.Min, range.Max);
	}

	/// <summary>
	/// Returns the result of wrapping the specified value until it is between 0 and the specified exclusive upper bound.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static float Wrap(float val, float interval)
	{
		if (val < 0f)
		{
			return interval - (0f - val) % interval;
		}
		return val % interval;
	}

	/// <summary>
	/// Returns the result of wrapping the specified value until it is between 0 and the specified exclusive upper bound.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static double Wrap(double val, double interval)
	{
		if (val < 0.0)
		{
			return interval - (0.0 - val) % interval;
		}
		return val % interval;
	}

	/// <summary>
	/// Returns the result of wrapping the specified value until it is between 0 and the specified exclusive upper bound.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static long Wrap(long val, long interval)
	{
		val %= interval;
		if (val < 0)
		{
			return interval + val;
		}
		return val;
	}

	/// <summary>
	/// Returns the result of wrapping the specified value until it is between 0 and the specified exclusive upper bound.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static ulong Wrap(ulong val, ulong interval)
	{
		return val % interval;
	}

	/// <summary>
	/// Returns the result of wrapping the specified value until it is between 0 and the specified exclusive upper bound.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static int Wrap(int val, int interval)
	{
		val %= interval;
		if (val < 0)
		{
			return interval + val;
		}
		return val;
	}

	/// <summary>
	/// Returns the result of wrapping the specified value until it is between 0 and the specified exclusive upper bound.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static uint Wrap(uint val, uint interval)
	{
		return val % interval;
	}

	/// <summary>
	/// Returns the result of wrapping the specified value until it is between 0 and the specified exclusive upper bound.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static short Wrap(short val, short interval)
	{
		return (short)Wrap((int)val, (int)interval);
	}

	/// <summary>
	/// Returns the result of wrapping the specified value until it is between 0 and the specified exclusive upper bound.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static ushort Wrap(ushort val, ushort interval)
	{
		return (ushort)(val % interval);
	}

	/// <summary>
	/// Returns the result of wrapping the specified value until it is between 0 and the specified exclusive upper bound.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static byte Wrap(byte val, byte interval)
	{
		return (byte)(val % interval);
	}

	/// <summary>
	/// Returns the result of wrapping the specified value until it is between 0 and the specified exclusive upper bound.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static sbyte Wrap(sbyte val, sbyte interval)
	{
		return (sbyte)Wrap((int)val, (int)interval);
	}

	/// <summary>
	/// Returns the arccosine of the specified value.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveOptimization)]
	public static double Acos(double value)
	{
		int hx = __getHighWord(ref value);
		int ix = hx & 0x7FFFFFFF;
		if (ix >= 1072693248)
		{
			int lx = __getLowWord(ref value);
			if (((ix - 1072693248) | lx) == 0)
			{
				if (hx > 0)
				{
					return 0.0;
				}
				return Math.PI;
			}
			return (value - value) / (value - value);
		}
		double z;
		double p;
		double q;
		double r;
		if (ix < 1071644672)
		{
			if (ix <= 1012924416)
			{
				return Math.PI / 2.0;
			}
			z = value * value;
			p = z * (1.0 / 6.0 + z * (-0.3255658186224009 + z * (0.20121253213486293 + z * (-0.04005553450067941 + z * (0.0007915349942898145 + z * 3.479331075960212E-05)))));
			q = 1.0 + z * (-2.403394911734414 + z * (2.0209457602335057 + z * (-0.6882839716054533 + z * 0.07703815055590194)));
			r = p / q;
			return Math.PI / 2.0 - (value - (6.123233995736766E-17 - value * r));
		}
		double s;
		double w;
		if (hx < 0)
		{
			z = (1.0 + value) * 0.5;
			p = z * (1.0 / 6.0 + z * (-0.3255658186224009 + z * (0.20121253213486293 + z * (-0.04005553450067941 + z * (0.0007915349942898145 + z * 3.479331075960212E-05)))));
			q = 1.0 + z * (-2.403394911734414 + z * (2.0209457602335057 + z * (-0.6882839716054533 + z * 0.07703815055590194)));
			s = Sqrt(z);
			r = p / q;
			w = r * s - 6.123233995736766E-17;
			return Math.PI - 2.0 * (s + w);
		}
		z = (1.0 - value) * 0.5;
		s = Sqrt(z);
		double df = s;
		__setLowWord(ref df, 0);
		double c = (z - df * df) / (s + df);
		p = z * (1.0 / 6.0 + z * (-0.3255658186224009 + z * (0.20121253213486293 + z * (-0.04005553450067941 + z * (0.0007915349942898145 + z * 3.479331075960212E-05)))));
		q = 1.0 + z * (-2.403394911734414 + z * (2.0209457602335057 + z * (-0.6882839716054533 + z * 0.07703815055590194)));
		r = p / q;
		w = r * s + c;
		return 2.0 * (df + w);
	}

	/// <summary>
	/// Returns the arccosine of the specified value.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveOptimization)]
	public static float Acos(float value)
	{
		int hx = BitConverter.SingleToInt32Bits(value);
		int ix = hx & 0x7FFFFFFF;
		if (ix >= 1065353216)
		{
			if (ix == 1065353216)
			{
				if (hx > 0)
				{
					return 0f;
				}
				return 3.141593f;
			}
			return (value - value) / (value - value);
		}
		float z;
		float p;
		float q;
		float r;
		if (ix < 1056964608)
		{
			if (ix <= 847249408)
			{
				return (float)Math.PI / 2f;
			}
			z = value * value;
			p = z * (0.16666587f + z * (-0.042743422f + z * -0.008656363f));
			q = 1f + z * -0.70662963f;
			r = p / q;
			return 1.5707963f - (value - (7.5497894E-08f - value * r));
		}
		float s;
		float w;
		if (hx < 0)
		{
			z = (1f + value) * 0.5f;
			p = z * (0.16666587f + z * (-0.042743422f + z * -0.008656363f));
			q = 1f + z * -0.70662963f;
			s = Sqrt(z);
			r = p / q;
			w = r * s - 7.5497894E-08f;
			return (float)Math.PI - 2f * (s + w);
		}
		z = (1f - value) * 0.5f;
		s = Sqrt(z);
		float df = s;
		int idf = BitConverter.SingleToInt32Bits(df);
		df = BitConverter.Int32BitsToSingle(idf & -4096);
		float c = (z - df * df) / (s + df);
		p = z * (0.16666587f + z * (-0.042743422f + z * -0.008656363f));
		q = 1f + z * -0.70662963f;
		r = p / q;
		w = r * s + c;
		return 2f * (df + w);
	}

	/// <summary>
	/// Returns the arcsine of the specified value.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveOptimization)]
	public static double Asin(double value)
	{
		int hx = __getHighWord(ref value);
		int ix = hx & 0x7FFFFFFF;
		if (ix >= 1072693248)
		{
			int lx = __getLowWord(ref value);
			if (((ix - 1072693248) | lx) == 0)
			{
				return value * (Math.PI / 2.0) + value * 6.123233995736766E-17;
			}
			return (value - value) / (value - value);
		}
		double t;
		double w;
		double p;
		double q;
		if (ix < 1071644672)
		{
			if (ix < 1045430272 && 1E+300 + value > 1.0)
			{
				return value;
			}
			t = value * value;
			p = t * (1.0 / 6.0 + t * (-0.3255658186224009 + t * (0.20121253213486293 + t * (-0.04005553450067941 + t * (0.0007915349942898145 + t * 3.479331075960212E-05)))));
			q = 1.0 + t * (-2.403394911734414 + t * (2.0209457602335057 + t * (-0.6882839716054533 + t * 0.07703815055590194)));
			w = p / q;
			return value + value * w;
		}
		w = 1.0 - Abs(value);
		t = w * 0.5;
		p = t * (1.0 / 6.0 + t * (-0.3255658186224009 + t * (0.20121253213486293 + t * (-0.04005553450067941 + t * (0.0007915349942898145 + t * 3.479331075960212E-05)))));
		q = 1.0 + t * (-2.403394911734414 + t * (2.0209457602335057 + t * (-0.6882839716054533 + t * 0.07703815055590194)));
		double s = Sqrt(t);
		if (ix >= 1072640819)
		{
			w = p / q;
			t = Math.PI / 2.0 - (2.0 * (s + s * w) - 6.123233995736766E-17);
		}
		else
		{
			w = s;
			__setLowWord(ref w, 0);
			double c = (t - w * w) / (s + w);
			double r = p / q;
			p = 2.0 * s * r - (6.123233995736766E-17 - 2.0 * c);
			q = Math.PI / 4.0 - 2.0 * w;
			t = Math.PI / 4.0 - (p - q);
		}
		if (hx > 0)
		{
			return t;
		}
		return 0.0 - t;
	}

	/// <summary>
	/// Returns the arcsine of the specified value.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveOptimization)]
	public static float Asin(float value)
	{
		int hx = BitConverter.SingleToInt32Bits(value);
		int ix = hx & 0x7FFFFFFF;
		if (ix >= 1065353216)
		{
			if (ix == 1065353216)
			{
				return (float)((double)value * (Math.PI / 2.0));
			}
			return (value - value) / (value - value);
		}
		float p;
		float q;
		float w;
		float t;
		if (ix < 1056964608)
		{
			if (ix < 964689920 && 1E+30f + value > 1f)
			{
				return value;
			}
			t = value * value;
			p = t * (0.16666587f + t * (-0.042743422f + t * -0.008656363f));
			q = 1f + t * -0.70662963f;
			w = p / q;
			return value + value * w;
		}
		w = 1f - Abs(value);
		t = w * 0.5f;
		p = t * (0.16666587f + t * (-0.042743422f + t * -0.008656363f));
		q = 1f + t * -0.70662963f;
		double s = Sqrt((double)t);
		w = p / q;
		t = (float)(Math.PI / 2.0 - 2.0 * (s + s * (double)w));
		if (hx > 0)
		{
			return t;
		}
		return 0f - t;
	}

	/// <summary>
	/// Returns the arctangent of the specified value.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveOptimization)]
	public static double Atan(double value)
	{
		int hx = __getHighWord(ref value);
		int ix = hx & 0x7FFFFFFF;
		if (ix >= 1141899264)
		{
			if (ix > 2146435072 || (ix == 2146435072 && __getLowWord(ref value) != 0))
			{
				return value + value;
			}
			if (hx > 0)
			{
				return Math.PI / 2.0;
			}
			return -Math.PI / 2.0;
		}
		int id;
		if (ix < 1071382528)
		{
			if (ix < 1044381696 && 1E+300 + value > 1.0)
			{
				return value;
			}
			id = -1;
		}
		else
		{
			value = Abs(value);
			if (ix < 1072889856)
			{
				if (ix < 1072037888)
				{
					id = 0;
					value = (2.0 * value - 1.0) / (2.0 + value);
				}
				else
				{
					id = 1;
					value = (value - 1.0) / (value + 1.0);
				}
			}
			else if (ix < 1073971200)
			{
				id = 2;
				value = (value - 1.5) / (1.0 + 1.5 * value);
			}
			else
			{
				id = 3;
				value = -1.0 / value;
			}
		}
		double z = value * value;
		double w = z * z;
		double s1 = z * (0.3333333333333293 + w * (0.14285714272503466 + w * (0.09090887133436507 + w * (0.06661073137387531 + w * (0.049768779946159324 + w * 0.016285820115365782)))));
		double s2 = w * (-0.19999999999876483 + w * (-0.11111110405462356 + w * (-0.0769187620504483 + w * (-0.058335701337905735 + w * -0.036531572744216916))));
		if (id < 0)
		{
			return value - value * (s1 + s2);
		}
		z = atanhi[id] - (value * (s1 + s2) - atanlo[id] - value);
		if (hx >= 0)
		{
			return z;
		}
		return 0.0 - z;
	}

	/// <summary>
	/// Returns the arctangent of the specified value.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveOptimization)]
	public static float Atan(float value)
	{
		int hx = BitConverter.SingleToInt32Bits(value);
		int ix = hx & 0x7FFFFFFF;
		if (ix >= 1283457024)
		{
			if (ix > 2139095040)
			{
				return value + value;
			}
			if (hx > 0)
			{
				return (float)Math.PI / 2f;
			}
			return -(float)Math.PI / 2f;
		}
		int id;
		if (ix < 1054867456)
		{
			if (ix < 964689920 && 1E+30f + value > 1f)
			{
				return value;
			}
			id = -1;
		}
		else
		{
			value = Abs(value);
			if (ix < 1066926080)
			{
				if (ix < 1060110336)
				{
					id = 0;
					value = (2f * value - 1f) / (2f + value);
				}
				else
				{
					id = 1;
					value = (value - 1f) / (value + 1f);
				}
			}
			else if (ix < 1075576832)
			{
				id = 2;
				value = (value - 1.5f) / (1f + 1.5f * value);
			}
			else
			{
				id = 3;
				value = -1f / value;
			}
		}
		float z = value * value;
		float w = z * z;
		float s1 = z * (0.33333328f + w * (0.14253636f + w * 0.061687607f));
		float s2 = w * (-0.19999158f + w * -0.106480174f);
		if (id < 0)
		{
			return value - value * (s1 + s2);
		}
		z = atanhif[id] - (value * (s1 + s2) - atanlof[id] - value);
		if (hx >= 0)
		{
			return z;
		}
		return 0f - z;
	}

	/// <summary>
	/// Returns the angle whose tangent is the quotient of two specified numbers.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveOptimization)]
	public static double Atan2(double y, double x)
	{
		__extractWords(out int hx, out uint lx, ref x);
		int ix = hx & 0x7FFFFFFF;
		__extractWords(out int hy, out uint ly, ref y);
		int iy = hy & 0x7FFFFFFF;
		if ((ix | (int)((lx | (0L - (long)lx)) >> 31)) > 2146435072 || (iy | (int)((ly | (0L - (long)ly)) >> 31)) > 2146435072)
		{
			return x + y;
		}
		if (hx == 1072693248 && lx == 0)
		{
			return Atan(y);
		}
		int m = ((hy >> 31) & 1) | ((hx >> 30) & 2);
		if (((uint)iy | ly) == 0)
		{
			switch (m)
			{
			case 0:
			case 1:
				return y;
			case 2:
				return Math.PI;
			case 3:
				return -Math.PI;
			}
		}
		if (((uint)ix | lx) == 0)
		{
			if (hy >= 0)
			{
				return Math.PI / 2.0;
			}
			return -Math.PI / 2.0;
		}
		if (ix == 2146435072)
		{
			if (iy == 2146435072)
			{
				switch (m)
				{
				case 0:
					return Math.PI / 4.0;
				case 1:
					return -Math.PI / 4.0;
				case 2:
					return Math.PI * 3.0 / 4.0;
				case 3:
					return Math.PI * -3.0 / 4.0;
				}
			}
			else
			{
				switch (m)
				{
				case 0:
					return 0.0;
				case 1:
					return -0.0;
				case 2:
					return Math.PI;
				case 3:
					return -Math.PI;
				}
			}
		}
		if (iy == 2146435072)
		{
			if (hy >= 0)
			{
				return Math.PI / 2.0;
			}
			return -Math.PI / 2.0;
		}
		int k = iy - ix >> 20;
		double z;
		if (k <= 60)
		{
			z = ((hx >= 0 || k >= -60) ? Atan(Abs(y / x)) : 0.0);
		}
		else
		{
			z = Math.PI / 2.0;
			m &= 1;
		}
		return m switch
		{
			0 => z, 
			1 => 0.0 - z, 
			2 => Math.PI - (z - 1.2246467991473532E-16), 
			_ => z - 1.2246467991473532E-16 - Math.PI, 
		};
	}

	/// <summary>
	/// Returns the angle whose tangent is the quotient of two specified numbers.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveOptimization)]
	public static float Atan2(float y, float x)
	{
		int hx = BitConverter.SingleToInt32Bits(x);
		int ix = hx & 0x7FFFFFFF;
		int hy = BitConverter.SingleToInt32Bits(y);
		int iy = hy & 0x7FFFFFFF;
		if (ix > 2139095040 || iy > 2139095040)
		{
			return x + y;
		}
		if (hx == 1065353216)
		{
			return Atan(y);
		}
		int m = ((hy >> 31) & 1) | ((hx >> 30) & 2);
		if (iy == 0)
		{
			switch (m)
			{
			case 0:
			case 1:
				return y;
			case 2:
				return (float)Math.PI;
			case 3:
				return -(float)Math.PI;
			}
		}
		switch (ix)
		{
		case 0:
			if (hy >= 0)
			{
				return (float)Math.PI / 2f;
			}
			return -(float)Math.PI / 2f;
		case 2139095040:
			if (iy == 2139095040)
			{
				switch (m)
				{
				case 0:
					return (float)Math.PI / 4f;
				case 1:
					return -(float)Math.PI / 4f;
				case 2:
					return (float)Math.PI * 3f / 4f;
				case 3:
					return (float)Math.PI * -3f / 4f;
				}
			}
			else
			{
				switch (m)
				{
				case 0:
					return 0f;
				case 1:
					return -0f;
				case 2:
					return (float)Math.PI;
				case 3:
					return -(float)Math.PI;
				}
			}
			break;
		}
		if (iy == 2139095040)
		{
			if (hy >= 0)
			{
				return (float)Math.PI / 2f;
			}
			return -(float)Math.PI / 2f;
		}
		int k = iy - ix >> 23;
		float z;
		if (k <= 26)
		{
			z = ((k >= -26 || hx >= 0) ? Atan(Abs(y / x)) : 0f);
		}
		else
		{
			z = (float)Math.PI / 2f;
			m &= 1;
		}
		return m switch
		{
			0 => z, 
			1 => 0f - z, 
			2 => (float)Math.PI - (z - -8.742278E-08f), 
			_ => z - -8.742278E-08f - (float)Math.PI, 
		};
	}

	/// <summary>
	/// Returns the cosine of the specified value.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveOptimization)]
	public static double Cos(double value)
	{
		int ix = __getHighWord(ref value);
		ix &= 0x7FFFFFFF;
		if (ix <= 1072243195)
		{
			if (ix < 1044816030 && (int)value == 0)
			{
				return 1.0;
			}
			return __kernel_cos(value, 0.0);
		}
		if (ix >= 2146435072)
		{
			return value - value;
		}
		int n = __ieee754_rem_pio2(value, out var y0, out var y1);
		return (n & 3) switch
		{
			0 => __kernel_cos(y0, y1), 
			1 => 0.0 - __kernel_sin(y0, y1, 1), 
			2 => 0.0 - __kernel_cos(y0, y1), 
			_ => __kernel_sin(y0, y1, 1), 
		};
	}

	/// <summary>
	/// Returns the cosine of the specified value.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveOptimization)]
	public static float Cos(float value)
	{
		int hx = BitConverter.SingleToInt32Bits(value);
		int ix = hx & 0x7FFFFFFF;
		if (ix <= 1061752794)
		{
			if (ix < 964689920 && (int)value == 0)
			{
				return 1f;
			}
			return __kernel_cosdf(value);
		}
		if (ix <= 1081824209)
		{
			if (ix <= 1075235811)
			{
				if (hx > 0)
				{
					return __kernel_sindf(Math.PI / 2.0 - (double)value);
				}
				return __kernel_sindf((double)value + Math.PI / 2.0);
			}
			return 0f - __kernel_cosdf((double)value + ((hx > 0) ? (-Math.PI) : Math.PI));
		}
		if (ix <= 1088565717)
		{
			if (ix <= 1085271519)
			{
				if (hx > 0)
				{
					return __kernel_sindf((double)value - 4.71238898038469);
				}
				return __kernel_sindf(-4.71238898038469 - (double)value);
			}
			return __kernel_cosdf((double)value + ((hx > 0) ? (Math.PI * -2.0) : (Math.PI * 2.0)));
		}
		if (ix >= 2139095040)
		{
			return value - value;
		}
		int n = __ieee754_rem_pio2f(value, out var y);
		return (n & 3) switch
		{
			0 => __kernel_cosdf(y), 
			1 => __kernel_sindf(0.0 - y), 
			2 => 0f - __kernel_cosdf(y), 
			_ => __kernel_sindf(y), 
		};
	}

	/// <summary>
	/// Returns the sine of the specified value.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveOptimization)]
	public static double Sin(double value)
	{
		int ix = __getHighWord(ref value);
		ix &= 0x7FFFFFFF;
		if (ix <= 1072243195)
		{
			if (ix < 1045430272 && (int)value == 0)
			{
				return value;
			}
			return __kernel_sin(value, 0.0, 0);
		}
		if (ix >= 2146435072)
		{
			return value - value;
		}
		int n = __ieee754_rem_pio2(value, out var y0, out var y1);
		return (n & 3) switch
		{
			0 => __kernel_sin(y0, y1, 1), 
			1 => __kernel_cos(y0, y1), 
			2 => 0.0 - __kernel_sin(y0, y1, 1), 
			_ => 0.0 - __kernel_cos(y0, y1), 
		};
	}

	/// <summary>
	/// Returns the sine of the specified value.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveOptimization)]
	public static float Sin(float value)
	{
		int hx = BitConverter.SingleToInt32Bits(value);
		int ix = hx & 0x7FFFFFFF;
		if (ix <= 1061752794)
		{
			if (ix < 964689920 && (int)value == 0)
			{
				return value;
			}
			return __kernel_sindf(value);
		}
		if (ix <= 1081824209)
		{
			if (ix <= 1075235811)
			{
				if (hx > 0)
				{
					return __kernel_cosdf((double)value - Math.PI / 2.0);
				}
				return 0f - __kernel_cosdf((double)value + Math.PI / 2.0);
			}
			return __kernel_sindf(((hx > 0) ? Math.PI : (-Math.PI)) - (double)value);
		}
		if (ix <= 1088565717)
		{
			if (ix <= 1085271519)
			{
				if (hx > 0)
				{
					return 0f - __kernel_cosdf((double)value - 4.71238898038469);
				}
				return __kernel_cosdf((double)value + 4.71238898038469);
			}
			return __kernel_sindf((double)value + ((hx > 0) ? (Math.PI * -2.0) : (Math.PI * 2.0)));
		}
		if (ix >= 2139095040)
		{
			return value - value;
		}
		int n = __ieee754_rem_pio2f(value, out var y);
		return (n & 3) switch
		{
			0 => __kernel_sindf(y), 
			1 => __kernel_cosdf(y), 
			2 => __kernel_sindf(0.0 - y), 
			_ => 0f - __kernel_cosdf(y), 
		};
	}

	/// <summary>
	/// Outputs both the sine and cosine of the specified value.
	/// This is faster than individually calling both Sin() and Cos() when both values are needed.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveOptimization)]
	public static void SinCos(double value, out double sin, out double cos)
	{
		int ix = __getHighWord(ref value);
		ix &= 0x7FFFFFFF;
		if (ix <= 1072243195)
		{
			if (ix < 1044816030 && (int)value == 0)
			{
				sin = value;
				cos = 1.0;
			}
			else
			{
				__kernel_sincos(value, 0.0, 0, out sin, out cos);
			}
			return;
		}
		if (ix >= 2146435072)
		{
			sin = value - value;
			cos = value - value;
			return;
		}
		int n = __ieee754_rem_pio2(value, out var y0, out var y1);
		__kernel_sincos(y0, y1, 1, out var k_s, out var k_c);
		switch (n & 3)
		{
		case 0:
			cos = k_c;
			sin = k_s;
			break;
		case 1:
			cos = 0.0 - k_s;
			sin = k_c;
			break;
		case 2:
			cos = 0.0 - k_c;
			sin = 0.0 - k_s;
			break;
		default:
			cos = k_s;
			sin = 0.0 - k_c;
			break;
		}
	}

	/// <summary>
	/// Outputs both the sine and cosine of the specified value.
	/// This is faster than individually calling both Sin() and Cos() when both values are needed.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static (double Sin, double Cos) SinCos(double value)
	{
		SinCos(value, out var s, out var c);
		return (Sin: s, Cos: c);
	}

	/// <summary>
	/// Outputs both the sine and cosine of the specified value.
	/// This is faster than individually calling both Sin() and Cos() when both values are needed.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveOptimization)]
	public static void SinCos(float value, out float sin, out float cos)
	{
		int hx = BitConverter.SingleToInt32Bits(value);
		int ix = hx & 0x7FFFFFFF;
		if (ix <= 1061752794)
		{
			if (ix < 964689920 && (int)value == 0)
			{
				sin = value;
				cos = 1f;
			}
			else
			{
				__kernel_sincosdf(value, out sin, out cos);
			}
			return;
		}
		float k_s;
		float k_c;
		if (ix <= 1081824209)
		{
			if (ix <= 1075235811)
			{
				if (hx > 0)
				{
					__kernel_sincosdf(Math.PI / 2.0 - (double)value, out cos, out sin);
					return;
				}
				__kernel_sincosdf(Math.PI / 2.0 + (double)value, out cos, out k_s);
				sin = 0f - k_s;
			}
			else if (hx > 0)
			{
				__kernel_sincosdf(Math.PI - (double)value, out sin, out k_c);
				cos = 0f - k_c;
			}
			else
			{
				__kernel_sincosdf(-Math.PI - (double)value, out sin, out k_c);
				cos = 0f - k_c;
			}
			return;
		}
		if (ix <= 1088565717)
		{
			if (ix <= 1085271519)
			{
				if (hx > 0)
				{
					__kernel_sincosdf((double)value - 4.71238898038469, out cos, out k_s);
					sin = 0f - k_s;
				}
				else
				{
					__kernel_sincosdf((double)value + 4.71238898038469, out k_c, out sin);
					cos = 0f - k_c;
				}
			}
			else if (hx > 0)
			{
				__kernel_sincosdf((double)value - Math.PI * 2.0, out sin, out cos);
			}
			else
			{
				__kernel_sincosdf((double)value + Math.PI * 2.0, out sin, out cos);
			}
			return;
		}
		if (ix >= 2139095040)
		{
			cos = (sin = value - value);
			return;
		}
		int n = __ieee754_rem_pio2f(value, out var y);
		switch (n & 3)
		{
		case 0:
			__kernel_sincosdf(y, out sin, out cos);
			break;
		case 1:
			__kernel_sincosdf(0.0 - y, out cos, out sin);
			break;
		case 2:
			__kernel_sincosdf(0.0 - y, out sin, out k_c);
			cos = 0f - k_c;
			break;
		default:
			__kernel_sincosdf(0.0 - y, out k_c, out k_s);
			cos = 0f - k_c;
			sin = 0f - k_s;
			break;
		}
	}

	/// <summary>
	/// Outputs both the sine and cosine of the specified value.
	/// This is faster than individually calling both Sin() and Cos() when both values are needed.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static (float Sin, float Cos) SinCos(float value)
	{
		SinCos(value, out var s, out var c);
		return (Sin: s, Cos: c);
	}

	/// <summary>
	/// Returns the tangent of the specified value.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveOptimization)]
	public static double Tan(double value)
	{
		int ix = __getHighWord(ref value);
		ix &= 0x7FFFFFFF;
		if (ix <= 1072243195)
		{
			if (ix < 1044381696 && (int)value == 0)
			{
				return value;
			}
			return __kernel_tan(value, 0.0, 1);
		}
		if (ix >= 2146435072)
		{
			return value - value;
		}
		int n = __ieee754_rem_pio2(value, out var y0, out var y1);
		return __kernel_tan(y0, y1, 1 - ((n & 1) << 1));
	}

	/// <summary>
	/// Returns the tangent of the specified value.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveOptimization)]
	public static float Tan(float value)
	{
		int hx = BitConverter.SingleToInt32Bits(value);
		int ix = hx & 0x7FFFFFFF;
		if (ix <= 1061752794)
		{
			if (ix < 964689920 && (int)value == 0)
			{
				return value;
			}
			return __kernel_tandf(value, 1);
		}
		if (ix <= 1081824209)
		{
			if (ix <= 1075235811)
			{
				return __kernel_tandf((double)value + ((hx > 0) ? (-Math.PI / 2.0) : (Math.PI / 2.0)), -1);
			}
			return __kernel_tandf((double)value + ((hx > 0) ? (-Math.PI) : Math.PI), 1);
		}
		if (ix <= 1088565717)
		{
			if (ix <= 1085271519)
			{
				return __kernel_tandf((double)value + ((hx > 0) ? (-4.71238898038469) : 4.71238898038469), -1);
			}
			return __kernel_tandf((double)value + ((hx > 0) ? (Math.PI * -2.0) : (Math.PI * 2.0)), 1);
		}
		if (ix >= 2139095040)
		{
			return value - value;
		}
		int n = __ieee754_rem_pio2f(value, out var y);
		return __kernel_tandf(y, 1 - ((n & 1) << 1));
	}

	/// <summary>
	/// Returns the hyperbolic cosine of the specified value.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveOptimization)]
	public static double Cosh(double value)
	{
		int ix = __getHighWord(ref value);
		ix &= 0x7FFFFFFF;
		if (ix >= 2146435072)
		{
			return value * value;
		}
		if (ix < 1071001155)
		{
			double t = __expm1(Abs(value));
			double w = 1.0 + t;
			if (ix < 1015021568)
			{
				return w;
			}
			return 1.0 + t * t / (w + w);
		}
		if (ix < 1077280768)
		{
			double t = Exp(Abs(value));
			return 0.5 * t + 0.5 / t;
		}
		if (ix < 1082535490)
		{
			return 0.5 * Exp(Abs(value));
		}
		if (ix <= 1082536910)
		{
			return __ldexp_exp(Abs(value), -1);
		}
		return double.PositiveInfinity;
	}

	/// <summary>
	/// Returns the hyperbolic cosine of the specified value.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveOptimization)]
	public static float Cosh(float value)
	{
		int ix = BitConverter.SingleToInt32Bits(value);
		ix &= 0x7FFFFFFF;
		if (ix >= 2139095040)
		{
			return value * value;
		}
		if (ix < 1051816472)
		{
			float t = __expm1f(Abs(value));
			float w = 1f + t;
			if (ix < 964689920)
			{
				return 1f;
			}
			return 1f + t * t / (w + w);
		}
		if (ix < 1091567616)
		{
			float t = Exp(Abs(value));
			return 0.5f * t + 0.5f / t;
		}
		if (ix < 1118925335)
		{
			return 0.5f * Exp(Abs(value));
		}
		if (ix <= 1119016188)
		{
			return __ldexp_expf(Abs(value), -1);
		}
		return float.PositiveInfinity;
	}

	/// <summary>
	/// Returns the hyperbolic sine of the specified value.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveOptimization)]
	public static double Sinh(double value)
	{
		int jx = __getHighWord(ref value);
		int ix = jx & 0x7FFFFFFF;
		if (ix >= 2146435072)
		{
			return value + value;
		}
		double h = 0.5;
		if (jx < 0)
		{
			h = 0.0 - h;
		}
		if (ix < 1077280768)
		{
			if (ix < 1043333120 && 1E+307 + value > 1.0)
			{
				return value;
			}
			double t = __expm1(Abs(value));
			if (ix < 1072693248)
			{
				return h * (2.0 * t - t * t / (t + 1.0));
			}
			return h * (t + t / (t + 1.0));
		}
		if (ix < 1082535490)
		{
			return h * Exp(Abs(value));
		}
		if (ix <= 1082536910)
		{
			return h * 2.0 * __ldexp_exp(Abs(value), -1);
		}
		return value * 1E+307;
	}

	/// <summary>
	/// Returns the hyperbolic sine of the specified value.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveOptimization)]
	public static float Sinh(float value)
	{
		int jx = BitConverter.SingleToInt32Bits(value);
		int ix = jx & 0x7FFFFFFF;
		if (ix >= 2139095040)
		{
			return value + value;
		}
		float h = 0.5f;
		if (jx < 0)
		{
			h = 0f - h;
		}
		if (ix < 1091567616)
		{
			if (ix < 964689920 && 1E+37f + value > 1f)
			{
				return value;
			}
			float t = __expm1f(Abs(value));
			if (ix < 1065353216)
			{
				return h * (2f * t - t * t / (t + 1f));
			}
			return h * (t + t / (t + 1f));
		}
		if (ix < 1118925335)
		{
			return h * Exp(Abs(value));
		}
		if (ix <= 1119016188)
		{
			return h * 2f * __ldexp_expf(Abs(value), -1);
		}
		return value * 1E+37f;
	}

	/// <summary>
	/// Returns the hyperbolic tangent of the specified value.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveOptimization)]
	public static double Tanh(double value)
	{
		int jx = __getHighWord(ref value);
		int ix = jx & 0x7FFFFFFF;
		if (ix >= 2146435072)
		{
			if (jx >= 0)
			{
				return 1.0 / value + 1.0;
			}
			return 1.0 / value - 1.0;
		}
		double z;
		if (ix < 1077280768)
		{
			if (ix < 1043333120 && 1E+300 + value > 1.0)
			{
				return value;
			}
			if (ix >= 1072693248)
			{
				double t = __expm1(2.0 * Abs(value));
				z = 1.0 - 2.0 / (t + 2.0);
			}
			else
			{
				double t = __expm1(-2.0 * Abs(value));
				z = (0.0 - t) / (t + 2.0);
			}
		}
		else
		{
			z = 1.0;
		}
		if (jx < 0)
		{
			return 0.0 - z;
		}
		return z;
	}

	/// <summary>
	/// Returns the hyperbolic tangent of the specified value.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveOptimization)]
	public static float Tanh(float value)
	{
		int jx = BitConverter.SingleToInt32Bits(value);
		int ix = jx & 0x7FFFFFFF;
		if (ix >= 2139095040)
		{
			if (jx >= 0)
			{
				return 1f / value + 1f;
			}
			return 1f / value - 1f;
		}
		float z;
		if (ix < 1091567616)
		{
			if (ix < 964689920 && 1E+30f + value > 1f)
			{
				return value;
			}
			if (ix >= 1065353216)
			{
				float t = __expm1f(2f * Abs(value));
				z = 1f - 2f / (t + 2f);
			}
			else
			{
				float t = __expm1f(-2f * Abs(value));
				z = (0f - t) / (t + 2f);
			}
		}
		else
		{
			z = 1f;
		}
		if (jx < 0)
		{
			return 0f - z;
		}
		return z;
	}

	/// <summary>
	/// Returns the hyperbolic arccosine of the specified value.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveOptimization)]
	public static double Acosh(double value)
	{
		__extractWords(out int hx, out int lx, ref value);
		if (hx < 1072693248)
		{
			return (value - value) / (value - value);
		}
		if (hx >= 1102053376)
		{
			if (hx >= 2146435072)
			{
				return value + value;
			}
			return Log(value) + 0.6931471805599453;
		}
		if (((hx - 1072693248) | lx) == 0)
		{
			return 0.0;
		}
		double t;
		if (hx > 1073741824)
		{
			t = value * value;
			return Log(2.0 * value - 1.0 / (value + Sqrt(t - 1.0)));
		}
		t = value - 1.0;
		return __log1p(t + Sqrt(2.0 * t + t * t));
	}

	/// <summary>
	/// Returns the hyperbolic arccosine of the specified value.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveOptimization)]
	public static float Acosh(float value)
	{
		int hx = BitConverter.SingleToInt32Bits(value);
		if (hx < 1065353216)
		{
			return (value - value) / (value - value);
		}
		if (hx >= 1300234240)
		{
			if (hx >= 2139095040)
			{
				return value + value;
			}
			return Log(value) + 0.6931472f;
		}
		if (hx == 1065353216)
		{
			return 0f;
		}
		float t;
		if (hx > 1073741824)
		{
			t = value * value;
			return Log(2f * value - 1f / (value + Sqrt(t - 1f)));
		}
		t = value - 1f;
		return __log1pf(t + Sqrt(2f * t + t * t));
	}

	/// <summary>
	/// Returns the hyperbolic arcsine of the specified value.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveOptimization)]
	public static double Asinh(double value)
	{
		int hx = __getHighWord(ref value);
		int ix = hx & 0x7FFFFFFF;
		if (ix >= 2146435072)
		{
			return value + value;
		}
		if (ix < 1043333120 && 1E+300 + value > 1.0)
		{
			return value;
		}
		double w;
		if (ix > 1102053376)
		{
			w = Log(Abs(value)) + 0.6931471805599453;
		}
		else if (ix > 1073741824)
		{
			double t = Abs(value);
			w = Log(2.0 * t + 1.0 / (Sqrt(value * value + 1.0) + t));
		}
		else
		{
			double t = value * value;
			w = __log1p(Abs(value) + t / (1.0 + Sqrt(1.0 + t)));
		}
		if (hx > 0)
		{
			return w;
		}
		return 0.0 - w;
	}

	/// <summary>
	/// Returns the hyperbolic arcsine of the specified value.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveOptimization)]
	public static float Asinh(float value)
	{
		int hx = BitConverter.SingleToInt32Bits(value);
		int ix = hx & 0x7FFFFFFF;
		if (ix >= 2139095040)
		{
			return value + value;
		}
		if (ix < 830472192 && 1E+30f + value > 1f)
		{
			return value;
		}
		float w;
		if (ix > 1300234240)
		{
			w = Log(Abs(value)) + 0.6931472f;
		}
		else if (ix > 1073741824)
		{
			float t = Abs(value);
			w = Log(2f * t + 1f / (Sqrt(value * value + 1f) + t));
		}
		else
		{
			float t = value * value;
			w = __log1pf(Abs(value) + t / (1f + Sqrt(1f + t)));
		}
		if (hx > 0)
		{
			return w;
		}
		return 0f - w;
	}

	/// <summary>
	/// Returns the hyperbolic arctangent of the specified value.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveOptimization)]
	public static double Atanh(double value)
	{
		__extractWords(out int hx, out int lx, ref value);
		int ix = hx & 0x7FFFFFFF;
		if ((ix | ((lx | -lx) >>> 31)) > 1072693248)
		{
			return (value - value) / (value - value);
		}
		if (ix == 1072693248)
		{
			return value / 0.0;
		}
		if (ix < 1043333120 && 1E+300 + value > 0.0)
		{
			return value;
		}
		__setHighWord(ref value, ix);
		double t;
		if (ix < 1071644672)
		{
			t = value + value;
			t = 0.5 * __log1p(t + t * value / (1.0 - value));
		}
		else
		{
			t = 0.5 * __log1p((value + value) / (1.0 - value));
		}
		if (hx >= 0)
		{
			return t;
		}
		return 0.0 - t;
	}

	/// <summary>
	/// Returns the hyperbolic arctangent of the specified value.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveOptimization)]
	public static float Atanh(float value)
	{
		int hx = BitConverter.SingleToInt32Bits(value);
		int ix = hx & 0x7FFFFFFF;
		if (ix > 1065353216)
		{
			return (value - value) / (value - value);
		}
		if (ix == 1065353216)
		{
			return value / 0f;
		}
		if (ix < 830472192 && 1E+30f + value > 0f)
		{
			return value;
		}
		value = BitConverter.Int32BitsToSingle(ix);
		float t;
		if (ix < 1056964608)
		{
			t = value + value;
			t = 0.5f * __log1pf(t + t * value / (1f - value));
		}
		else
		{
			t = 0.5f * __log1pf((value + value) / (1f - value));
		}
		if (hx >= 0)
		{
			return t;
		}
		return 0f - t;
	}

	/// <summary>
	/// Returns the smallest whole number that is greater than or equal to the specified value.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static double Ceiling(double value)
	{
		return Math.Ceiling(value);
	}

	/// <summary>
	/// Returns the smallest whole number that is greater than or equal to the specified value.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static float Ceiling(float value)
	{
		return MathF.Ceiling(value);
	}

	/// <summary>
	/// Returns the smallest whole number that is less than or equal to the specified value.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static double Floor(double value)
	{
		return Math.Floor(value);
	}

	/// <summary>
	/// Returns the smallest whole number that is less than or equal to the specified value.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static float Floor(float value)
	{
		return MathF.Floor(value);
	}

	/// <summary>
	/// Returns the smallest value that is at least is large as 'value' and is a multiple of 'multipleOf'.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static double MultipleCeiling(double value, double multipleOf)
	{
		if (multipleOf <= 0.0)
		{
			throw new ArgumentOutOfRangeException("multipleOf");
		}
		return Ceiling(value / multipleOf) * multipleOf;
	}

	/// <summary>
	/// Returns the smallest value that is at least is large as 'value' and is a multiple of 'multipleOf'.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static float MultipleCeiling(float value, float multipleOf)
	{
		if (multipleOf <= 0f)
		{
			throw new ArgumentOutOfRangeException("multipleOf");
		}
		return Ceiling(value / multipleOf) * multipleOf;
	}

	/// <summary>
	/// Returns the smallest value that is at least is large as 'value' and is a multiple of 'multipleOf'.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static long MultipleCeiling(long value, long multipleOf)
	{
		if (multipleOf <= 0)
		{
			throw new ArgumentOutOfRangeException("multipleOf");
		}
		if (value >= 0)
		{
			return (value + multipleOf - 1) / multipleOf * multipleOf;
		}
		return value / multipleOf * multipleOf;
	}

	/// <summary>
	/// Returns the smallest value that is at least is large as 'value' and is a multiple of 'multipleOf'.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static ulong MultipleCeiling(ulong value, ulong multipleOf)
	{
		if (multipleOf == 0)
		{
			throw new ArgumentOutOfRangeException("multipleOf");
		}
		return (value + multipleOf - 1) / multipleOf * multipleOf;
	}

	/// <summary>
	/// Returns the smallest value that is at least is large as 'value' and is a multiple of 'multipleOf'.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static int MultipleCeiling(int value, int multipleOf)
	{
		if (multipleOf <= 0)
		{
			throw new ArgumentOutOfRangeException("multipleOf");
		}
		if (value >= 0)
		{
			return (value + multipleOf - 1) / multipleOf * multipleOf;
		}
		return value / multipleOf * multipleOf;
	}

	/// <summary>
	/// Returns the smallest value that is at least is large as 'value' and is a multiple of 'multipleOf'.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static uint MultipleCeiling(uint value, uint multipleOf)
	{
		if (multipleOf == 0)
		{
			throw new ArgumentOutOfRangeException("multipleOf");
		}
		return (value + multipleOf - 1) / multipleOf * multipleOf;
	}

	/// <summary>
	/// Returns the smallest value that is at least is large as 'value' and is a multiple of 'multipleOf'.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static short MultipleCeiling(short value, short multipleOf)
	{
		if (multipleOf <= 0)
		{
			throw new ArgumentOutOfRangeException("multipleOf");
		}
		if (value >= 0)
		{
			return (short)((value + multipleOf - 1) / multipleOf * multipleOf);
		}
		return (short)(value / multipleOf * multipleOf);
	}

	/// <summary>
	/// Returns the smallest value that is at least is large as 'value' and is a multiple of 'multipleOf'.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static ushort MultipleCeiling(ushort value, ushort multipleOf)
	{
		if (multipleOf <= 0)
		{
			throw new ArgumentOutOfRangeException("multipleOf");
		}
		return (ushort)((value + multipleOf - 1) / multipleOf * multipleOf);
	}

	/// <summary>
	/// Returns the smallest value that is at least is large as 'value' and is a multiple of 'multipleOf'.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static sbyte MultipleCeiling(sbyte value, sbyte multipleOf)
	{
		if (multipleOf <= 0)
		{
			throw new ArgumentOutOfRangeException("multipleOf");
		}
		if (value >= 0)
		{
			return (sbyte)((value + multipleOf - 1) / multipleOf * multipleOf);
		}
		return (sbyte)(value / multipleOf * multipleOf);
	}

	/// <summary>
	/// Returns the smallest value that is at least is large as 'value' and is a multiple of 'multipleOf'.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static byte MultipleCeiling(byte value, byte multipleOf)
	{
		if (multipleOf <= 0)
		{
			throw new ArgumentOutOfRangeException("multipleOf");
		}
		return (byte)((value + multipleOf - 1) / multipleOf * multipleOf);
	}

	/// <summary>
	/// Returns the largest value that is at most is large as 'value' and is a multiple of 'multipleOf'.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static double MultipleFloor(double value, double multipleOf)
	{
		if (multipleOf <= 0.0)
		{
			throw new ArgumentOutOfRangeException("multipleOf");
		}
		return Floor(value / multipleOf) * multipleOf;
	}

	/// <summary>
	/// Returns the largest value that is at most is large as 'value' and is a multiple of 'multipleOf'.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static float MultipleFloor(float value, float multipleOf)
	{
		if (multipleOf <= 0f)
		{
			throw new ArgumentOutOfRangeException("multipleOf");
		}
		return Floor(value / multipleOf) * multipleOf;
	}

	/// <summary>
	/// Returns the largest value that is at most is large as 'value' and is a multiple of 'multipleOf'.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static long MultipleFloor(long value, long multipleOf)
	{
		if (multipleOf <= 0)
		{
			throw new ArgumentOutOfRangeException("multipleOf");
		}
		if (value >= 0)
		{
			return value / multipleOf * multipleOf;
		}
		return (value + multipleOf - 1) / multipleOf * multipleOf;
	}

	/// <summary>
	/// Returns the largest value that is at most is large as 'value' and is a multiple of 'multipleOf'.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static ulong MultipleFloor(ulong value, ulong multipleOf)
	{
		if (multipleOf == 0)
		{
			throw new ArgumentOutOfRangeException("multipleOf");
		}
		return value / multipleOf * multipleOf;
	}

	/// <summary>
	/// Returns the largest value that is at most is large as 'value' and is a multiple of 'multipleOf'.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static int MultipleFloor(int value, int multipleOf)
	{
		if (multipleOf <= 0)
		{
			throw new ArgumentOutOfRangeException("multipleOf");
		}
		if (value >= 0)
		{
			return value / multipleOf * multipleOf;
		}
		return (value + multipleOf - 1) / multipleOf * multipleOf;
	}

	/// <summary>
	/// Returns the largest value that is at most is large as 'value' and is a multiple of 'multipleOf'.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static uint MultipleFloor(uint value, uint multipleOf)
	{
		if (multipleOf == 0)
		{
			throw new ArgumentOutOfRangeException("multipleOf");
		}
		return value / multipleOf * multipleOf;
	}

	/// <summary>
	/// Returns the largest value that is at most is large as 'value' and is a multiple of 'multipleOf'.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static short MultipleFloor(short value, short multipleOf)
	{
		if (multipleOf <= 0)
		{
			throw new ArgumentOutOfRangeException("multipleOf");
		}
		if (value >= 0)
		{
			return (short)(value / multipleOf * multipleOf);
		}
		return (short)((value + multipleOf - 1) / multipleOf * multipleOf);
	}

	/// <summary>
	/// Returns the largest value that is at most is large as 'value' and is a multiple of 'multipleOf'.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static ushort MultipleFloor(ushort value, ushort multipleOf)
	{
		if (multipleOf <= 0)
		{
			throw new ArgumentOutOfRangeException("multipleOf");
		}
		return (ushort)(value / multipleOf * multipleOf);
	}

	/// <summary>
	/// Returns the largest value that is at most is large as 'value' and is a multiple of 'multipleOf'.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static sbyte MultipleFloor(sbyte value, sbyte multipleOf)
	{
		if (multipleOf <= 0)
		{
			throw new ArgumentOutOfRangeException("multipleOf");
		}
		if (value >= 0)
		{
			return (sbyte)(value / multipleOf * multipleOf);
		}
		return (sbyte)((value + multipleOf - 1) / multipleOf * multipleOf);
	}

	/// <summary>
	/// Returns the largest value that is at most is large as 'value' and is a multiple of 'multipleOf'.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static byte MultipleFloor(byte value, byte multipleOf)
	{
		if (multipleOf <= 0)
		{
			throw new ArgumentOutOfRangeException("multipleOf");
		}
		return (byte)(value / multipleOf * multipleOf);
	}

	/// <summary>
	/// Returns the specified value rounded to the nearest whole number.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static double Round(double value)
	{
		return Math.Round(value);
	}

	/// <summary>
	/// Returns the specified value rounded to the nearest whole number.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static float Round(float value)
	{
		return MathF.Round(value);
	}

	/// <summary>
	/// Returns the specified value rounded to the specified number of fractional digits.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static double Round(double value, int digits)
	{
		return Math.Round(value, digits);
	}

	/// <summary>
	/// Returns the specified value rounded to the specified number of fractional digits.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static float Round(float value, int digits)
	{
		return MathF.Round(value, digits);
	}

	/// <summary>
	/// Returns the specified value rounded to the nearest whole number.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static double Round(double value, MidpointRounding mode)
	{
		return Math.Round(value, mode);
	}

	/// <summary>
	/// Returns the specified value rounded to the nearest whole number.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static float Round(float value, MidpointRounding mode)
	{
		return MathF.Round(value, mode);
	}

	/// <summary>
	/// Returns the specified value rounded to the specified number of fractional digits.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static double Round(double value, int digits, MidpointRounding mode)
	{
		return Math.Round(value, digits, mode);
	}

	/// <summary>
	/// Returns the specified value rounded to the specified number of fractional digits.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static float Round(float value, int digits, MidpointRounding mode)
	{
		return MathF.Round(value, digits, mode);
	}

	/// <summary>
	/// Returns the specified value rounded to the multiple
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static float RoundToMult(float value, int multiple)
	{
		return Round(value / (float)multiple) * (float)multiple;
	}

	/// <summary>
	/// Returns the specified value rounded to the multiple
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static double RoundToMult(double value, int multiple)
	{
		return Round(value / (double)multiple) * (double)multiple;
	}

	/// <summary>
	/// Returns the specified value without its fractional portion.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static double Truncate(double value)
	{
		return Math.Truncate(value);
	}

	/// <summary>
	/// Returns the specified value without its fractional portion.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static float Truncate(float value)
	{
		return MathF.Truncate(value);
	}

	/// <summary>
	/// Returns the remainder when dividing 'numerator' by 'denominator'.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static double IEEERemainder(double numerator, double denominator)
	{
		return Math.IEEERemainder(numerator, denominator);
	}

	/// <summary>
	/// Returns the remainder when dividing 'numerator' by 'denominator'.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static float IEEERemainder(float numerator, float denominator)
	{
		return MathF.IEEERemainder(numerator, denominator);
	}

	/// <summary>
	/// Multiplies the specified 32-bit integers, returning the result as a 64-bit integer to avoid any possibility of overflow or underflow.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static long BigMul(int value1, int value2)
	{
		return Math.BigMul(value1, value2);
	}

	/// <summary>
	/// Divides 'numerator' by 'denominator', returning the whole-number result and outputting the remainder.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static int DivRem(int numerator, int denominator, out int remainder)
	{
		return Math.DivRem(numerator, denominator, out remainder);
	}

	/// <summary>
	/// Divides 'numerator' by 'denominator', returning the whole-number result and outputting the remainder.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static long DivRem(long numerator, long denominator, out long remainder)
	{
		return Math.DivRem(numerator, denominator, out remainder);
	}

	/// <summary>
	/// Divides 'numerator' by 'denominator', returning an integer that is rounded down towards negative infinity.
	/// (As opposed to regular division which rounds towards zero.)
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static int DivRoundDown(int numerator, int denoninator)
	{
		int res = numerator / denoninator;
		if (numerator >= 0 || numerator == denoninator * res)
		{
			return res;
		}
		return res - 1;
	}

	/// <summary>
	/// Divides 'numerator' by 'denominator', returning an integer that is rounded down towards negative infinity.
	/// (As opposed to regular division which rounds towards zero.)
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static long DivRoundDown(long numerator, long denoninator)
	{
		long res = numerator / denoninator;
		if (numerator >= 0 || numerator == denoninator * res)
		{
			return res;
		}
		return res - 1;
	}
}
