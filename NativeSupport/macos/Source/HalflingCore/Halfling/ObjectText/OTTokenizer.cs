using System;
using System.Collections.Generic;
using System.IO;

namespace Halfling.ObjectText;

/// <summary>
/// Parses a stream of ObjectText tokens from a text file.
/// </summary>
internal class OTTokenizer
{
	/// <summary>
	/// Specifies the file parsing state that the parser is currently in.
	/// </summary>
	private enum FState
	{
		Start,
		Identifier,
		Whitespace,
		Slash,
		MaybeCommentStart,
		LineComment,
		BlockComment,
		BlockCommentMaybeEnd,
		Quote,
		QuoteBackslash,
		VerbatimQuoteMaybeStartOrEnd,
		VerbatimQuote,
		AddToken,
		Error
	}

	/// <summary>
	/// Specifies the path parsing state that the parser is currently in.
	/// </summary>
	private enum PState
	{
		Start,
		RemainderStart,
		Identifier,
		DotStart,
		FilePath,
		Slash,
		Whitespace,
		DotInternal,
		AddToken,
		Error
	}

	private readonly Queue<OTToken> _tokens = new Queue<OTToken>();

	private OTToken _eofToken;

	/// <summary>
	/// Private constructor to enforce factory methods usage.
	/// </summary>
	private OTTokenizer()
	{
	}

	/// <summary>
	/// Creates an OTTokenizer that parses tokens from an ObjectText file.
	/// </summary>
	public static OTTokenizer TokenizeFile(TextReader reader)
	{
		if (reader == null)
		{
			throw new ArgumentNullException("reader");
		}
		string text = reader.ReadToEnd();
		OTTokenizer ret = new OTTokenizer();
		int tokenStartIndex = 0;
		int nextIndex = 0;
		FState nextState = FState.Start;
		LineCharPosition pos = LineCharPosition.Initial;
		int c;
		while (true)
		{
			c = ((nextIndex < text.Length) ? text[nextIndex] : (-1));
			switch (nextState)
			{
			case FState.Start:
			{
				if (CanStartIdentifier(text, nextIndex, allowHash: false))
				{
					nextState = FState.Identifier;
					goto IL_033f;
				}
				bool flag;
				switch (c)
				{
				case 9:
				case 10:
				case 13:
				case 32:
				case 92:
					flag = true;
					break;
				default:
					flag = false;
					break;
				}
				if (flag)
				{
					nextState = FState.Whitespace;
					goto IL_033f;
				}
				if (c == 47)
				{
					nextState = FState.Slash;
					goto IL_033f;
				}
				if (c == 34)
				{
					nextState = FState.Quote;
					goto IL_033f;
				}
				if (c == 64)
				{
					nextState = FState.VerbatimQuoteMaybeStartOrEnd;
					goto IL_033f;
				}
				if (c >= 0)
				{
					nextState = FState.AddToken;
					goto IL_033f;
				}
				goto case FState.AddToken;
			}
			case FState.Identifier:
			{
				bool flag;
				switch (c)
				{
				case 46:
				case 48:
				case 49:
				case 50:
				case 51:
				case 52:
				case 53:
				case 54:
				case 55:
				case 56:
				case 57:
				case 65:
				case 66:
				case 67:
				case 68:
				case 69:
				case 70:
				case 71:
				case 72:
				case 73:
				case 74:
				case 75:
				case 76:
				case 77:
				case 78:
				case 79:
				case 80:
				case 81:
				case 82:
				case 83:
				case 84:
				case 85:
				case 86:
				case 87:
				case 88:
				case 89:
				case 90:
				case 95:
				case 97:
				case 98:
				case 99:
				case 100:
				case 101:
				case 102:
				case 103:
				case 104:
				case 105:
				case 106:
				case 107:
				case 108:
				case 109:
				case 110:
				case 111:
				case 112:
				case 113:
				case 114:
				case 115:
				case 116:
				case 117:
				case 118:
				case 119:
				case 120:
				case 121:
				case 122:
					flag = true;
					break;
				default:
					flag = false;
					break;
				}
				if (flag)
				{
					goto IL_033f;
				}
				goto case FState.AddToken;
			}
			case FState.Whitespace:
			{
				bool flag;
				switch (c)
				{
				case 47:
					nextState = FState.MaybeCommentStart;
					goto IL_033f;
				case 9:
				case 10:
				case 13:
				case 32:
				case 92:
					flag = true;
					break;
				default:
					flag = false;
					break;
				}
				if (flag)
				{
					goto IL_033f;
				}
				goto case FState.AddToken;
			}
			case FState.Slash:
				switch (c)
				{
				case 47:
					nextState = FState.LineComment;
					goto IL_033f;
				case 42:
					nextState = FState.BlockComment;
					goto IL_033f;
				}
				goto case FState.AddToken;
			case FState.MaybeCommentStart:
				switch (c)
				{
				case 47:
					nextState = FState.LineComment;
					goto IL_033f;
				case 42:
					nextState = FState.BlockComment;
					goto IL_033f;
				}
				nextIndex--;
				c = ((nextIndex < text.Length) ? text[nextIndex] : (-1));
				goto case FState.AddToken;
			case FState.LineComment:
				if (c == 10)
				{
					nextState = FState.Whitespace;
					goto IL_033f;
				}
				if (c >= 0)
				{
					goto IL_033f;
				}
				goto case FState.AddToken;
			case FState.BlockComment:
				if (c == 42)
				{
					nextState = FState.BlockCommentMaybeEnd;
					goto IL_033f;
				}
				if (c >= 0)
				{
					goto IL_033f;
				}
				break;
			case FState.BlockCommentMaybeEnd:
				if (c == 47)
				{
					nextState = FState.Whitespace;
					goto IL_033f;
				}
				if (c >= 0)
				{
					nextState = FState.BlockComment;
					goto IL_033f;
				}
				goto case FState.AddToken;
			case FState.Quote:
				if (c == 34)
				{
					nextState = FState.AddToken;
					goto IL_033f;
				}
				if (c == 92)
				{
					nextState = FState.QuoteBackslash;
					goto IL_033f;
				}
				if ((c >= 0 && c != 10) || 1 == 0)
				{
					goto IL_033f;
				}
				break;
			case FState.QuoteBackslash:
				if ((c >= 0 && c != 10) || 1 == 0)
				{
					nextState = FState.Quote;
					goto IL_033f;
				}
				break;
			case FState.VerbatimQuoteMaybeStartOrEnd:
				if (c == 34)
				{
					nextState = FState.VerbatimQuote;
					goto IL_033f;
				}
				goto case FState.AddToken;
			case FState.VerbatimQuote:
				if (c == 34)
				{
					nextState = FState.VerbatimQuoteMaybeStartOrEnd;
					goto IL_033f;
				}
				if (c >= 0)
				{
					nextState = FState.VerbatimQuote;
					goto IL_033f;
				}
				break;
			case FState.AddToken:
				if (nextIndex > tokenStartIndex)
				{
					string s = text.Substring(tokenStartIndex, nextIndex - tokenStartIndex);
					tokenStartIndex = nextIndex;
					OTToken t = new OTToken(s, pos);
					ret._tokens.Enqueue(t);
					pos = pos.Advance(s);
					nextState = FState.Start;
					goto case FState.Start;
				}
				ret._eofToken = new OTToken(null, pos);
				return ret;
			case FState.Error:
				break;
			default:
				goto IL_033f;
			}
			break;
			IL_033f:
			nextIndex++;
		}
		OTToken t2 = new OTToken($"{(char)(ushort)c}", pos);
		throw new OTParseException(t2);
	}

