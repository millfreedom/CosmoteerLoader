using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Linq;
using System.Linq.Expressions;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Text;

namespace Cosmoteer.Scripting;

/// <summary>
/// Compiles rules scripts, which are written in a small subset of Python expression syntax, into delegates.
/// </summary>
/// <remarks>
/// <para>
/// Rules scripts are moddable, so they must not be able to do anything other than what is explicitly exposed to them.
/// A script can only access:
/// <list type="bullet">
/// <item>The variables and functions declared by the context type with <see cref="T:Cosmoteer.Scripting.ScriptVariableAttribute" />.</item>
/// <item>The public instance properties and methods declared directly on types marked with <see cref="T:Cosmoteer.Scripting.ScriptAccessibleAttribute" />.</item>
/// </list>
/// All names are resolved and type-checked when the script is compiled, so invalid scripts fail at load time.
/// </para>
/// <para>
/// Supported syntax (in order of increasing precedence):
/// <list type="bullet">
/// <item><c>a if condition else b</c></item>
/// <item><c>or</c>, <c>and</c>, <c>not</c> (operands must be bools)</item>
/// <item><c>==</c>, <c>!=</c>, <c>&lt;</c>, <c>&lt;=</c>, <c>&gt;</c>, <c>&gt;=</c>, <c>is</c>, <c>is not</c> (not chainable)</item>
/// <item><c>+</c>, <c>-</c>, <c>*</c>, <c>/</c>, <c>%</c>, unary <c>-</c> and <c>+</c> (numbers only; <c>/</c> is always floating-point division)</item>
/// <item><c>x.Property</c>, <c>x.Method(args)</c>, <c>function(args)</c></item>
/// <item>Literals: numbers, <c>'strings'</c>, <c>"strings"</c>, <c>True</c>, <c>False</c>, <c>None</c>; and parentheses.</item>
/// </list>
/// For backwards compatibility, a leading <c>?</c> or <c>&gt;</c> (which previously indicated a Python expression or statement) is ignored.
/// </para>
/// </remarks>
public static class ScriptCompiler
{
	/// <summary>
	/// The static type of the <c>None</c> literal before it is converted to a specific nullable type.
	/// </summary>
	private sealed class NoneType
	{
	}

	/// <summary>
	/// The kinds of tokens.
	/// </summary>
	private enum TokenType
	{
		End,
		Number,
		String,
		Name,
		Symbol
	}

	/// <summary>
	/// A single token in a script.
	/// </summary>
	private readonly record struct Token(TokenType Type, string Text, object? Value, int Position);

	/// <summary>
	/// Parses a script and builds a type-checked expression tree from it.
	/// </summary>
	private sealed class Parser
	{
		private readonly string _source;

		private readonly ParameterExpression _context;

		private readonly List<Token> _tokens;

		private int _index;

		/// <summary>
		/// Gets the current token.
		/// </summary>
		private Token Current => _tokens[_index];

		/// <summary>
		/// Creates a new Parser for the specified script source code.
		/// </summary>
		public Parser(string source, ParameterExpression context)
		{
			source = source.Trim();
			if (source.StartsWith('?') || source.StartsWith('>'))
			{
				source = source.Substring(1).Trim();
			}
			_source = source;
			_context = context;
			_tokens = Tokenize();
		}

		/// <summary>
		/// Parses the entire script and returns the resulting expression.
		/// </summary>
		public Expression ParseScript()
		{
			if (Current.Type == TokenType.End)
			{
				throw Error(0, "Script is empty.");
			}
			Expression expr = ParseConditional();
			if (Current.Type != TokenType.End)
			{
				throw Error(Current.Position, "Unexpected '" + Current.Text + "'.");
			}
			return expr;
		}

		/// <summary>
		/// Converts the specified expression to the specified type, or throws an exception if that is not possible.
		/// </summary>
		public Expression ConvertTo(Expression expr, Type type, int position)
		{
			if (!TryConvertTo(expr, type, out Expression ret))
			{
				throw Error(position, $"Cannot convert {GetTypeName(expr.Type)} to {GetTypeName(type)}.");
			}
			return ret;
		}

