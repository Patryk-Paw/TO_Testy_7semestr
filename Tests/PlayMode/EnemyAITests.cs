using System.Collections;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

public class EnemyAITests
{
    private GameObject enemyObject;
    private GameObject playerObject;

    private EnemyData enemyData;

    private EnemyController enemyController;
    private EnemyMovement enemyMovement;
    private EnemyCombat enemyCombat;
    private EnemyAI enemyAI;

    private PlayerHealth playerHealth;
    private MovementController playerMovement;

    [SetUp]
    public void SetUp()
    {
        // =====================================================
        // ENEMY DATA
        // =====================================================

        enemyData = ScriptableObject.CreateInstance<EnemyData>();

        enemyData.enemyName = "Test Enemy";
        enemyData.maxHP = 100;
        enemyData.damage = 10;
        enemyData.defense = 0;

        // =====================================================
        // ENEMY OBJECT
        // =====================================================

        enemyObject = new GameObject("Test Enemy");

        // Najpierw nieaktywna instancja.
        // Awake nie zostanie jeszcze wywo³ane.
        enemyObject.SetActive(false);

        enemyController = enemyObject.AddComponent<EnemyController>();
        enemyMovement = enemyObject.AddComponent<EnemyMovement>();
        enemyCombat = enemyObject.AddComponent<EnemyCombat>();
        enemyAI = enemyObject.AddComponent<EnemyAI>();

        // Przypisujemy EnemyData PRZED aktywacj¹ obiektu.
        SetPrivateField(
            enemyController,
            "enemyData",
            enemyData
        );

        // Dopiero teraz wywo³a siê Awake.
        enemyObject.SetActive(true);

        // =====================================================
        // PLAYER OBJECT
        // =====================================================

        playerObject = new GameObject("Test Player");

        playerObject.SetActive(false);

        playerHealth = playerObject.AddComponent<PlayerHealth>();
        playerMovement = playerObject.AddComponent<MovementController>();

        playerObject.SetActive(true);
    }

    [TearDown]
    public void TearDown()
    {
        if (enemyObject != null)
            Object.DestroyImmediate(enemyObject);

        if (playerObject != null)
            Object.DestroyImmediate(playerObject);

        if (enemyData != null)
            Object.DestroyImmediate(enemyData);
    }

    // =========================================================
    // INITIALIZE TESTS
    // =========================================================

    [Test]
    public void Initialize_FindsMovementControllerOnPlayer()
    {
        enemyAI.Initialize(playerObject.transform);

        MovementController result =
            GetPrivateField<MovementController>(
                enemyAI,
                "playerMovement"
            );

        Assert.AreSame(playerMovement, result);
    }

    [Test]
    public void Initialize_FindsMovementControllerInParent()
    {
        GameObject playerChild = new GameObject("Player Child");

        playerChild.transform.SetParent(playerObject.transform);

        enemyAI.Initialize(playerChild.transform);

        MovementController result =
            GetPrivateField<MovementController>(
                enemyAI,
                "playerMovement"
            );

        Assert.AreSame(playerMovement, result);

        Object.DestroyImmediate(playerChild);
    }

    [Test]
    public void Initialize_FindsMovementControllerInChildren()
    {
        GameObject playerParent = new GameObject("Player Parent");

        GameObject playerChild = new GameObject("Player Child");

        playerChild.transform.SetParent(playerParent.transform);

        MovementController childMovement =
            playerChild.AddComponent<MovementController>();

        enemyAI.Initialize(playerParent.transform);

        MovementController result =
            GetPrivateField<MovementController>(
                enemyAI,
                "playerMovement"
            );

        Assert.AreSame(childMovement, result);

        Object.DestroyImmediate(playerParent);
    }

    // =========================================================
    // TAKE TURN TESTS
    // =========================================================

    [Test]
    public void TakeTurn_DeadEnemyDoesNotAct()
    {
        enemyController.TakeDamage(1000);

        Assert.IsFalse(enemyController.IsAlive);

        Assert.DoesNotThrow(() =>
        {
            enemyAI.TakeTurn();
        });
    }

    [Test]
    public void TakeTurn_UninitializedMovementDoesNotAct()
    {
        enemyAI.Initialize(playerObject.transform);

        Assert.IsFalse(enemyMovement.IsInitialized);

        Assert.DoesNotThrow(() =>
        {
            enemyAI.TakeTurn();
        });

        Assert.IsFalse(enemyMovement.IsInitialized);
    }

    [Test]
    public void TakeTurn_DeadPlayerDoesNotAct()
    {
        enemyAI.Initialize(playerObject.transform);

        playerHealth.TakeDamage(1000);

        Assert.IsFalse(playerHealth.IsAlive);

        Assert.DoesNotThrow(() =>
        {
            enemyAI.TakeTurn();
        });
    }

    // =========================================================
    // HELPERS
    // =========================================================

    private static void SetPrivateField(
        object target,
        string fieldName,
        object value)
    {
        FieldInfo field = target.GetType().GetField(
            fieldName,
            BindingFlags.Instance | BindingFlags.NonPublic
        );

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
        FieldInfo field = target.GetType().GetField(
            fieldName,
            BindingFlags.Instance | BindingFlags.NonPublic
        );

        Assert.IsNotNull(
            field,
            $"Nie znaleziono pola '{fieldName}' w {target.GetType().Name}."
        );

        return (T)field.GetValue(target);
    }
}
