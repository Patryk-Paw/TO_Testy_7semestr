
using System.Collections;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.Tilemaps;

public class EnemyCombatTests
{
    private GameObject gridObject;
    private GameObject groundObject;
    private GameObject obstacleObject;

    private GameObject playerObject;
    private GameObject enemyObject;
    private GameObject tickManagerObject;

    private Tilemap groundTilemap;
    private Tilemap obstacleTilemap;
    private Tile testTile;

    private EnemyData enemyData;

    private EnemyController enemyController;
    private EnemyMovement enemyMovement;
    private EnemyCombat enemyCombat;

    private PlayerHealth playerHealth;
    private MovementController playerMovement;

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
        // PLAYER
        // =====================================================

        playerObject = new GameObject("Test Player");
        playerObject.SetActive(false);

        playerHealth = playerObject.AddComponent<PlayerHealth>();
        playerMovement = playerObject.AddComponent<MovementController>();

        SetPrivateField(
            playerMovement,
            "groundTilemap",
            groundTilemap
        );

        SetPrivateField(
            playerMovement,
            "obstacleTilemap",
            obstacleTilemap
        );

        playerObject.SetActive(true);

        // =====================================================
        // ENEMY DATA
        // =====================================================

        enemyData = ScriptableObject.CreateInstance<EnemyData>();

        enemyData.enemyName = "Test Enemy";
        enemyData.maxHP = 100;
        enemyData.damage = 10;
        enemyData.defense = 0;

        SetEnumField(enemyData, "combatType", "Melee");

        // =====================================================
        // ENEMY
        // =====================================================

        enemyObject = new GameObject("Test Enemy");
        enemyObject.SetActive(false);

        enemyController = enemyObject.AddComponent<EnemyController>();
        enemyMovement = enemyObject.AddComponent<EnemyMovement>();
        enemyCombat = enemyObject.AddComponent<EnemyCombat>();

        SetPrivateField(
            enemyController,
            "enemyData",
            enemyData
        );

        enemyObject.SetActive(true);

        enemyMovement.Initialize(
            groundTilemap,
            obstacleTilemap,
            new Vector3Int(1, 0, 0)
        );

        enemyCombat.Initialize(playerObject.transform);

