
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

public class NodeMergerTests
{
    private MapConfig config;
    private NodeMerger merger;
    private Random.State previousRandomState;

    [SetUp]
    public void SetUp()
    {
        previousRandomState = Random.state;
        Random.InitState(12345);

        config = ScriptableObject.CreateInstance<MapConfig>();

        config.sharedNodeChance2Incoming = 1f;
        config.sharedNodeChance3Incoming = 1f;
        config.maxIncomingConnections = 3;

        merger = new NodeMerger(config);
    }

    [TearDown]
    public void TearDown()
    {
        Random.state = previousRandomState;

        if (config != null)
            Object.DestroyImmediate(config);
    }

    private void Connect(MapNode from, MapNode to)
    {
        from.AddOutgoingNode(to);
        to.AddIncomingNode(from);
    }

    [Test]
    public void CreateSharedNodes_RemovesPrivateNode()
    {
        MapNode a = new MapNode(0, 0, Vector2.zero);
        MapNode b = new MapNode(1, 0, Vector2.zero);

        MapNode privateNode = new MapNode(2, 1, Vector2.zero);
        MapNode sharedNode = new MapNode(3, 1, Vector2.zero);

        Connect(a, privateNode);
        Connect(a, sharedNode);
        Connect(b, sharedNode);

        List<MapNode> nodes = new List<MapNode>
        {
            a, b, privateNode, sharedNode
        };

        merger.CreateSharedNodes(nodes);

        Assert.IsFalse(nodes.Contains(privateNode));
        Assert.IsTrue(nodes.Contains(sharedNode));
    }

    [Test]
    public void CreateSharedNodes_RedirectsOutgoingConnections()
    {
        MapNode a = new MapNode(0, 0, Vector2.zero);
        MapNode b = new MapNode(1, 0, Vector2.zero);

        MapNode privateNode = new MapNode(2, 1, Vector2.zero);
        MapNode sharedNode = new MapNode(3, 1, Vector2.zero);
        MapNode outgoingNode = new MapNode(4, 2, Vector2.zero);

        Connect(a, privateNode);
        Connect(a, sharedNode);
        Connect(b, sharedNode);
        Connect(privateNode, outgoingNode);

        List<MapNode> nodes = new List<MapNode>
        {
            a, b, privateNode, sharedNode, outgoingNode
        };

        merger.CreateSharedNodes(nodes);

        Assert.IsTrue(sharedNode.OutgoingNodes.Contains(outgoingNode));
        Assert.IsTrue(outgoingNode.IncomingNodes.Contains(sharedNode));

        Assert.IsFalse(privateNode.OutgoingNodes.Contains(outgoingNode));
        Assert.IsFalse(outgoingNode.IncomingNodes.Contains(privateNode));
    }

    [Test]
    public void CreateSharedNodes_ClearsRemovedNodeConnections()
    {
        MapNode a = new MapNode(0, 0, Vector2.zero);
        MapNode b = new MapNode(1, 0, Vector2.zero);

        MapNode privateNode = new MapNode(2, 1, Vector2.zero);
        MapNode sharedNode = new MapNode(3, 1, Vector2.zero);

        Connect(a, privateNode);
        Connect(a, sharedNode);
        Connect(b, sharedNode);

        List<MapNode> nodes = new List<MapNode>
        {
            a, b, privateNode, sharedNode
        };

        merger.CreateSharedNodes(nodes);

        Assert.AreEqual(0, privateNode.IncomingCount);
        Assert.AreEqual(0, privateNode.OutgoingCount);
    }

    [Test]
    public void CreateSharedNodes_DoesNotMergeStartOrBoss()
    {
        MapNode a = new MapNode(0, 0, Vector2.zero);
        MapNode b = new MapNode(1, 0, Vector2.zero);

        MapNode start = new MapNode(
            2, 1, Vector2.zero, MapNodeType.Start);

        MapNode boss = new MapNode(
            3, 1, Vector2.zero, MapNodeType.Boss);

        Connect(a, start);
        Connect(b, start);

        Connect(a, boss);
        Connect(b, boss);

        List<MapNode> nodes = new List<MapNode>
        {
            a, b, start, boss
        };

        merger.CreateSharedNodes(nodes);

        Assert.IsTrue(nodes.Contains(start));
        Assert.IsTrue(nodes.Contains(boss));
    }

    [Test]
    public void CreateSharedNodes_NullListDoesNotThrow()
    {
        Assert.DoesNotThrow(() =>
            merger.CreateSharedNodes(null));
    }
}
