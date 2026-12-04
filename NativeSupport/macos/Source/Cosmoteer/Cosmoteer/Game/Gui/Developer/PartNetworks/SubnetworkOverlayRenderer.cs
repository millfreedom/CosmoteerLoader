using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using Cosmoteer.Gui;
using Cosmoteer.Ships;
using Cosmoteer.Ships.Networks;
using Cosmoteer.Ships.Parts;
using Halfling;
using Halfling.Geometry;
using Halfling.Graphics;
using Halfling.Graphics.Text;

namespace Cosmoteer.Game.Gui.Developer.PartNetworks;

internal class SubnetworkOverlayRenderer : BaseOverlayRenderer
{
	private record struct SubnetNode(ComponentNode<Part, PartComponent> Node, SubnetNodeType NodeType);

	private enum SubnetNodeType
	{
		Member,
		Accessible,
		AccessibleBorder
	}

	private static readonly TextRenderer s_textRenderer = new TextRenderer("", IntRect.Zero, PerformanceMode.Dynamic)
	{
		Font = WidgetRules.Instance.ShadowFont,
		Color = WidgetRules.Instance.Label.TextRenderer.Color,
		OversizeMode = OversizeMode.Wrap,
		FontSize = 12,
		XmlFormatting = true,
		UseOrthographicTransforms = true
	};

	private readonly Dictionary<PartNode<Part, PartComponent>, List<SubnetNode>> _partSubnetNodes = new Dictionary<PartNode<Part, PartComponent>, List<SubnetNode>>();

	public PartSubnetwork<Part, PartComponent>? Subnetwork { get; set; }

	public SubnetworkOverlayRenderer(GameRoot game)
		: base(game)
	{
	}

	protected override void DrawOverlays()
	{
		if (Subnetwork == null)
		{
			return;
		}
		_partSubnetNodes.Clear();
		foreach (ComponentNode<Part, PartComponent> node in Subnetwork.MemberNodes)
		{
			_AddNode(node, SubnetNodeType.Member);
		}
		foreach (ComponentNode<Part, PartComponent> node2 in Subnetwork.AccessibleBorderNodes)
		{
			_AddNode(node2, SubnetNodeType.AccessibleBorder);
		}
		foreach (PartSubnetwork<Part, PartComponent> subnet in Subnetwork.AccessibleSubnetworks)
		{
			foreach (ComponentNode<Part, PartComponent> node3 in subnet.MemberNodes)
			{
				_AddNode(node3, SubnetNodeType.Accessible);
			}
		}
		using (App.Graphics.PushTransformMultiply(Subnetwork.SubnetworkHandler.ShipNetwork.Ship.WorldTransform))
		{
			foreach (var (partNode2, subnetNodes) in _partSubnetNodes)
			{
				DrawNodesInPart(partNode2, subnetNodes);
			}
		}
		void _AddNode(ComponentNode<Part, PartComponent> componentNode, SubnetNodeType type)
		{
			if (!_partSubnetNodes.TryGetValue(componentNode.ParentNode, out List<SubnetNode> nodeList))
			{
				_partSubnetNodes.Add(componentNode.ParentNode, nodeList = new List<SubnetNode>());
			}
			if (!nodeList.Any((SubnetNode i) => i.Node == componentNode))
			{
				nodeList.Add(new SubnetNode(componentNode, type));
			}
		}
	}

	private void DrawNodesInPart(PartNode<Part, PartComponent> partNode, List<SubnetNode> partSubnetNodes)
	{
		using IEnumerator<Rect> childRects = GetChildRectsTopDown(partNode.Part.Rect, partSubnetNodes.Count).GetEnumerator();
		for (int i = 0; i < partSubnetNodes.Count; i++)
		{
			SubnetNode node = partSubnetNodes[i];
			childRects.MoveNext();
			Rect childRect = childRects.Current;
			Color color = node.NodeType switch
			{
				SubnetNodeType.Member => Color.Green, 
				SubnetNodeType.Accessible => Color.Yellow, 
				SubnetNodeType.AccessibleBorder => Color.Orange, 
				_ => throw new InvalidEnumArgumentException("NodeType"), 
			};
			App.Graphics.SetToMaterial(null);
			App.Graphics.Draw<Quad>(new Quad(childRect, color));
			DrawTextForNode(node.Node, childRect, partNode.Part.Ship);
		}
	}

	private static IEnumerable<Rect> GetChildRectsTopDown(Rect container, int nodeCount)
	{
		Rect availableRect = container.Inflate(-0.1f);
		float totalMargin = (float)nodeCount * 0.1f;
		float childHeight = (availableRect.Height - totalMargin) / (float)nodeCount;
		float childOffset = childHeight + 0.1f;
		for (int i = 0; i < nodeCount; i++)
		{
			Vector2 position = new Vector2(availableRect.Location.X, availableRect.Location.Y + childOffset * (float)i);
			yield return new Rect(in position, new Vector2(availableRect.Width, childHeight));
		}
	}

	private static IEnumerable<Rect> GetChildRectsGrid(Rect container, int nodeCount)
	{
		Rect availableRect = container.Inflate(-0.1f);
		int gridSize = (int)Mathx.Ceiling(Mathx.Sqrt(nodeCount));
		float marginPerLine = (float)(gridSize - 1) * 0.1f;
		float childSize = (availableRect.Width - marginPerLine) / (float)gridSize;
		float childOffset = childSize + 0.1f;
		for (int i = 0; i < nodeCount; i++)
		{
			int column = i % gridSize;
			int row = i / gridSize;
			yield return new Rect(availableRect.Location + new Vector2((float)column * childOffset, (float)row * childOffset), new Vector2(childSize, childSize));
		}
	}

	private void DrawTextForNode(ComponentNode<Part, PartComponent> node, Rect nodeRect, Ship ship)
	{
		IntRect textRect = (IntRect)ILSpyHelper_AsRefReadOnly(Game.Sim.Viewport.TransformScreenShapeFromWorld(ship.TransformShapeToWorld(nodeRect)));
		if (textRect.Width >= 50 || textRect.Height >= 50)
		{
			textRect = textRect.Inflate(-5, 0);
			s_textRenderer.Text = node.Component.Rules.ID.ToString();
			s_textRenderer.Rect = textRect;
			s_textRenderer.BackgroundColor = new Color(0.1f, 0.1f, 0.1f, 0.75f);
			s_textRenderer.Draw();
		}
		static ref readonly T ILSpyHelper_AsRefReadOnly<T>(in T temp)
		{
			//ILSpy generated this function to help ensure overload resolution can pick the overload using 'in'
			return ref temp;
		}
	}
}
