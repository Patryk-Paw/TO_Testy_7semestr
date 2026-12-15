
using System.Collections;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.Tilemaps;

public class EnemyMovementTests
{
    private GameObject gridObject;
    private GameObject groundObject;
    private GameObject obstacleObject;

    private GameObject enemyObject;
    private GameObject tickManagerObject;

    private Tilemap groundTilemap;
    private Tilemap obstacleTilemap;
    private Tile testTile;

    private EnemyMovement enemyMovement;

    [UnitySetUp]
    public IEnumerator SetUp()
    {
        // =====================================================
        // TEST TILEMAP
        // =====================================================

        gridObject = new GameObject("Test Grid");
        gridObject.AddComponent<Grid>();

        groundObject = new GameObject(
            "Ground",
            typeof(Tilemap),
            typeof(TilemapRenderer)
        );

        groundObject.transform.SetParent(gridObject.transform);

        obstacleObject = new GameObject(
            "Obstacles",
            typeof(Tilemap),
            typeof(TilemapRenderer)
        );

        obstacleObject.transform.SetParent(gridObject.transform);

        groundTilemap = groundObject.GetComponent<Tilemap>();
        obstacleTilemap = obstacleObject.GetComponent<Tilemap>();

        testTile = ScriptableObject.CreateInstance<Tile>();

        for (int x = 0; x < 8; x++)
        {
            for (int y = 0; y < 8; y++)
            {
                groundTilemap.SetTile(
                    new Vector3Int(x, y, 0),
                    testTile
                );
            }
        }

        // =====================================================
        // TICK MANAGER
        // =====================================================

        tickManagerObject = new GameObject("Test Tick Manager");
        tickManagerObject.AddComponent<TickManager>();

        // =====================================================
        // ENEMY MOVEMENT
        // =====================================================

        enemyObject = new GameObject("Test Enemy");

        enemyMovement = enemyObject.AddComponent<EnemyMovement>();

        enemyMovement.Initialize(
            groundTilemap,
            obstacleTilemap,
            new Vector3Int(0, 0, 0)
        );

        // Skracamy czas animacji na potrzeby testu.
        SetPrivateField(
            enemyMovement,
            "movementDuration",
            0f
        );

        SetPrivateField(
            enemyMovement,
            "tickDelay",
            0f
        );

        yield return null;
    }

    [UnityTearDown]
    public IEnumerator TearDown()
    {
        if (enemyObject != null)
            Object.DestroyImmediate(enemyObject);

        if (tickManagerObject != null)
            Object.DestroyImmediate(tickManagerObject);

        if (gridObject != null)
            Object.DestroyImmediate(gridObject);

        if (testTile != null)
            Object.DestroyImmediate(testTile);

        yield return null;
    }

    // =========================================================
    // INITIALIZE
    // =========================================================

    [Test]
    public void Initialize_SetsCurrentCell()
    {
        Vector3Int expectedCell = new Vector3Int(3, 2, 0);

        enemyMovement.Initialize(
            groundTilemap,
            obstacleTilemap,
            expectedCell
        );

        Assert.IsTrue(enemyMovement.IsInitialized);

        Assert.AreEqual(
            expectedCell,
            enemyMovement.CurrentCell
        );
    }

    [Test]
    public void Initialize_SetsCorrectWorldPosition()
    {
        Vector3Int expectedCell = new Vector3Int(3, 2, 0);

        enemyMovement.Initialize(
            groundTilemap,
            obstacleTilemap,
            expectedCell
        );

        Vector3 expectedPosition =
            groundTilemap.GetCellCenterWorld(expectedCell);

        Assert.AreEqual(
            expectedPosition,
            enemyObject.transform.position
        );
    }

    // =========================================================
    // MOVE TOWARDS
    // =========================================================

    [UnityTest]
    public IEnumerator MoveTowards_MovesOneCellTowardsTarget()
    {
        Vector3Int startCell = new Vector3Int(0, 0, 0);
        Vector3Int targetCell = new Vector3Int(5, 0, 0);

        enemyMovement.Initialize(
            groundTilemap,
            obstacleTilemap,
            startCell
        );

        enemyMovement.MoveTowards(targetCell);

        // Czekamy na zakoñczenie coroutine ruchu.
        yield return new WaitForSeconds(0.1f);

        Assert.AreEqual(
            1,
            Mathf.Abs(enemyMovement.CurrentCell.x - startCell.x) +
            Mathf.Abs(enemyMovement.CurrentCell.y - startCell.y)
        );

        int remainingDistance =
            Mathf.Abs(enemyMovement.CurrentCell.x - targetCell.x) +
            Mathf.Abs(enemyMovement.CurrentCell.y - targetCell.y);

        Assert.AreEqual(4, remainingDistance);

        Assert.AreNotEqual(
            targetCell,
            enemyMovement.CurrentCell
        );
    }

    [Test]
    public void MoveTowards_DoesNotMoveWhenTargetIsCurrentCell()
    {
        Vector3Int currentCell = enemyMovement.CurrentCell;

        enemyMovement.MoveTowards(currentCell);

        Assert.AreEqual(
            currentCell,
            enemyMovement.CurrentCell
        );
    }

    [Test]
    public void MoveTowards_DoesNotMoveWhenAlreadyMoving()
    {
        Vector3Int initialCell = enemyMovement.CurrentCell;

        SetPrivateField(
            enemyMovement,
            "isMoving",
            true
        );

        enemyMovement.MoveTowards(
            new Vector3Int(5, 0, 0)
        );

        Assert.AreEqual(
            initialCell,
            enemyMovement.CurrentCell
        );
    }

    [Test]
    public void MoveTowards_DoesNotMoveWhenNotInitialized()
    {
        Object.DestroyImmediate(enemyObject);

        enemyObject = new GameObject("Uninitialized Enemy");

        enemyMovement = enemyObject.AddComponent<EnemyMovement>();

        Assert.IsFalse(enemyMovement.IsInitialized);

        enemyMovement.MoveTowards(
            new Vector3Int(5, 0, 0)
        );

        Assert.IsFalse(enemyMovement.IsInitialized);
    }

    [Test]
    public void MoveTowards_DoesNotMoveWithoutTickManager()
    {
        Object.DestroyImmediate(tickManagerObject);
        tickManagerObject = null;

        Vector3Int initialCell = enemyMovement.CurrentCell;

        enemyMovement.MoveTowards(
            new Vector3Int(5, 0, 0)
        );

        Assert.AreEqual(
            initialCell,
            enemyMovement.CurrentCell
        );
    }

    // =========================================================
    // HELPERS
    // =========================================================

    private static void SetPrivateField(
        object target,
        string fieldName,
        object value)
    {
        FieldInfo field = FindField(target, fieldName);

        Assert.IsNotNull(
            field,
            $"Nie znaleziono pola '{fieldName}' w {target.GetType().Name}."
        );

        field.SetValue(target, value);
    }

    private static FieldInfo FindField(
        object target,
        string fieldName)
    {
        System.Type type = target.GetType();

        while (type != null)
        {
            FieldInfo field = type.GetField(
                fieldName,
                BindingFlags.Instance |
                BindingFlags.Public |
                BindingFlags.NonPublic |
                BindingFlags.DeclaredOnly
            );

            if (field != null)
                return field;

            type = type.BaseType;
        }

        return null;
    }
}