		/// <summary>
		/// Splits the source code into tokens.
		/// </summary>
		private List<Token> Tokenize()
		{
			List<Token> tokens = new List<Token>();
			int i = 0;
			while (i < _source.Length)
			{
				char c = _source[i];
				int start = i;
				if (char.IsWhiteSpace(c))
				{
					i++;
					continue;
				}
				int num;
				if (char.IsAsciiDigit(c) || (c == '.' && i + 1 < _source.Length && char.IsAsciiDigit(_source[i + 1])))
				{
					bool isFloat = false;
					for (; i < _source.Length && (char.IsAsciiDigit(_source[i]) || _source[i] == '.' || _source[i] == '_'); i++)
					{
						if (_source[i] == '.')
						{
							isFloat = true;
						}
					}
					if (i < _source.Length && (_source[i] == 'e' || _source[i] == 'E'))
					{
						isFloat = true;
						i++;
						if (i < _source.Length && (_source[i] == '+' || _source[i] == '-'))
						{
							i++;
						}
						for (; i < _source.Length && char.IsAsciiDigit(_source[i]); i++)
						{
						}
					}
					string source = _source;
					num = start;
					string text = source.Substring(num, i - num);
					string number = text.Replace("_", "");
					object value;
					int n;
					if (isFloat && double.TryParse(number, NumberStyles.Float, CultureInfo.InvariantCulture, out var d))
					{
						value = d;
					}
					else if (!isFloat && int.TryParse(number, NumberStyles.None, CultureInfo.InvariantCulture, out n))
					{
						value = n;
					}
					else
					{
						if (isFloat || !long.TryParse(number, NumberStyles.None, CultureInfo.InvariantCulture, out var l))
						{
							throw Error(start, "Invalid number '" + text + "'.");
						}
						value = l;
					}
					tokens.Add(new Token(TokenType.Number, text, value, start));
					continue;
				}
				if (!char.IsLetter(c))
				{
					switch (c)
					{
					case '_':
						break;
					case '"':
					case '\'':
					{
						StringBuilder sb = new StringBuilder();
						i++;
						while (true)
						{
							if (i >= _source.Length)
							{
								throw Error(start, "Unterminated string.");
							}
							char sc = _source[i++];
							if (sc == c)
							{
								break;
							}
							if (sc == '\\')
							{
								if (i >= _source.Length)
								{
									throw Error(start, "Unterminated string.");
								}
								char esc = _source[i++];
								StringBuilder stringBuilder = sb;
								stringBuilder.Append(esc switch
								{
									'n' => '\n', 
									't' => '\t', 
									'r' => '\r', 
									'0' => '\0', 
									_ => esc, 
								});
							}
							else
							{
								sb.Append(sc);
							}
						}
						string source2 = _source;
						num = start;
						tokens.Add(new Token(TokenType.String, source2.Substring(num, i - num), sb.ToString(), start));
						continue;
					}
					default:
					{
						string symbol = null;
						bool flag = i + 1 < _source.Length;
						bool flag2 = flag;
						if (flag2)
						{
							bool flag3;
							switch (_source.Substring(i, 2))
							{
							case "==":
							case "!=":
							case "<=":
							case ">=":
								flag3 = true;
								break;
							default:
								flag3 = false;
								break;
							}
							flag2 = flag3;
						}
						if (flag2)
						{
							symbol = _source.Substring(i, 2);
						}
						else if ("()<>+-*/%.,".Contains(c))
						{
							symbol = c.ToString();
						}
						if (symbol == null)
						{
							throw Error(start, $"Unexpected character '{c}'.");
						}
						i += symbol.Length;
						tokens.Add(new Token(TokenType.Symbol, symbol, null, start));
						continue;
					}
					}
				}
				for (; i < _source.Length && (char.IsLetterOrDigit(_source[i]) || _source[i] == '_'); i++)
				{
				}
				string source3 = _source;
				num = start;
				tokens.Add(new Token(TokenType.Name, source3.Substring(num, i - num), null, start));
			}
			tokens.Add(new Token(TokenType.End, "end of script", null, _source.Length));
			return tokens;
		}

		/// <summary>
		/// Advances past the current token if it is the specified symbol.
		/// </summary>
		private bool AcceptSymbol(string symbol)
		{
			if (Current.Type == TokenType.Symbol && Current.Text == symbol)
			{
				_index++;
				return true;
			}
			return false;
		}

