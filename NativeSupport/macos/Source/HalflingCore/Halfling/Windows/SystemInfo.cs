using System;
using System.Text;

namespace Halfling.Windows;

/// <summary>
/// Stores various information about the user's computer system.
/// </summary>
public class SystemInfo
{
	public string? OSName { get; }

	public string? OSArchitecture { get; }

	public string? OSVersion { get; }

	public string? CPUName { get; }

	public int LogicalCores { get; }

	public int PhysicalCores { get; }

	public ulong SystemRAM { get; }

	public string? VideoAdapterName { get; }

	public ulong VideoAdapterRAM { get; }

	public string? VideoAdapterVersion { get; }

	public DateTime? VideoAdapterDate { get; }

	/// <summary>
	/// Creates a new SystemInfo object.
	/// </summary>
	public SystemInfo(string? osName, string? osArchitecture, string? osVersion, string? cpuName, int logicalCores, int physicalCores, ulong systemRam, string? videoAdapterName, ulong videoAdapterRam, string? videoAdapterVersion, DateTime? videoAdapterDate)
	{
		OSName = osName;
		OSArchitecture = osArchitecture;
		OSVersion = osVersion;
		CPUName = cpuName;
		LogicalCores = logicalCores;
		PhysicalCores = physicalCores;
		SystemRAM = systemRam;
		VideoAdapterName = videoAdapterName;
		VideoAdapterRAM = videoAdapterRam;
		VideoAdapterVersion = videoAdapterVersion;
		VideoAdapterDate = videoAdapterDate;
	}

	/// <summary>
	/// Returns the string description of this SystemInfo.
	/// </summary>
	public override string ToString()
	{
		StringBuilder sb = new StringBuilder();
		StringBuilder stringBuilder = sb;
		StringBuilder stringBuilder2 = stringBuilder;
		StringBuilder.AppendInterpolatedStringHandler handler = new StringBuilder.AppendInterpolatedStringHandler(2, 3, stringBuilder);
		handler.AppendFormatted(OSName);
		handler.AppendLiteral(" ");
		handler.AppendFormatted(OSArchitecture);
		handler.AppendLiteral(" ");
		handler.AppendFormatted(OSVersion);
		stringBuilder2.AppendLine(ref handler);
		stringBuilder = sb;
		StringBuilder stringBuilder3 = stringBuilder;
		handler = new StringBuilder.AppendInterpolatedStringHandler(29, 3, stringBuilder);
		handler.AppendFormatted(CPUName);
		handler.AppendLiteral(" (");
		handler.AppendFormatted(LogicalCores);
		handler.AppendLiteral(" logical / ");
		handler.AppendFormatted(PhysicalCores);
		handler.AppendLiteral(" physical cores)");
		stringBuilder3.AppendLine(ref handler);
		stringBuilder = sb;
		StringBuilder stringBuilder4 = stringBuilder;
		handler = new StringBuilder.AppendInterpolatedStringHandler(7, 1, stringBuilder);
		handler.AppendFormatted((double)SystemRAM / 1048576.0, ".0");
		handler.AppendLiteral(" MB RAM");
		stringBuilder4.AppendLine(ref handler);
		stringBuilder = sb;
		StringBuilder stringBuilder5 = stringBuilder;
		handler = new StringBuilder.AppendInterpolatedStringHandler(6, 3, stringBuilder);
		handler.AppendFormatted(VideoAdapterName);
		handler.AppendLiteral(" (");
		handler.AppendFormatted(VideoAdapterVersion);
		handler.AppendLiteral(") (");
		handler.AppendFormatted(VideoAdapterDate?.ToShortDateString() ?? "unknown");
		handler.AppendLiteral(")");
		stringBuilder5.AppendLine(ref handler);
		stringBuilder = sb;
		StringBuilder stringBuilder6 = stringBuilder;
		handler = new StringBuilder.AppendInterpolatedStringHandler(8, 1, stringBuilder);
		handler.AppendFormatted((double)VideoAdapterRAM / 1048576.0, ".0");
		handler.AppendLiteral(" MB VRAM");
		stringBuilder6.AppendLine(ref handler);
		return sb.ToString();
	}
}
