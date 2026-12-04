using Cosmoteer.Localization;
using Cosmoteer.Steamworks;
using Halfling.Geometry;
using Halfling.Graphics.Text;
using Halfling.Gui;

namespace Cosmoteer.Gui;

/// <summary>
/// Displays the amount of cloud storage space used and remaining.
/// </summary>
internal class CloudStorageDisplay : SimpleBox
{
	/// <summary>
	/// Creates a new CloudStorageDisplay.
	/// </summary>
	public CloudStorageDisplay()
	{
		Steam.GetCloudQuota(out var totalBytes, out var availableBytes);
		ulong usedBytes = totalBytes - availableBytes;
		float used = (float)((double)usedBytes / (double)totalBytes);
		NineSlice.Flags = NineSliceFlags.None;
		ToolTips.TextProvider = Strings.KeyStringFmt("CloudStorage/UsedTipFmt", usedBytes.ToFileSize(2), totalBytes.ToFileSize(2), availableBytes.ToFileSize(2));
		Label cloudLbl = new Label();
		cloudLbl.PercentileRect = new Rect(0f, 0f, 100f, 50f);
		cloudLbl.Bottom = -1f;
		cloudLbl.TextProvider = Strings.KeyStringFmt("CloudStorage/UsedFmt", used * 100f);
		cloudLbl.TextRenderer.HAlignment = HAlignment.Center;
		cloudLbl.TextRenderer.VAlignment = VAlignment.Bottom;
		cloudLbl.TextRenderer.FontSize = 14;
		cloudLbl.TextRenderer.XmlFormatting = true;
		AddChild(cloudLbl);
		AddChild(new ProgressBar
		{
			PercentileRect = new Rect(0f, 50f, 100f, 0f),
			Y = 1f,
			Height = 16f,
			EmptyValue = 0f,
			FullValue = 1f,
			Value = used
		});
	}
}