		/// <summary>
		/// Advances past the current token if it is the specified keyword.
		/// </summary>
		private bool AcceptKeyword(string keyword)
		{
			if (Current.Type == TokenType.Name && Current.Text == keyword)
			{
				_index++;
				return true;
			}
			return false;
		}

		/// <summary>
		/// Advances past the current token, which must be the specified symbol.
		/// </summary>
		private void ExpectSymbol(string symbol)
		{
			if (!AcceptSymbol(symbol))
			{
				throw Error(Current.Position, $"Expected '{symbol}' but found '{Current.Text}'.");
			}
		}

		/// <summary>
		/// Advances past the current token, which must be the specified keyword.
		/// </summary>
		private void ExpectKeyword(string keyword)
		{
			if (!AcceptKeyword(keyword))
			{
				throw Error(Current.Position, $"Expected '{keyword}' but found '{Current.Text}'.");
			}
		}

		/// <summary>
		/// Advances past the current token, which must be a non-keyword name, and returns that name.
		/// </summary>
		private string ExpectName()
		{
			Token token = Current;
			if (token.Type != TokenType.Name || IsKeyword(token.Text))
			{
				throw Error(token.Position, "Expected a name but found '" + token.Text + "'.");
			}
			_index++;
			return token.Text;
		}

		/// <summary>
		/// Returns whether the specified name is a reserved keyword.
		/// </summary>
		private static bool IsKeyword(string name)
		{
			switch (name)
			{
			case "and":
			case "not":
			case "if":
			case "or":
			case "is":
			case "None":
			case "True":
			case "else":
			case "False":
				return true;
			default:
				return false;
			}
		}

		/// <summary>
		/// conditional := or ('if' or 'else' conditional)?
		/// </summary>
		private Expression ParseConditional()
		{
			int position = Current.Position;
			Expression expr = ParseOr();
			if (AcceptKeyword("if"))
			{
				int conditionPosition = Current.Position;
				Expression condition = RequireBool(ParseOr(), conditionPosition);
				ExpectKeyword("else");
				Expression elseExpr = ParseConditional();
				(Expression, Expression) tuple = Unify(expr, elseExpr, position);
				expr = tuple.Item1;
				elseExpr = tuple.Item2;
				expr = Expression.Condition(condition, expr, elseExpr);
			}
			return expr;
		}

		/// <summary>
		/// or := and ('or' and)*
		/// </summary>
		private Expression ParseOr()
		{
			int position = Current.Position;
			Expression left = ParseAnd();
			while (AcceptKeyword("or"))
			{
				int rightPosition = Current.Position;
				Expression right = ParseAnd();
				left = Expression.OrElse(RequireBool(left, position), RequireBool(right, rightPosition));
			}
			return left;
		}

		/// <summary>
		/// and := not ('and' not)*
		/// </summary>
		private Expression ParseAnd()
		{
			int position = Current.Position;
			Expression left = ParseNot();
			while (AcceptKeyword("and"))
			{
				int rightPosition = Current.Position;
				Expression right = ParseNot();
				left = Expression.AndAlso(RequireBool(left, position), RequireBool(right, rightPosition));
			}
			return left;
		}

		/// <summary>
		/// not := 'not' not | comparison
		/// </summary>
		private Expression ParseNot()
		{
			if (AcceptKeyword("not"))
			{
				int position = Current.Position;
				return Expression.Not(RequireBool(ParseNot(), position));
			}
			return ParseComparison();
		}

		/// <summary>
		/// comparison := additive (compare_op additive)?
		/// </summary>
		private Expression ParseComparison()
		{
			Expression left = ParseAdditive();
			int position = Current.Position;
			string op = TryParseComparisonOperator();
			if (op != null)
			{
				Expression right = ParseAdditive();
				left = BindComparison(op, left, right, position);
				if (TryParseComparisonOperator() != null)
				{
					throw Error(Current.Position, "Chained comparisons are not supported.");
				}
			}
			return left;
		}