        // Czekamy na Start MovementController gracza.
        yield return null;
    }

    [UnityTearDown]
    public IEnumerator TearDown()
    {
        if (enemyObject != null)
            Object.DestroyImmediate(enemyObject);

        if (playerObject != null)
            Object.DestroyImmediate(playerObject);

        if (tickManagerObject != null)
            Object.DestroyImmediate(tickManagerObject);

        if (gridObject != null)
            Object.DestroyImmediate(gridObject);

        if (testTile != null)
            Object.DestroyImmediate(testTile);

        if (enemyData != null)
            Object.DestroyImmediate(enemyData);

        yield return null;
    }

    // =========================================================
    // ATTACK RANGE
    // =========================================================

    [Test]
    public void GetAttackRange_ReturnsMeleeRange()
    {
        SetEnumField(enemyData, "combatType", "Melee");

        Assert.AreEqual(
            1,
            enemyCombat.GetAttackRange()
        );
    }

    [Test]
    public void GetAttackRange_ReturnsRangedRange()
    {
        SetEnumField(enemyData, "combatType", "Ranged");

        Assert.AreEqual(
            4,
            enemyCombat.GetAttackRange()
        );
    }

    // =========================================================
    // DISTANCE
    // =========================================================

    [Test]
    public void GetDistanceToPlayer_ReturnsManhattanDistance()
    {
        enemyMovement.Initialize(
            groundTilemap,
            obstacleTilemap,
            new Vector3Int(3, 2, 0)
        );

        SetPlayerCell(new Vector3Int(0, 0, 0));

        Assert.AreEqual(
            5,
            enemyCombat.GetDistanceToPlayer()
        );
    }

    // =========================================================
    // CAN ATTACK
    // =========================================================

    [Test]
    public void CanAttackPlayer_ReturnsTrueWhenInRange()
    {
        SetEnumField(enemyData, "combatType", "Melee");

        enemyMovement.Initialize(
            groundTilemap,
            obstacleTilemap,
            new Vector3Int(1, 0, 0)
        );

        SetPlayerCell(new Vector3Int(0, 0, 0));

        Assert.IsTrue(enemyCombat.CanAttackPlayer());
    }

    [Test]
    public void CanAttackPlayer_ReturnsFalseWhenOutOfRange()
    {
        SetEnumField(enemyData, "combatType", "Melee");

        enemyMovement.Initialize(
            groundTilemap,
            obstacleTilemap,
            new Vector3Int(5, 0, 0)
        );

        SetPlayerCell(new Vector3Int(0, 0, 0));

        Assert.IsFalse(enemyCombat.CanAttackPlayer());
    }

    [Test]
    public void CanAttackPlayer_ReturnsFalseWhenPlayerIsDead()
    {
        playerHealth.TakeDamage(1000);

        Assert.IsFalse(playerHealth.IsAlive);
        Assert.IsFalse(enemyCombat.CanAttackPlayer());
    }

    // =========================================================
    // ATTACK PLAYER
    // =========================================================

    [Test]
    public void AttackPlayer_DealsCorrectDamage()
    {
        int initialHP = playerHealth.CurrentHP;

        enemyCombat.AttackPlayer();

        Assert.AreEqual(
            initialHP - enemyData.damage,
            playerHealth.CurrentHP
        );
    }

    [Test]
    public void AttackPlayer_MeleeRequestsMovementStop()
    {
        SetEnumField(enemyData, "combatType", "Melee");

        // Symulujemy trwaj¹cy ruch gracza.
        SetPrivateField(playerMovement, "isMoving", true);

        enemyCombat.AttackPlayer();

        bool stopRequested =
            GetPrivateField<bool>(
                playerMovement,
                "stopRequested"
            );

        Assert.IsTrue(stopRequested);
    }

    // =========================================================
    // OPPORTUNITY ATTACK
    // =========================================================

    [Test]
    public void TryOpportunityAttack_ReturnsFalseForRangedEnemy()
    {
        SetEnumField(enemyData, "combatType", "Ranged");

        bool result = enemyCombat.TryOpportunityAttack(
            new Vector3Int(2, 0, 0),
            new Vector3Int(3, 0, 0)
        );

        Assert.IsFalse(result);
    }

    [Test]
    public void TryOpportunityAttack_ReturnsFalseWhenPlayerDoesNotLeaveMeleeRange()
    {
        SetEnumField(enemyData, "combatType", "Melee");

        SetPrivateField(
            enemyCombat,
            "opportunityAttackChance",
            1f
        );

        // Enemy stoi na (1,0).
        // Obie pozycje gracza s¹ w zasiêgu melee.
        bool result = enemyCombat.TryOpportunityAttack(
            new Vector3Int(2, 0, 0),
            new Vector3Int(1, 1, 0)
        );

        Assert.IsFalse(result);
    }

    [Test]
    public void TryOpportunityAttack_DealsCorrectDamage()
    {
        SetEnumField(enemyData, "combatType", "Melee");

        SetPrivateField(
            enemyCombat,
            "opportunityAttackChance",
            1f
        );

        SetPrivateField(
            enemyCombat,
            "opportunityAttackDamageMultiplier",
            0.5f
        );

        int initialHP = playerHealth.CurrentHP;

        bool result = enemyCombat.TryOpportunityAttack(
            new Vector3Int(2, 0, 0),
            new Vector3Int(3, 0, 0)
        );

        int expectedDamage = Mathf.CeilToInt(
            enemyData.damage * 0.5f
        );

        Assert.IsTrue(result);

        Assert.AreEqual(
            initialHP - expectedDamage,
            playerHealth.CurrentHP
        );
    }

    // =========================================================
    // HELPERS
    // =========================================================

    private void SetPlayerCell(Vector3Int cell)
    {
        // CurrentCell jest w³aœciwoœci¹ tylko do odczytu.
        // W teœcie ustawiamy jej prywatne pole.
        SetPrivateField(
            playerMovement,
            "currentCell",
            cell
        );
    }

    private static void SetEnumField(
        object target,
        string fieldName,
        string enumValue)
    {
        FieldInfo field = FindField(target, fieldName);

        Assert.IsNotNull(
            field,
            $"Nie znaleziono pola '{fieldName}'."
        );

        object value = System.Enum.Parse(
            field.FieldType,
            enumValue
        );

        field.SetValue(target, value);
    }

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

    private static T GetPrivateField<T>(
        object target,
        string fieldName)
    {
        FieldInfo field = FindField(target, fieldName);

        Assert.IsNotNull(
            field,
            $"Nie znaleziono pola '{fieldName}' w {target.GetType().Name}."
        );

        return (T)field.GetValue(target);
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
