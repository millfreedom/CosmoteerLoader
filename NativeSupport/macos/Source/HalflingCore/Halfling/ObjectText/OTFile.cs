using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.IO;
using Halfling.IO;

namespace Halfling.ObjectText;

/// <summary>
/// Exposes the structure and values of a single ObjectText file.
/// </summary>
public class OTFile : OTGroupNode
{
	private readonly OTFile _root;

	private readonly Dictionary<AbsolutePath, OTFile>? _referencedFiles;

	private string _insignificant1;

	/// <summary>
	/// Gets or sets the path of the file to which this OTFile was last loaded or saved.
	/// </summary>
	public AbsolutePath? FilePath { get; set; }

	/// <summary>
	/// Gets this OTFile or the OTFile that spawned it.
	/// </summary>
	public override OTFile OriginalRoot => _root;

	/// <summary>
	/// Gets the ObjectTextFiles (including this one) that were loaded or created on-demand by this OTFile or one of its referenced ObjectTextFiles.
	/// </summary>
	public IEnumerable<OTFile> ReferencedFiles
	{
		get
		{
			if (_root == this)
			{
				foreach (OTFile value in _referencedFiles.Values)
				{
					yield return value;
				}
				yield break;
			}
			foreach (OTFile value2 in _root._referencedFiles.Values)
			{
				yield return value2;
			}
		}
	}

	/// <summary>
	/// Gets the number of ObjectTextFiles (including this one) that were loaded or created on-demand by this OTFile or one of its referenced ObjectTextFiles.
	/// </summary>
	public int ReferencedFileCount
	{
		get
		{
			if (_root == this)
			{
				return _referencedFiles.Count;
			}
			return _root._referencedFiles.Count;
		}
	}

	/// <summary>
	/// Creates a new empty OTFile.
	/// </summary>
	public OTFile()
		: base(null, LineCharPosition.Initial)
	{
		_insignificant1 = "";
		_root = this;
		FilePath = null;
		_referencedFiles = new Dictionary<AbsolutePath, OTFile>();
		_referencedFiles.Add((AbsolutePath?)Guid.NewGuid().ToString(), this);
	}

	/// <summary>
	/// Loads a new OTFile from the file at the specified path.
	/// </summary>
	public OTFile(string filepath)
		: base(null, LineCharPosition.Initial)
	{
		if (filepath == null)
		{
			throw new ArgumentNullException("filepath");
		}
		_root = this;
		FilePath = new AbsolutePath(filepath);
		_referencedFiles = new Dictionary<AbsolutePath, OTFile>();
		_referencedFiles.Add(FilePath, this);
		using StreamReader sr = new StreamReader(App.Platform?.ResolveAssetPath(FilePath) ?? FilePath);
		ParseFromStream(sr);
	}

	/// <summary>
	/// Reads a new OTFile from the specified TextReader.
	/// </summary>
	public OTFile(TextReader reader)
		: base(null, LineCharPosition.Initial)
	{
		if (reader == null)
		{
			throw new ArgumentNullException("reader");
		}
		_root = this;
		FilePath = null;
		_referencedFiles = new Dictionary<AbsolutePath, OTFile>();
		_referencedFiles.Add((AbsolutePath?)Guid.NewGuid().ToString(), this);
		ParseFromStream(reader);
	}

	/// <summary>
	/// Reads a new OTFile from the specified Stream.
	/// </summary>
	public OTFile(Stream stream)
		: this(new StreamReader(stream))
	{
	}

	/// <summary>
	/// Creates a new empty OTFile and sets its _root to the specified OTFile.
	/// </summary>
	internal OTFile(OTFile root)
		: base(null, LineCharPosition.Initial)
	{
		_insignificant1 = "";
		_root = root;
		FilePath = new AbsolutePath();
	}

	/// <summary>
	/// Loads a new OTFile from the file at the specified path and sets its _root to the specified OTFile.
	/// </summary>
	private OTFile(AbsolutePath path, string sourcePath, OTFile root)
		: base(null, LineCharPosition.Initial)
	{
		_root = root;
		FilePath = path;
		using StreamReader sr = new StreamReader(sourcePath);
		ParseFromStream(sr);
	}

	/// <summary>
	/// Gets the text that defines this OTFile.
	/// </summary>
	public override string GetDefiningText()
	{
		return _insignificant1 + base.GetDefiningText();
	}