		/// <summary>
		/// Parses and returns a comparison operator, or null if the current token isn't one.
		/// </summary>
		private string? TryParseComparisonOperator()
		{
			InlineArray6<string> buffer = default;
			buffer[0] = "==";
			buffer[1] = "!=";
			buffer[2] = "<";
			buffer[3] = "<=";
			buffer[4] = ">";
			buffer[5] = ">=";
			ReadOnlySpan<string> readOnlySpan = buffer;
			for (int i = 0; i < readOnlySpan.Length; i++)
			{
				string op = readOnlySpan[i];
				if (AcceptSymbol(op))
				{
					return op;
				}
			}
			if (AcceptKeyword("is"))
			{
				if (!AcceptKeyword("not"))
				{
					return "==";
				}
				return "!=";
			}
			return null;
		}

		/// <summary>
		/// additive := multiplicative (('+' | '-') multiplicative)*
		/// </summary>
		private Expression ParseAdditive()
		{
			Expression left = ParseMultiplicative();
			while (true)
			{
				int position = Current.Position;
				if (AcceptSymbol("+"))
				{
					left = BindArithmetic("+", left, ParseMultiplicative(), position);
					continue;
				}
				if (!AcceptSymbol("-"))
				{
					break;
				}
				left = BindArithmetic("-", left, ParseMultiplicative(), position);
			}
			return left;
		}

		/// <summary>
		/// multiplicative := unary (('*' | '/' | '%') unary)*
		/// </summary>
		private Expression ParseMultiplicative()
		{
			Expression left = ParseUnary();
			while (true)
			{
				int position = Current.Position;
				if (AcceptSymbol("*"))
				{
					left = BindArithmetic("*", left, ParseUnary(), position);
					continue;
				}
				if (AcceptSymbol("/"))
				{
					left = BindArithmetic("/", left, ParseUnary(), position);
					continue;
				}
				if (!AcceptSymbol("%"))
				{
					break;
				}
				left = BindArithmetic("%", left, ParseUnary(), position);
			}
			return left;
		}

		/// <summary>
		/// unary := ('-' | '+') unary | postfix
		/// </summary>
		private Expression ParseUnary()
		{
			int position = Current.Position;
			if (AcceptSymbol("-"))
			{
				Expression operand = ParseUnary();
				if (!IsNumeric(operand.Type))
				{
					throw Error(position, "Operator '-' cannot be applied to " + GetTypeName(operand.Type) + ".");
				}
				return Expression.Negate(Promote(operand, GetPromotedType(operand.Type, operand.Type)));
			}
			if (AcceptSymbol("+"))
			{
				Expression operand2 = ParseUnary();
				if (!IsNumeric(operand2.Type))
				{
					throw Error(position, "Operator '+' cannot be applied to " + GetTypeName(operand2.Type) + ".");
				}
				return operand2;
			}
			return ParsePostfix();
		}

		/// <summary>
		/// postfix := primary ('.' name ('(' arguments ')')?)*
		/// </summary>
		private Expression ParsePostfix()
		{
			Expression expr = ParsePrimary();
			while (AcceptSymbol("."))
			{
				int position = Current.Position;
				string name = ExpectName();
				expr = ((!AcceptSymbol("(")) ? BindProperty(expr, name, position) : BindMethodCall(expr, name, ParseArguments(), position));
			}
			return expr;
		}

		/// <summary>
		/// primary := number | string | 'True' | 'False' | 'None' | name | name '(' arguments ')' | '(' conditional ')'
		/// </summary>
		private Expression ParsePrimary()
		{
			Token token = Current;
			switch (token.Type)
			{
			case TokenType.Number:
			case TokenType.String:
				_index++;
				return Expression.Constant(token.Value);
			case TokenType.Name:
			{
				if (AcceptKeyword("True"))
				{
					return Expression.Constant(true);
				}
				if (AcceptKeyword("False"))
				{
					return Expression.Constant(false);
				}
				if (AcceptKeyword("None"))
				{
					return Expression.Constant(null, typeof(NoneType));
				}
				string name = ExpectName();
				if (AcceptSymbol("("))
				{
					return BindFunctionCall(name, ParseArguments(), token.Position);
				}
				return BindVariable(name, token.Position);
			}
			case TokenType.Symbol:
				if (token.Text == "(")
				{
					_index++;
					Expression expr = ParseConditional();
					ExpectSymbol(")");
					return expr;
				}
				break;
			}
			throw Error(token.Position, "Expected an expression but found '" + token.Text + "'.");
		}

