using System.Collections.Generic;
using UnityEngine;

public class ChestSpawner : MonoBehaviour
{
    [System.Serializable]
    private struct RangeByLevel
    {
        public DungeonLevelSO dungeonLevel;
        [Range(0, 100)] public int min;
        [Range(0, 100)] public int max;
    }

    #region Header CHEST PREFAB
    [Space(10)]
    [Header("CHEST PREFAB")]
    [Tooltip("Populate with the chest prefab")]
    [SerializeField] private GameObject chestPrefab;
    #endregion

    #region Header CHEST SPAWN CHANCE
    [Space(10)]
    [Header("CHEST SPAWN CHANCE")]
    [Tooltip("The minimum probability for spawning a chest")]
    [SerializeField, Range(0, 100)] private int chestSpawnChanceMin;
    [Tooltip("The maximum probability for spawning a chest")]
    [SerializeField, Range(0, 100)] private int chestSpawnChanceMax;
    [Tooltip("You can override the chest spawn chance by dungeon level")]
    [SerializeField] private List<RangeByLevel> chestSpawnChanceByLevelList;
    #endregion

    #region Header CHEST SPAWN DETAILS
    [Space(10)]
    [Header("CHEST SPAWN DETAILS")]
    [SerializeField] private ChestSpawnEvent chestSpawnEvent;
    [SerializeField] private ChestSpawnPosition chestSpawnPosition;
    [Tooltip("The minimum number of items to spawn (max 1 of each type: ammo, health, weapon)")]
    [SerializeField, Range(0, 3)] private int numberOfItemsToSpawnMin;
    [Tooltip("The maximum number of items to spawn (max 1 of each type: ammo, health, weapon)")]
    [SerializeField, Range(0, 3)] private int numberOfItemsToSpawnMax;
    #endregion

    #region Header CHEST CONTENT DETAILS
    [Space(10)]
    [Header("CHEST CONTENT DETAILS")]
    [Tooltip("The weapons to spawn for each dungeon level and their spawn ratios")]
    [SerializeField] private List<SpawnableObjectsByLevel<WeaponDetailsSO>> weaponSpawnByLevelList;
    [Tooltip("The range of health to spawn for each level")]
    [SerializeField] private List<RangeByLevel> healthSpawnByLevelList;
    [Tooltip("The range of ammo to spawn for each level")]
    [SerializeField] private List<RangeByLevel> ammoSpawnByLevelList;
    #endregion

    private bool chestSpawned = false;
    private Room chestRoom;

    private void OnEnable()
    {
        StaticEventHandler.OnRoomChanged += StaticEventHandler_OnRoomChanged;
        StaticEventHandler.OnRoomEnemiesDefeated += StaticEventHandler_OnRoomEnemiesDefeated;
    }

    private void OnDisable()
    {
        StaticEventHandler.OnRoomChanged -= StaticEventHandler_OnRoomChanged;
        StaticEventHandler.OnRoomEnemiesDefeated -= StaticEventHandler_OnRoomEnemiesDefeated;
    }

    /// <summary>
    /// Handle room changed event.
    /// </summary>
    private void StaticEventHandler_OnRoomChanged(RoomChangedEventArgs roomChangedEventArgs)
    {
        if (chestRoom == null)
            chestRoom = GetComponentInParent<InstantiatedRoom>().room;

        if (!chestSpawned &&
            chestSpawnEvent == ChestSpawnEvent.onRoomEntry &&
            chestRoom == roomChangedEventArgs.room)
        {
            SpawnChest();
        }
    }

    /// <summary>
    /// Handle room enemies defeated event.
    /// </summary>
    private void StaticEventHandler_OnRoomEnemiesDefeated(RoomEnemiesDefeatedArgs roomEnemiesDefeatedArgs)
    {
        if (chestRoom == null)
            chestRoom = GetComponentInParent<InstantiatedRoom>().room;

        if (!chestSpawned &&
            chestSpawnEvent == ChestSpawnEvent.onEnemiesDefeated &&
            chestRoom == roomEnemiesDefeatedArgs.room)
        {
            SpawnChest();
        }
    }

    /// <summary>
    /// Spawn the chest prefab.
    /// </summary>
    private void SpawnChest()
    {
        chestSpawned = true;

        if (!RandomSpawnChest()) return;

        GetItemsToSpawn(out int ammoNum, out int healthNum, out int weaponNum);

        GameObject chestGameObject = Instantiate(chestPrefab, transform);

        // Determine position
        if (chestSpawnPosition == ChestSpawnPosition.atSpawnerPosition)
        {
            chestGameObject.transform.position = transform.position;
        }
        else if (chestSpawnPosition == ChestSpawnPosition.atPlayerPosition)
        {
            Vector3 spawnPosition = HelperUtilities.GetSpawnPositionNearestToPlayer(
                GameManager.Instance.GetPlayer().transform.position
            );

            Vector3 variation = new(
                Random.Range(-0.5f, 0.5f),
                Random.Range(-0.5f, 0.5f),
                0f
            );

            chestGameObject.transform.position = spawnPosition + variation;
        }

        Chest chest = chestGameObject.GetComponent<Chest>();

        bool useMaterialize = chestSpawnEvent != ChestSpawnEvent.onRoomEntry;

        chest.Initialize(
            useMaterialize,
            GetHealthPercentToSpawn(healthNum),
            GetWeaponDetailsToSpawn(weaponNum),
            GetAmmoPercentToSpawn(ammoNum)
        );
    }

