
using NUnit.Framework;
using UnityEngine;

public class MapGraphTests
{
    private MapConfig config;
    private GraphGenerator generator;
    private Random.State previousRandomState;

    [SetUp]
    public void SetUp()
    {
        previousRandomState = Random.state;
        Random.InitState(12345);

        config = ScriptableObject.CreateInstance<MapConfig>();

        config.numOfStartingNodes = 3;
        config.numOfPreBossNodes = 10;
        config.maxIncomingConnections = 3;

        generator = new GraphGenerator(config);
        generator.Generate();
    }

    [TearDown]
    public void TearDown()
    {
        Random.state = previousRandomState;

        if (config != null)
            Object.DestroyImmediate(config);
    }

    [Test]
    public void Generate_CreatesStartAndBossNodes()
    {
        Assert.IsNotNull(generator.StartNode);
        Assert.IsNotNull(generator.BossNode);

        Assert.AreEqual(MapNodeType.Start, generator.StartNode.Type);
        Assert.AreEqual(MapNodeType.Boss, generator.BossNode.Type);
    }

    [Test]
    public void Generate_CreatesConfiguredNumberOfLanes()
    {
        Assert.AreEqual(config.numOfStartingNodes, generator.Lanes.Count);

        foreach (var lane in generator.Lanes)
        {
            Assert.AreEqual(config.numOfPreBossNodes, lane.Count);
        }
    }

    [Test]
    public void Generate_CreatesCorrectNumberOfNodes()
    {
        int expectedCount =
            2 + config.numOfStartingNodes * config.numOfPreBossNodes;

        Assert.AreEqual(expectedCount, generator.AllNodes.Count);
    }

    [Test]
    public void Generate_EveryConnectionIsBidirectional()
    {
        foreach (MapNode node in generator.AllNodes)
        {
            foreach (MapNode outgoing in node.OutgoingNodes)
            {
                Assert.IsTrue(
                    outgoing.IncomingNodes.Contains(node),
                    $"Brak Incoming dla po³¹czenia {node.Id} -> {outgoing.Id}"
                );
            }

            foreach (MapNode incoming in node.IncomingNodes)
            {
                Assert.IsTrue(
                    incoming.OutgoingNodes.Contains(node),
                    $"Brak Outgoing dla po³¹czenia {incoming.Id} -> {node.Id}"
                );
            }
        }
    }

    [Test]
    public void Generate_NonBossNodesDoNotExceedIncomingLimit()
    {
        foreach (MapNode node in generator.AllNodes)
        {
            if (node.Type == MapNodeType.Boss)
                continue;

            Assert.LessOrEqual(
                node.IncomingCount,
                config.maxIncomingConnections,
                $"Node {node.Id} przekracza limit Incoming."
            );
        }
    }

    [Test]
    public void Generate_AllConnectionsLeadToNextLevel()
    {
        foreach (MapNode node in generator.AllNodes)
        {
            foreach (MapNode outgoing in node.OutgoingNodes)
            {
                Assert.AreEqual(
                    node.Level + 1,
                    outgoing.Level,
                    $"Nieprawid³owe po³¹czenie: {node.Id} -> {outgoing.Id}"
                );
            }
        }
    }
}