		/// <summary>
		/// arguments := (conditional (',' conditional)*)? ')'
		/// (The opening parenthesis must have already been parsed.)
		/// </summary>
		private List<(Expression Expr, int Position)> ParseArguments()
		{
			List<(Expression, int)> args = new List<(Expression, int)>();
			if (AcceptSymbol(")"))
			{
				return args;
			}
			do
			{
				int position = Current.Position;
				args.Add((ParseConditional(), position));
			}
			while (AcceptSymbol(","));
			ExpectSymbol(")");
			return args;
		}

		/// <summary>
		/// Binds a top-level variable declared by the context type.
		/// </summary>
		private Expression BindVariable(string name, int position)
		{
			if (!GetContextMembers(_context.Type).TryGetValue(name, out List<MemberInfo> members))
			{
				throw Error(position, "Unknown variable '" + name + "'.");
			}
			foreach (MemberInfo member in members)
			{
				MemberInfo memberInfo = member;
				if (!(memberInfo is PropertyInfo pi))
				{
					if (memberInfo is FieldInfo fi)
					{
						return Expression.Field(fi.IsStatic ? null : _context, fi);
					}
				}
				else if (pi.GetMethod != null && pi.GetIndexParameters().Length == 0)
				{
					return Expression.Property(pi.GetMethod.IsStatic ? null : _context, pi);
				}
			}
			throw Error(position, "'" + name + "' is a function and must be called.");
		}

		/// <summary>
		/// Binds a call to a top-level function declared by the context type.
		/// </summary>
		private Expression BindFunctionCall(string name, List<(Expression Expr, int Position)> args, int position)
		{
			if (!GetContextMembers(_context.Type).TryGetValue(name, out List<MemberInfo> members))
			{
				throw Error(position, "Unknown function '" + name + "'.");
			}
			List<MethodInfo> methods = members.OfType<MethodInfo>().ToList();
			if (methods.Count == 0)
			{
				throw Error(position, "'" + name + "' is not a function.");
			}
			return BindCall(methods, (MethodInfo m) => (!m.IsStatic) ? _context : null, name, args, position);
		}

		/// <summary>
		/// Binds access to a property of a script-accessible type.
		/// </summary>
		private Expression BindProperty(Expression target, string name, int position)
		{
			Type type = target.Type;
			if (!IsAccessible(type))
			{
				throw Error(position, "Cannot access members of " + GetTypeName(type) + ".");
			}
			PropertyInfo pi = type.GetProperty(name, BindingFlags.DeclaredOnly | BindingFlags.Instance | BindingFlags.Public);
			if (!(pi == null))
			{
				MethodInfo getMethod = pi.GetMethod;
				if ((object)getMethod != null && getMethod.IsPublic && pi.GetIndexParameters().Length == 0)
				{
					return Expression.Property(target, pi);
				}
			}
			if (GetAccessibleMethods(type, name).Count > 0)
			{
				throw Error(position, "'" + name + "' is a method and must be called.");
			}
			throw Error(position, GetTypeName(type) + " has no property named '" + name + "'.");
		}

		/// <summary>
		/// Binds a call to a method of a script-accessible type.
		/// </summary>
		private Expression BindMethodCall(Expression target, string name, List<(Expression Expr, int Position)> args, int position)
		{
			Type type = target.Type;
			if (!IsAccessible(type))
			{
				throw Error(position, "Cannot access members of " + GetTypeName(type) + ".");
			}
			List<MethodInfo> methods = GetAccessibleMethods(type, name);
			if (methods.Count == 0)
			{
				throw Error(position, GetTypeName(type) + " has no method named '" + name + "'.");
			}
			return BindCall(methods, (MethodInfo _) => target, name, args, position);
		}

		/// <summary>
		/// Returns the script-accessible methods with the specified name declared on the specified type.
		/// </summary>
		private static List<MethodInfo> GetAccessibleMethods(Type type, string name)
		{
			return (from m in type.GetMethods(BindingFlags.DeclaredOnly | BindingFlags.Instance | BindingFlags.Public)
				where m.Name == name && !m.IsSpecialName && !m.ContainsGenericParameters
				select m).ToList();
		}