    /// <summary>
    /// Determines if a chest should spawn based on chance.
    /// </summary>
    private bool RandomSpawnChest()
    {
        int chancePercent = Random.Range(chestSpawnChanceMin, chestSpawnChanceMax + 1);

        foreach (RangeByLevel rangeByLevel in chestSpawnChanceByLevelList)
        {
            if (rangeByLevel.dungeonLevel == GameManager.Instance.GetCurrentDungeonLevel())
            {
                chancePercent = Random.Range(rangeByLevel.min, rangeByLevel.max + 1);
                break;
            }
        }

        int randomPercent = Random.Range(1, 101);
        return randomPercent <= chancePercent;
    }

    /// <summary>
    /// Determine the number of items to spawn (max 1 per type).
    /// </summary>
    private void GetItemsToSpawn(out int ammo, out int health, out int weapons)
    {
        ammo = health = weapons = 0;

        int numberOfItemsToSpawn = Random.Range(numberOfItemsToSpawnMin, numberOfItemsToSpawnMax + 1);
        int choice = Random.Range(0, 3);

        if (numberOfItemsToSpawn == 1)
        {
            if (choice == 0) weapons++;
            else if (choice == 1) ammo++;
            else health++;
            return;
        }

        if (numberOfItemsToSpawn == 2)
        {
            if (choice == 0) { weapons++; ammo++; }
            else if (choice == 1) { ammo++; health++; }
            else { health++; weapons++; }
            return;
        }

        if (numberOfItemsToSpawn >= 3)
        {
            weapons++; ammo++; health++;
        }
    }

    private int GetAmmoPercentToSpawn(int ammoNumber)
    {
        if (ammoNumber == 0) return 0;

        foreach (RangeByLevel range in ammoSpawnByLevelList)
        {
            if (range.dungeonLevel == GameManager.Instance.GetCurrentDungeonLevel())
                return Random.Range(range.min, range.max);
        }

        return 0;
    }

    private int GetHealthPercentToSpawn(int healthNumber)
    {
        if (healthNumber == 0) return 0;

        foreach (RangeByLevel range in healthSpawnByLevelList)
        {
            if (range.dungeonLevel == GameManager.Instance.GetCurrentDungeonLevel())
                return Random.Range(range.min, range.max);
        }

        return 0;
    }

    private WeaponDetailsSO GetWeaponDetailsToSpawn(int weaponNumber)
    {
        if (weaponNumber == 0) return null;

        RandomSpawnableObject<WeaponDetailsSO> weaponRandom =
            new RandomSpawnableObject<WeaponDetailsSO>(weaponSpawnByLevelList);

        return weaponRandom.GetItem();
    }

#if UNITY_EDITOR
    private void OnValidate()
    {
        HelperUtilities.ValidateCheckNullValue(this, nameof(chestPrefab), chestPrefab);
        HelperUtilities.ValidateCheckPositiveRange(this, nameof(chestSpawnChanceMin), chestSpawnChanceMin,
            nameof(chestSpawnChanceMax), chestSpawnChanceMax, true);

        if (chestSpawnChanceByLevelList != null && chestSpawnChanceByLevelList.Count > 0)
        {
            HelperUtilities.ValidateCheckEnumerableValues(this, nameof(chestSpawnChanceByLevelList), chestSpawnChanceByLevelList);

            foreach (RangeByLevel range in chestSpawnChanceByLevelList)
            {
                HelperUtilities.ValidateCheckNullValue(this, nameof(range.dungeonLevel), range.dungeonLevel);
                HelperUtilities.ValidateCheckPositiveRange(this, nameof(range.min), range.min,
                    nameof(range.max), range.max, true);
            }
        }

        HelperUtilities.ValidateCheckPositiveRange(this, nameof(numberOfItemsToSpawnMin), numberOfItemsToSpawnMin,
            nameof(numberOfItemsToSpawnMax), numberOfItemsToSpawnMax, true);

        if (weaponSpawnByLevelList != null && weaponSpawnByLevelList.Count > 0)
        {
            foreach (SpawnableObjectsByLevel<WeaponDetailsSO> weaponLevel in weaponSpawnByLevelList)
            {
                HelperUtilities.ValidateCheckNullValue(this, nameof(weaponLevel.dungeonLevel), weaponLevel.dungeonLevel);

                foreach (SpawnableObjectRatio<WeaponDetailsSO> weaponRatio in weaponLevel.spawnableObjectRatioList)
                {
                    HelperUtilities.ValidateCheckNullValue(this, nameof(weaponRatio.dungeonObject), weaponRatio.dungeonObject);
                    HelperUtilities.ValidateCheckPositiveValue(this, nameof(weaponRatio.ratio), weaponRatio.ratio, true);
                }
            }
        }

        if (healthSpawnByLevelList != null && healthSpawnByLevelList.Count > 0)
        {
            HelperUtilities.ValidateCheckEnumerableValues(this, nameof(healthSpawnByLevelList), healthSpawnByLevelList);

            foreach (RangeByLevel range in healthSpawnByLevelList)
            {
                HelperUtilities.ValidateCheckNullValue(this, nameof(range.dungeonLevel), range.dungeonLevel);
                HelperUtilities.ValidateCheckPositiveRange(this, nameof(range.min), range.min,
                    nameof(range.max), range.max, true);
            }
        }

        if (ammoSpawnByLevelList != null && ammoSpawnByLevelList.Count > 0)
        {
            HelperUtilities.ValidateCheckEnumerableValues(this, nameof(ammoSpawnByLevelList), ammoSpawnByLevelList);

            foreach (RangeByLevel range in ammoSpawnByLevelList)
            {
                HelperUtilities.ValidateCheckNullValue(this, nameof(range.dungeonLevel), range.dungeonLevel);
                HelperUtilities.ValidateCheckPositiveRange(this, nameof(range.min), range.min,
                    nameof(range.max), range.max, true);
            }
        }
    }
#endif
}
