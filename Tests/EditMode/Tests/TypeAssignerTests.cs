
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

public class TypeAssignerTests
{
    private MapConfig config;
    private TypeAssigner assigner;
    private Random.State previousRandomState;

    [SetUp]
    public void SetUp()
    {
        previousRandomState = Random.state;
        Random.InitState(12345);

        config = ScriptableObject.CreateInstance<MapConfig>();
        assigner = new TypeAssigner(config);
    }

    [TearDown]
    public void TearDown()
    {
        Random.state = previousRandomState;

        if (config != null)
            Object.DestroyImmediate(config);
    }

    [Test]
    public void AssignNodeTypes_PreservesStartAndBoss()
    {
        MapNode start = new MapNode(
            0, -1, Vector2.zero);

        MapNode boss = new MapNode(
            1, 10, Vector2.zero);

        List<MapNode> nodes = new List<MapNode>
        {
            start, boss
        };

        assigner.AssignNodeTypes(nodes, start, boss);

        Assert.AreEqual(MapNodeType.Start, start.Type);
        Assert.AreEqual(MapNodeType.Boss, boss.Type);
    }

    [Test]
    public void AssignNodeTypes_AssignsCombatWhenChanceIsOne()
    {
        config.combatChance = 1f;
        config.eventChance = 0f;
        config.restChance = 0f;

        MapNode node = new MapNode(0, 0, Vector2.zero);

        assigner.AssignNodeTypes(
            new List<MapNode> { node }, null, null);

        Assert.AreEqual(MapNodeType.Combat, node.Type);
    }

    [Test]
    public void AssignNodeTypes_AssignsEventWhenChanceIsOne()
    {
        config.combatChance = 0f;
        config.eventChance = 1f;
        config.restChance = 0f;

        MapNode node = new MapNode(0, 0, Vector2.zero);

        assigner.AssignNodeTypes(
            new List<MapNode> { node }, null, null);

        Assert.AreEqual(MapNodeType.Event, node.Type);
    }

    [Test]
    public void AssignNodeTypes_AssignsRestWhenChanceIsOne()
    {
        config.combatChance = 0f;
        config.eventChance = 0f;
        config.restChance = 1f;

        MapNode node = new MapNode(0, 0, Vector2.zero);

        assigner.AssignNodeTypes(
            new List<MapNode> { node }, null, null);

        Assert.AreEqual(MapNodeType.Rest, node.Type);
    }

    [Test]
    public void AssignNodeTypes_AssignsEliteForRemainingProbability()
    {
        config.combatChance = 0f;
        config.eventChance = 0f;
        config.restChance = 0f;

        MapNode node = new MapNode(0, 0, Vector2.zero);

        assigner.AssignNodeTypes(
            new List<MapNode> { node }, null, null);

        Assert.AreEqual(MapNodeType.Elite, node.Type);
    }

    [Test]
    public void AssignNodeTypes_NullListDoesNotThrow()
    {
        Assert.DoesNotThrow(() =>
            assigner.AssignNodeTypes(null, null, null));
    }

    [Test]
    public void AssignNodeTypes_NullConfigDoesNotThrow()
    {
        TypeAssigner nullConfigAssigner =
            new TypeAssigner(null);

        MapNode node = new MapNode(0, 0, Vector2.zero);

        Assert.DoesNotThrow(() =>
            nullConfigAssigner.AssignNodeTypes(
                new List<MapNode> { node }, null, null));
    }

    [Test]
    public void AssignNodeTypes_SkipsNullNodes()
    {
        MapNode node = new MapNode(0, 0, Vector2.zero);

        List<MapNode> nodes = new List<MapNode>
        {
            null,
            node
        };

        config.combatChance = 1f;

        Assert.DoesNotThrow(() =>
            assigner.AssignNodeTypes(nodes, null, null));

        Assert.AreEqual(MapNodeType.Combat, node.Type);
    }
}