		/// <summary>
		/// Binds a call to the first of the specified methods whose parameters are compatible with the specified arguments.
		/// </summary>
		private Expression BindCall(List<MethodInfo> methods, Func<MethodInfo, Expression?> getInstance, string name, List<(Expression Expr, int Position)> args, int position)
		{
			foreach (MethodInfo method in methods)
			{
				ParameterInfo[] parameters = method.GetParameters();
				if (args.Count > parameters.Length)
				{
					continue;
				}
				Expression[] converted = new Expression[parameters.Length];
				bool ok = true;
				for (int i = 0; (i < parameters.Length) & ok; i++)
				{
					ParameterInfo pi = parameters[i];
					if (pi.ParameterType.IsByRef)
					{
						ok = false;
					}
					else if (i < args.Count)
					{
						ok = TryConvertTo(args[i].Expr, pi.ParameterType, out converted[i]);
					}
					else if (!pi.HasDefaultValue)
					{
						ok = false;
					}
					else if (pi.DefaultValue == null)
					{
						converted[i] = Expression.Default(pi.ParameterType);
					}
					else
					{
						converted[i] = Expression.Constant(pi.DefaultValue, pi.ParameterType);
					}
				}
				if (ok)
				{
					return Expression.Call(getInstance(method), method, converted);
				}
			}
			throw Error(position, $"'{name}' cannot be called with arguments ({string.Join(", ", args.Select(((Expression Expr, int Position) a) => GetTypeName(a.Expr.Type)))}).");
		}

		/// <summary>
		/// Binds an arithmetic operator.
		/// </summary>
		private Expression BindArithmetic(string op, Expression left, Expression right, int position)
		{
			if (!IsNumeric(left.Type) || !IsNumeric(right.Type))
			{
				throw Error(position, $"Operator '{op}' cannot be applied to {GetTypeName(left.Type)} and {GetTypeName(right.Type)}.");
			}
			Type type = GetPromotedType(left.Type, right.Type);
			if (op == "/" && !IsFloatingPoint(type))
			{
				type = typeof(double);
			}
			left = Promote(left, type);
			right = Promote(right, type);
			return op switch
			{
				"+" => (Expression)Expression.Add(left, right), 
				"-" => Expression.Subtract(left, right), 
				"*" => Expression.Multiply(left, right), 
				"/" => Expression.Divide(left, right), 
				"%" => Expression.Modulo(left, right), 
				_ => throw new ArgumentException("Unknown operator '" + op + "'.", "op"), 
			};
		}

		/// <summary>
		/// Binds a comparison operator.
		/// </summary>
		private Expression BindComparison(string op, Expression left, Expression right, int position)
		{
			ExpressionType exprType = op switch
			{
				"==" => ExpressionType.Equal, 
				"!=" => ExpressionType.NotEqual, 
				"<" => ExpressionType.LessThan, 
				"<=" => ExpressionType.LessThanOrEqual, 
				">" => ExpressionType.GreaterThan, 
				">=" => ExpressionType.GreaterThanOrEqual, 
				_ => throw new ArgumentException("Unknown operator '" + op + "'.", "op"), 
			};
			bool flag = ((exprType == ExpressionType.Equal || exprType == ExpressionType.NotEqual) ? true : false);
			bool isEquality = flag;
			if (IsNumeric(left.Type) && IsNumeric(right.Type))
			{
				Type type = GetPromotedType(left.Type, right.Type);
				return Expression.MakeBinary(exprType, Promote(left, type), Promote(right, type));
			}
			if (isEquality)
			{
				bool leftIsNone = left.Type == typeof(NoneType);
				bool rightIsNone = right.Type == typeof(NoneType);
				if (leftIsNone & rightIsNone)
				{
					return Expression.Constant(exprType == ExpressionType.Equal);
				}
				if (leftIsNone | rightIsNone)
				{
					Expression other = (leftIsNone ? right : left);
					if (other.Type.IsValueType && Nullable.GetUnderlyingType(other.Type) == null)
					{
						return Expression.Constant(exprType == ExpressionType.NotEqual);
					}
					return Expression.MakeBinary(exprType, other, Expression.Constant(null, other.Type));
				}
				if (left.Type == right.Type)
				{
					try
					{
						return Expression.MakeBinary(exprType, left, right);
					}
					catch (InvalidOperationException)
					{
					}
				}
				if (left.Type.IsAssignableFrom(right.Type) || right.Type.IsAssignableFrom(left.Type))
				{
					Expression equals = Expression.Call(s_objectEquals, Expression.Convert(left, typeof(object)), Expression.Convert(right, typeof(object)));
					if (exprType != ExpressionType.Equal)
					{
						return Expression.Not(equals);
					}
					return equals;
				}
			}
			else if (left.Type == right.Type)
			{
				try
				{
					return Expression.MakeBinary(exprType, left, right);
				}
				catch (InvalidOperationException)
				{
				}
			}
			throw Error(position, $"Operator '{op}' cannot be applied to {GetTypeName(left.Type)} and {GetTypeName(right.Type)}.");
		}

