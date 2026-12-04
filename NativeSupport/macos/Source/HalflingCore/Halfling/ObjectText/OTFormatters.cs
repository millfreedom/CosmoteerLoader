namespace Halfling.ObjectText;

/// <summary>
/// Contains predefined static IOTFormatter objects.
/// </summary>
public static class OTFormatters
{
	/// <summary>
	/// Formats ObjectText nodes with human-readable spacing, line breaks, and indentation.
	/// </summary>
	public class HumanReadableFormatter : IOTFormatter
	{
		public void Format(OTFile node, ref string insignificant1)
		{
			insignificant1 = "";
		}

		public void Format(OTListNodeEx node, ref bool colon, ref string insignificant1)
		{
			string tabs = MakeTabs(node);
			colon = false;
			if (node.LocalChildren.Count > 0)
			{
				insignificant1 = "\n\t" + tabs;
			}
			else
			{
				insignificant1 = "";
			}
		}

		public void Format(OTListedReferenceNode node, ref string insignificant1, ref string insignificant2, ref string terminator)
		{
			insignificant1 = "";
			insignificant2 = "";
			terminator = "";
		}

		public void Format(OTListedListNode node, ref string insignificant1, ref string terminator)
		{
			insignificant1 = "";
			terminator = "";
		}

		public void Format(OTListedGroupNode node, ref string insignificant1, ref string terminator)
		{
			insignificant1 = "";
			terminator = "";
		}

		public void Format(OTListedFieldNode node, ref string insignificant1, ref string terminator)
		{
			insignificant1 = "";
			terminator = "";
		}

		public void Format(OTListedVoidNode node, ref string insignificant1, ref string terminator)
		{
			insignificant1 = "";
			terminator = "";
		}

		public void Format(OTListNode node, string[] bodyInsignificants)
		{
			string tabs = MakeTabs(node);
			for (int i = 0; i < bodyInsignificants.Length - 1; i++)
			{
				bodyInsignificants[i] = "\n" + MakeTabs(node.LocalChildren[i]);
			}
			if (bodyInsignificants.Length != 0)
			{
				bodyInsignificants[^1] = "\n" + tabs;
			}
		}

		public void Format(OTInheritanceReferenceNode node, ref string insignificant1, ref string terminator)
		{
			insignificant1 = "";
			terminator = (node.IsLastLocalNodeInParent ? "" : ",");
		}

		public void Format(OTInheritanceListNode node, ref string insignificant1, string[] bodyInsignificants)
		{
			string tabs = MakeTabs(node.Parent);
			if (node.LocalChildren.Count > 0)
			{
				insignificant1 = " ";
				for (int i = 0; i < bodyInsignificants.Length - 1; i++)
				{
					bodyInsignificants[i] = " ";
				}
				if (bodyInsignificants.Length != 0)
				{
					if (node.Parent is IOTGroupedNode)
					{
						bodyInsignificants[^1] = "\n" + tabs;
					}
					else
					{
						bodyInsignificants[^1] = " ";
					}
				}
			}
			else if (node.Parent is IOTGroupedNode)
			{
				if (node.Parent is OTGroupNode && node.Parent.LocalChildren.Count == 0)
				{
					insignificant1 = "";
				}
				else if (node.Parent is OTListNode && node.Parent.LocalChildren.Count == 0)
				{
					insignificant1 = "";
				}
				else
				{
					insignificant1 = "\n" + tabs;
				}
			}
			else
			{
				insignificant1 = "";
			}
		}

		public void Format(OTGroupNodeEx node, ref bool colon, ref string insignificant1)
		{
			string tabs = MakeTabs(node);
			colon = false;
			if (node.LocalChildren.Count > 0)
			{
				insignificant1 = "\n\t" + tabs;
			}
			else
			{
				insignificant1 = "";
			}
		}

		public void Format(OTGroupedReferenceNode node, ref string insignificant1, ref string insignificant2, ref string insignificant3, ref string insignificant4, ref string terminator)
		{
			insignificant1 = " ";
			insignificant2 = " ";
			insignificant3 = "";
			insignificant4 = "";
			terminator = "";
		}

		public void Format(OTGroupedListNode node, ref string insignificant1, ref string equals, ref string insignificant2, ref string insignificant3, ref string terminator)
		{
			insignificant1 = "";
			equals = "";
			insignificant2 = "";
			insignificant3 = "";
			terminator = "";
		}

		public void Format(OTGroupedGroupNode node, ref string insignificant1, ref string equals, ref string insignificant2, ref string insignificant3, ref string terminator)
		{
			insignificant1 = "";
			equals = "";
			insignificant2 = "";
			insignificant3 = "";
			terminator = "";
		}

		public void Format(OTGroupedFieldNode node, ref string insignificant1, ref string insignificant2, ref string insignificant3, ref string terminator)
		{
			insignificant1 = " ";
			insignificant2 = " ";
			insignificant3 = "";
			terminator = "";
		}

		public void Format(OTGroupedVoidNode node, ref string insignificant1, ref string terminator)
		{
			insignificant1 = "";
			terminator = "";
		}