	/// <summary>
	/// Writes the text that defines this OTFile to the specified TextWriter.
	/// </summary>
	public override void WriteTo(TextWriter writer)
	{
		if (writer == null)
		{
			throw new ArgumentNullException("writer");
		}
		writer.Write(_insignificant1);
		base.WriteTo(writer);
	}

	/// <summary>
	/// Saves this OTFile to a file at the specified path.
	/// </summary>
	public void SaveAs(string filepath)
	{
		FilePath = new AbsolutePath(filepath);
		using StreamWriter writer = new StreamWriter(FilePath);
		WriteTo(writer);
	}

	/// <summary>
	/// Saves this OTFile and any other ObjectTextFiles that were loaded or created on-demand.
	/// </summary>
	public void SaveAll()
	{
		if (_root == this)
		{
			foreach (OTFile tf in _referencedFiles.Values)
			{
				tf.Save();
			}
			return;
		}
		_root.SaveAll();
	}

	/// <summary>
	/// Saves this OTFile to the most recently loaded or saved filepath.
	/// </summary>
	public void Save()
	{
		if (!string.IsNullOrEmpty(FilePath))
		{
			SaveAs(FilePath);
			return;
		}
		throw new InvalidOperationException("Cannot save the specified OTFile to the most recently loaded or saved file since it was never loaded from or saved to a file.");
	}

	/// <summary>
	/// Completely empties this OTFile.
	/// </summary>
	public void Clear()
	{
		_insignificant1 = "";
		LocalChildren.Clear();
	}

	/// <summary>
	/// Formats this OTFile using the specified formatter..
	/// </summary>
	public override void Format(IOTFormatter formatter)
	{
		if (formatter == null)
		{
			throw new ArgumentNullException("formatter");
		}
		base.Format(formatter);
		formatter.Format(this, ref _insignificant1);
	}

	/// <summary>
	/// Appends the specified text to the initial insignificant body text.
	/// </summary>
	protected override void AppendBodyInsignificant(string text)
	{
		_insignificant1 += text;
	}

	/// <summary>
	/// Returns the OTInheritanceListNode associated with this OTGroupNode, or null if it does not have one.
	/// </summary>
	protected sealed override OTInheritanceListNode? GetInheritanceList()
	{
		return null;
	}

	/// <summary>
	/// Gets the referenced OTFile of the specified filename.
	/// Opens the OTFile if necessary.
	/// </summary>
	internal OTFile? GetReferencedFile(FilePath file)
	{
		AbsolutePath filepath;
		if (file.IsRooted || file.IsExplicitCurrentDirectory)
		{
			filepath = new AbsolutePath(file);
		}
		else
		{
			AbsolutePath baseFilePath = FilePath;
			if ((object)baseFilePath == null)
			{
				throw new InvalidOperationException("Cannot get referenced OTFile when the given path isn't rooted and the root OTFile doesn't have a file path.");
			}
			filepath = new AbsolutePath(baseFilePath.Directory, file);
		}
		if (_root == this)
		{
			lock (_referencedFiles)
			{
				if (_referencedFiles.TryGetValue(filepath, out OTFile rf))
				{
					return rf;
				}
			}
			string sourcePath = App.Platform?.ResolveAssetPath(filepath) ?? filepath;
			if (File.Exists(sourcePath))
			{
				OTFile tf = new OTFile(filepath, sourcePath, this);
				lock (_referencedFiles)
				{
					if (_referencedFiles.TryGetValue(filepath, out OTFile tf2))
					{
						return tf2;
					}
					_referencedFiles.Add(filepath, tf);
					return tf;
				}
			}
			return null;
		}
		return _root.GetReferencedFile(filepath);
	}

	/// <summary>
	/// Parses this OTFile from the specified StreamReader.
	/// </summary>
	[MemberNotNull("_insignificant1")]
	private void ParseFromStream(TextReader reader)
	{
		try
		{
			OTTokenizer tok = OTTokenizer.TokenizeFile(reader);
			OTToken t = tok.Read();
			if (t.IsInsignificant())
			{
				_insignificant1 = t.Text;
				t = tok.Read();
			}
			else
			{
				_insignificant1 = "";
			}
			Parse(t, tok, StopRule, out t);
		}
		catch (OTParseException innerException)
		{
			throw new OTParseException($"Unable to parse file \"{FilePath}\".", innerException, OTToken.Empty, FilePath);
		}
	}

	/// <summary>
	/// Returns whether we should stop reading at the specified token.
	/// </summary>
	private static bool StopRule(OTToken token)
	{
		return token.IsEndOfFile;
	}
}