	/// <summary>
	/// Creates an OTTokenizer that parses tokens from an ObjectText path.
	/// </summary>
	public static OTTokenizer TokenizePath(string text)
	{
		if (text == null)
		{
			throw new ArgumentNullException("text");
		}
		OTTokenizer ret = new OTTokenizer();
		int tokenStartIndex = 0;
		int nextIndex = 0;
		PState nextState = PState.Start;
		PState nextStart = PState.Start;
		LineCharPosition pos = LineCharPosition.Initial;
		int c;
		while (true)
		{
			c = ((nextIndex < text.Length) ? text[nextIndex] : (-1));
			switch (nextState)
			{
			case PState.Start:
				if (c == 32 || c == 10 || c == 13 || c == 9)
				{
					nextState = PState.Start;
					tokenStartIndex++;
					pos.Advance((char)c);
					goto IL_032a;
				}
				if (c == 60)
				{
					nextState = PState.FilePath;
					nextStart = PState.RemainderStart;
					goto IL_032a;
				}
				if (CanStartIdentifier(text, nextIndex, allowHash: true))
				{
					nextState = PState.Identifier;
					nextStart = PState.RemainderStart;
					goto IL_032a;
				}
				if (c == 46)
				{
					nextState = PState.DotStart;
					nextStart = PState.RemainderStart;
					goto IL_032a;
				}
				if ((c == 58 || c == 94 || c == 126) ? true : false)
				{
					nextState = PState.AddToken;
					nextStart = PState.RemainderStart;
					goto IL_032a;
				}
				if (c == 47)
				{
					nextState = PState.AddToken;
					nextStart = PState.Slash;
					goto IL_032a;
				}
				if (c == 38)
				{
					nextState = PState.AddToken;
					goto IL_032a;
				}
				if (c >= 0)
				{
					break;
				}
				goto case PState.AddToken;
			case PState.RemainderStart:
				if (c == 32 || c == 10 || c == 13 || c == 9)
				{
					nextState = PState.RemainderStart;
					tokenStartIndex++;
					pos.Advance((char)c);
					goto IL_032a;
				}
				if (c == 47)
				{
					nextState = PState.Slash;
					tokenStartIndex++;
					pos.Advance((char)c);
					goto IL_032a;
				}
				if (c >= 0)
				{
					break;
				}
				goto case PState.AddToken;
			case PState.Identifier:
				if (IsValidIdentifierCharacter((char)c, allowPeriod: true, allowHash: true))
				{
					goto IL_032a;
				}
				goto case PState.AddToken;
			case PState.DotStart:
				if (c == 46)
				{
					nextState = PState.AddToken;
					goto IL_032a;
				}
				goto case PState.AddToken;
			case PState.FilePath:
				if (c == 62)
				{
					nextState = PState.AddToken;
					goto IL_032a;
				}
				if (c >= 0)
				{
					goto IL_032a;
				}
				break;
			case PState.Slash:
				if (c == 32 || c == 10 || c == 13 || c == 9)
				{
					nextState = PState.Whitespace;
					goto IL_032a;
				}
				if (CanStartIdentifier(text, nextIndex, allowHash: true))
				{
					nextState = PState.Identifier;
					goto IL_032a;
				}
				if ((c == 58 || c == 94) ? true : false)
				{
					nextState = PState.AddToken;
					goto IL_032a;
				}
				if (c == 46)
				{
					nextState = PState.DotInternal;
					goto IL_032a;
				}
				if (c >= 0)
				{
					break;
				}
				goto case PState.AddToken;
			case PState.Whitespace:
				tokenStartIndex++;
				pos.Advance((char)c);
				if (CanStartIdentifier(text, nextIndex, allowHash: true))
				{
					nextState = PState.Identifier;
					goto IL_032a;
				}
				if ((c == 58 || c == 94) ? true : false)
				{
					nextState = PState.AddToken;
					goto IL_032a;
				}
				if (c >= 0)
				{
					if (c == 32 || c == 10 || c == 13 || c == 9)
					{
						goto IL_032a;
					}
					break;
				}
				goto case PState.AddToken;
			case PState.DotInternal:
				if (c == 46)
				{
					nextState = PState.AddToken;
					goto IL_032a;
				}
				break;
			case PState.AddToken:
				if (nextIndex > tokenStartIndex)
				{
					string s = text.Substring(tokenStartIndex, nextIndex - tokenStartIndex);
					tokenStartIndex = nextIndex;
					OTToken t = new OTToken(s, pos);
					ret._tokens.Enqueue(t);
					pos = pos.Advance(s);
					nextState = nextStart;
					if (nextState == PState.Start)
					{
						goto case PState.Start;
					}
					if (nextState == PState.RemainderStart)
					{
						goto case PState.RemainderStart;
					}
					if (nextState == PState.Slash)
					{
						nextStart = PState.RemainderStart;
						goto case PState.Slash;
					}
					throw new Exception("Invalid nextStart.");
				}
				ret._eofToken = new OTToken(null, pos);
				return ret;
			case PState.Error:
				break;
			default:
				goto IL_032a;
			}
			break;
			IL_032a:
			nextIndex++;
		}
		OTToken t2 = new OTToken($"{(char)(ushort)c}", pos);
		throw new OTParseException(t2);
	}