		public void Format(OTGroupNode node, string[] bodyInsignificants)
		{
			string tabs = MakeTabs(node);
			for (int i = 0; i < bodyInsignificants.Length - 1; i++)
			{
				bodyInsignificants[i] = "\n" + MakeTabs(node.LocalChildren[i]);
			}
			if (bodyInsignificants.Length != 0)
			{
				bodyInsignificants[^1] = "\n" + tabs;
			}
		}

		/// <summary>
		/// Makes a string full of tabs.
		/// </summary>
		private static string MakeTabs(IOTNode? node)
		{
			string tabs = "";
			for (int i = 0; i < ((node != null) ? new int?(node.FileDepth - 1) : ((int?)null)); i++)
			{
				tabs += "\t";
			}
			return tabs;
		}
	}

	/// <summary>
	/// Formats ObjectText nodes with the minimum possible spacing, line breaks, and indentation.
	/// </summary>
	public class NoneFormatter : IOTFormatter
	{
		public void Format(OTFile node, ref string insignificant1)
		{
			insignificant1 = "";
		}

		public void Format(OTListNodeEx node, ref bool colon, ref string insignificant1)
		{
			colon = false;
			insignificant1 = "";
		}

		public void Format(OTListedReferenceNode node, ref string insignificant1, ref string insignificant2, ref string terminator)
		{
			insignificant1 = "";
			insignificant2 = "";
			terminator = (node.IsLastLocalNodeInParent ? "" : ",");
		}

		public void Format(OTListedListNode node, ref string insignificant1, ref string terminator)
		{
			insignificant1 = "";
			terminator = "";
		}

		public void Format(OTListedGroupNode node, ref string insignificant1, ref string terminator)
		{
			insignificant1 = "";
			terminator = "";
		}

		public void Format(OTListedFieldNode node, ref string insignificant1, ref string terminator)
		{
			insignificant1 = "";
			terminator = (node.IsLastLocalNodeInParent ? "" : ",");
		}

		public void Format(OTListedVoidNode node, ref string insignificant1, ref string terminator)
		{
			insignificant1 = "";
			terminator = (node.IsLastLocalNodeInParent ? "" : ",");
		}

		public void Format(OTListNode node, string[] bodyInsignificants)
		{
			for (int i = 0; i < bodyInsignificants.Length; i++)
			{
				bodyInsignificants[i] = "";
			}
		}

		public void Format(OTInheritanceReferenceNode node, ref string insignificant1, ref string terminator)
		{
			insignificant1 = "";
			terminator = (node.IsLastLocalNodeInParent ? "" : ",");
		}

		public void Format(OTInheritanceListNode node, ref string insignificant1, string[] bodyInsignificants)
		{
			insignificant1 = "";
			for (int i = 0; i < bodyInsignificants.Length; i++)
			{
				bodyInsignificants[i] = "";
			}
		}

		public void Format(OTGroupNodeEx node, ref bool colon, ref string insignificant1)
		{
			colon = false;
			insignificant1 = "";
		}

		public void Format(OTGroupedReferenceNode node, ref string insignificant1, ref string insignificant2, ref string insignificant3, ref string insignificant4, ref string terminator)
		{
			insignificant1 = "";
			insignificant2 = "";
			insignificant3 = "";
			insignificant4 = "";
			terminator = (node.IsLastLocalNodeInParent ? "" : ",");
		}

		public void Format(OTGroupedListNode node, ref string insignificant1, ref string equals, ref string insignificant2, ref string insignificant3, ref string terminator)
		{
			insignificant1 = "";
			insignificant2 = "";
			insignificant3 = "";
			terminator = "";
		}

		public void Format(OTGroupedGroupNode node, ref string insignificant1, ref string equals, ref string insignificant2, ref string insignificant3, ref string terminator)
		{
			insignificant1 = "";
			insignificant2 = "";
			insignificant3 = "";
			terminator = "";
		}

		public void Format(OTGroupedFieldNode node, ref string insignificant1, ref string insignificant2, ref string insignificant3, ref string terminator)
		{
			insignificant1 = "";
			insignificant2 = "";
			insignificant3 = "";
			terminator = (node.IsLastLocalNodeInParent ? "" : ",");
		}

		public void Format(OTGroupedVoidNode node, ref string insignificant1, ref string terminator)
		{
			insignificant1 = "";
			terminator = (node.IsLastLocalNodeInParent ? "" : ",");
		}

		public void Format(OTGroupNode node, string[] bodyInsignificants)
		{
			for (int i = 0; i < bodyInsignificants.Length; i++)
			{
				bodyInsignificants[i] = "";
			}
		}
	}

	/// <summary>
	/// Formats ObjectText nodes with human-readable spacing, line breaks, and indentation.
	/// </summary>
	public static readonly HumanReadableFormatter HumanReadable = new HumanReadableFormatter();

	/// <summary>
	/// Formats ObjectText nodes with the minimum possible spacing, line breaks, and indentation.
	/// </summary>
	public static readonly NoneFormatter None = new NoneFormatter();
}