		/// <summary>
		/// Converts two expressions to a common type, such as for the branches of a conditional expression.
		/// </summary>
		private (Expression, Expression) Unify(Expression a, Expression b, int position)
		{
			if (a.Type == b.Type)
			{
				return (a, b);
			}
			if (IsNumeric(a.Type) && IsNumeric(b.Type))
			{
				Type type = GetPromotedType(a.Type, b.Type);
				return (Promote(a, type), Promote(b, type));
			}
			if (TryConvertTo(b, a.Type, out Expression convertedB))
			{
				return (a, convertedB);
			}
			if (TryConvertTo(a, b.Type, out Expression convertedA))
			{
				return (convertedA, b);
			}
			throw Error(position, $"Cannot combine {GetTypeName(a.Type)} and {GetTypeName(b.Type)}.");
		}

		/// <summary>
		/// Attempts to convert the specified expression to the specified type.
		/// Numbers can be implicitly converted between number types, except from floating-point to integer.
		/// </summary>
		private static bool TryConvertTo(Expression expr, Type type, [NotNullWhen(true)] out Expression? converted)
		{
			converted = null;
			if (expr.Type == type)
			{
				converted = expr;
			}
			else if (expr.Type == typeof(NoneType))
			{
				if (!type.IsValueType || Nullable.GetUnderlyingType(type) != null)
				{
					converted = Expression.Constant(null, type);
				}
			}
			else if (IsNumeric(expr.Type) && IsNumeric(type))
			{
				if (!IsFloatingPoint(expr.Type) || IsFloatingPoint(type))
				{
					converted = Expression.Convert(expr, type);
				}
			}
			else
			{
				Type underlying = Nullable.GetUnderlyingType(type);
				if ((object)underlying != null && TryConvertTo(expr, underlying, out Expression convertedUnderlying))
				{
					converted = Expression.Convert(convertedUnderlying, type);
				}
				else if (type.IsAssignableFrom(expr.Type))
				{
					converted = Expression.Convert(expr, type);
				}
			}
			return converted != null;
		}

		/// <summary>
		/// Converts the specified numeric expression to the specified numeric type if it isn't already of that type.
		/// </summary>
		private static Expression Promote(Expression expr, Type type)
		{
			if (!(expr.Type == type))
			{
				return Expression.Convert(expr, type);
			}
			return expr;
		}

		/// <summary>
		/// Throws an exception if the specified expression is not a bool.
		/// </summary>
		private Expression RequireBool(Expression expr, int position)
		{
			if (expr.Type != typeof(bool))
			{
				throw Error(position, "Expected a bool but found " + GetTypeName(expr.Type) + ".");
			}
			return expr;
		}

		/// <summary>
		/// Creates an exception describing an error at the specified position in the source code.
		/// </summary>
		private ScriptException Error(int position, string message)
		{
			return new ScriptException($"{message} (At column {position + 1} of script \"{_source}\".)");
		}
	}

	private static readonly ConcurrentDictionary<Type, Dictionary<string, List<MemberInfo>>> s_contextMembers = new ConcurrentDictionary<Type, Dictionary<string, List<MemberInfo>>>();