	/// <summary>
	/// Reads the next token from the stream.
	/// </summary>
	public OTToken Read()
	{
		if (!_tokens.TryDequeue(out var t))
		{
			return _eofToken;
		}
		return t;
	}

	private static bool IsValidIdentifierCharacter(char character, bool allowPeriod, bool allowHash)
	{
		if (allowPeriod && character == '.')
		{
			return true;
		}
		if (allowHash && character == '#')
		{
			return true;
		}
		switch (character)
		{
		case '0':
		case '1':
		case '2':
		case '3':
		case '4':
		case '5':
		case '6':
		case '7':
		case '8':
		case '9':
		case 'A':
		case 'B':
		case 'C':
		case 'D':
		case 'E':
		case 'F':
		case 'G':
		case 'H':
		case 'I':
		case 'J':
		case 'K':
		case 'L':
		case 'M':
		case 'N':
		case 'O':
		case 'P':
		case 'Q':
		case 'R':
		case 'S':
		case 'T':
		case 'U':
		case 'V':
		case 'W':
		case 'X':
		case 'Y':
		case 'Z':
		case '_':
		case 'a':
		case 'b':
		case 'c':
		case 'd':
		case 'e':
		case 'f':
		case 'g':
		case 'h':
		case 'i':
		case 'j':
		case 'k':
		case 'l':
		case 'm':
		case 'n':
		case 'o':
		case 'p':
		case 'q':
		case 'r':
		case 's':
		case 't':
		case 'u':
		case 'v':
		case 'w':
		case 'x':
		case 'y':
		case 'z':
			return true;
		default:
			return false;
		}
	}

	private static bool CanStartIdentifierFromPeriod(string text, int periodIndex, bool allowHash)
	{
		for (int index = periodIndex + 1; index < text.Length; index++)
		{
			char c = text[index];
			if (IsValidIdentifierCharacter(c, allowPeriod: false, allowHash))
			{
				return true;
			}
			if (c != '.')
			{
				return false;
			}
		}
		return false;
	}

	private static bool CanStartIdentifier(string text, int index, bool allowHash)
	{
		if (index >= text.Length)
		{
			return false;
		}
		char c = text[index];
		if (!IsValidIdentifierCharacter(c, allowPeriod: false, allowHash))
		{
			if (c == '.')
			{
				return CanStartIdentifierFromPeriod(text, index, allowHash);
			}
			return false;
		}
		return true;
	}
}
