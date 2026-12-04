using System;
using System.Globalization;
using System.Linq;
using System.Reflection;
using System.Runtime.Caching;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using Halfling.ObjectText;
using Halfling.Pooling;
using org.mariuszgromada.math.mxparser;

namespace Halfling.Serialization.ObjectText;

/// <summary>
/// Evaluates expressions in ObjectText field nodes.
/// </summary>
internal static class ExpressionEvaluator
{
	private static readonly PrimitiveElement[] s_customFunctions;

	private static readonly ThreadLocal<Expression> s_exp;

	private static readonly Regex s_percentRE;

	private static readonly Regex s_degreesRE;

	private static readonly Regex s_radiansRE;

	private static readonly MemoryCache s_cache;

	static ExpressionEvaluator()
	{
		s_exp = new ThreadLocal<Expression>(() => new Expression(s_customFunctions));
		s_percentRE = new Regex("([0-9]*\\.?[0-9]+)%", RegexOptions.Compiled);
		s_degreesRE = new Regex("([0-9]*\\.?[0-9]+)d", RegexOptions.Compiled);
		s_radiansRE = new Regex("([0-9]*\\.?[0-9]+)r", RegexOptions.Compiled);
		s_cache = new MemoryCache("ExpressionEvaluator");
		s_customFunctions = (from type in AppDomain.CurrentDomain.GetAssemblies().SelectMany((Assembly assembly) => assembly.GetLoadableTypes())
			where typeof(IMathFunction).IsAssignableFrom(type) && !type.IsAbstract
			select type).Select(_GetFunction).ToArray();
		static PrimitiveElement _GetFunction(Type type)
		{
			IMathFunction definition = (IMathFunction)Activator.CreateInstance(type);
			return new Function(definition.Name, definition);
		}
	}

	/// <summary>
	/// Evaluates the equation stored at the specified field node.
	/// </summary>
	public static T Evaluate<T>(OTFieldNode node)
	{
		OTContext context = SerialState.CurrentOperation?.GetOTContext();
		return EvaluateImpl<T>(node, context);
	}

	/// <summary>
	/// Evaluates the equation stored at the specified field node.
	/// </summary>
	private static T EvaluateImpl<T>(OTFieldNode node, OTContext? context)
	{
		if (node == null)
		{
			throw new ArgumentNullException("node");
		}
		string str = ReplaceReferences(node, context);
		str = ReplaceSuffixes(str);
		if (!double.TryParse(str, NumberStyles.Float, CultureInfo.InvariantCulture, out var value))
		{
			if (s_cache[str] is double d)
			{
				value = d;
			}
			else
			{
				Expression exp = s_exp.Value;
				exp.setExpressionString(str);
				value = exp.calculate();
				if (!exp.getSyntaxStatus())
				{
					throw new DeserializeException("Error evaluating math expression at path " + node.PathAndPosWithFile + ": " + exp.getErrorMessage());
				}
				s_cache.Add(str, value, DateTimeOffset.Now + TimeSpan.FromMinutes(1L));
			}
		}
		T ret = (T)Convert.ChangeType(value, typeof(T));
		TypeCode typeCode = Type.GetTypeCode(typeof(T));
		if ((uint)(typeCode - 5) <= 7u && !Convert.ToDouble(ret).Equals(value))
		{
			throw new DeserializeException($"Math expression at path {node.PathAndPosWithFile} evaluated to {value} which is not compatible with the desired type '{typeof(T).Name}'");
		}
		return ret;
	}

	/// <summary>
	/// Replaces references in the specified string with their actual values.
	/// </summary>
	private static string ReplaceReferences(OTFieldNode node, OTContext? context)
	{
		StringBuilder sb;
		using (TempStringBuilder.Alloc(node.Value, out sb))
		{
			for (int i = 0; i < sb.Length; i++)
			{
				if (sb[i] == '(' && i < sb.Length - 1 && sb[i + 1] == '&')
				{
					int endIndex;
					for (endIndex = i + 1; endIndex < sb.Length && sb[endIndex] != ')'; endIndex++)
					{
					}
					int len = endIndex - i - 1;
					string refStr = sb.ToString(i + 2, len - 1);
					OTContext newContext = null;
					if (!(node.Parent?.FindAtPath(refStr, context, out newContext) is OTFieldNode referencedNode))
					{
						throw new DeserializeException($"Reference '{refStr}' in expression at path {node.PathAndPosWithFile} does not refer to a field node.");
					}
					string valueStr = EvaluateImpl<double>(referencedNode, newContext).ToString("R", CultureInfo.InvariantCulture);
					sb.Remove(i + 1, len);
					sb.Insert(i + 1, valueStr);
					i += valueStr.Length + 2;
				}
			}
			return sb.ToString();
		}
	}

	/// <summary>
	/// Replaces any numbers with suffixes in the specified string with their actual numbers.
	/// </summary>
	private static string ReplaceSuffixes(string str)
	{
		str = s_percentRE.Replace(str, (Match match) => (double.Parse(match.Groups[1].Value, CultureInfo.InvariantCulture) / 100.0).ToString("R", CultureInfo.InvariantCulture));
		str = s_degreesRE.Replace(str, (Match match) => (double.Parse(match.Groups[1].Value, CultureInfo.InvariantCulture) / 360.0 * (Math.PI * 2.0)).ToString("R", CultureInfo.InvariantCulture));
		str = s_radiansRE.Replace(str, (Match match) => match.Groups[1].Value);
		return str;
	}
}