	private static readonly MethodInfo s_objectEquals = typeof(object).GetMethod("Equals", BindingFlags.Static | BindingFlags.Public);

	/// <summary>
	/// Compiles the specified script source code into a delegate that returns a value.
	/// </summary>
	/// <exception cref="T:Cosmoteer.Scripting.ScriptException">The source code is invalid.</exception>
	public static Func<TContext, TResult> CompileFunc<TContext, TResult>(string source)
	{
		ParameterExpression context = Expression.Parameter(typeof(TContext), "context");
		Parser parser = new Parser(source, context);
		Expression body = parser.ParseScript();
		body = parser.ConvertTo(body, typeof(TResult), 0);
		return Expression.Lambda<Func<TContext, TResult>>(body, new ParameterExpression[1] { context }).Compile();
	}

	/// <summary>
	/// Compiles the specified script source code into a delegate that is executed for its side effects.
	/// </summary>
	/// <exception cref="T:Cosmoteer.Scripting.ScriptException">The source code is invalid.</exception>
	public static Action<TContext> CompileAction<TContext>(string source)
	{
		ParameterExpression context = Expression.Parameter(typeof(TContext), "context");
		Parser parser = new Parser(source, context);
		Expression body = parser.ParseScript();
		return Expression.Lambda<Action<TContext>>(body, new ParameterExpression[1] { context }).Compile();
	}

	/// <summary>
	/// Returns the script-accessible variables and functions of the specified context type, grouped by name.
	/// </summary>
	private static Dictionary<string, List<MemberInfo>> GetContextMembers(Type contextType)
	{
		return s_contextMembers.GetOrAdd(contextType, (Type type) =>
		{
			Dictionary<string, List<MemberInfo>> dictionary = new Dictionary<string, List<MemberInfo>>();
			MemberInfo[] members = type.GetMembers(BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
			foreach (MemberInfo memberInfo in members)
			{
				foreach (ScriptVariableAttribute current in memberInfo.GetCustomAttributes<ScriptVariableAttribute>())
				{
					if (!dictionary.TryGetValue(current.Name, out var value))
					{
						dictionary.Add(current.Name, value = new List<MemberInfo>());
					}
					value.Add(memberInfo);
				}
			}
			return dictionary;
		});
	}

	/// <summary>
	/// Returns whether scripts can access the members of the specified type.
	/// </summary>
	private static bool IsAccessible(Type type)
	{
		return type.IsDefined(typeof(ScriptAccessibleAttribute), inherit: false);
	}

	/// <summary>
	/// Returns whether the specified type is a number type supported by scripts.
	/// </summary>
	private static bool IsNumeric(Type type)
	{
		if (!(type == typeof(int)) && !(type == typeof(long)) && !(type == typeof(float)) && !(type == typeof(double)) && !(type == typeof(short)) && !(type == typeof(ushort)) && !(type == typeof(byte)) && !(type == typeof(sbyte)))
		{
			return type == typeof(uint);
		}
		return true;
	}

	/// <summary>
	/// Returns whether the specified type is a floating-point number type.
	/// </summary>
	private static bool IsFloatingPoint(Type type)
	{
		if (!(type == typeof(float)))
		{
			return type == typeof(double);
		}
		return true;
	}

	/// <summary>
	/// Returns the type that two numeric operands should be promoted to before being combined.
	/// </summary>
	private static Type GetPromotedType(Type a, Type b)
	{
		if (a == typeof(double) || b == typeof(double))
		{
			return typeof(double);
		}
		if (a == typeof(float) || b == typeof(float))
		{
			return typeof(float);
		}
		if (a == typeof(long) || b == typeof(long) || a == typeof(uint) || b == typeof(uint))
		{
			return typeof(long);
		}
		return typeof(int);
	}

	/// <summary>
	/// Returns the name of the specified type for use in error messages.
	/// </summary>
	private static string GetTypeName(Type type)
	{
		if (type == typeof(NoneType))
		{
			return "None";
		}
		Type underlying = Nullable.GetUnderlyingType(type);
		if ((object)underlying != null)
		{
			return underlying.Name + "?";
		}
		return type.Name;
	}
}
