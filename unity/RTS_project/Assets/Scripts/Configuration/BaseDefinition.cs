﻿using System;
using UnityEngine;

[CreateAssetMenu(
    fileName = "NewBaseDefinition",
    menuName = "Game/Configuration/Base Definition")]
public sealed class BaseDefinition : ScriptableObject
{
    [Header("Turrets")]
    [Tooltip("A torony harci adatai az egységadatokból.")]
    [SerializeField] private GameObjectDefinition turret;

    [Min(0)]
    [SerializeField] private int startingTurretCount = 2;

    [Min(0)]
    [SerializeField] private int turretCostSteel = 50;
    [Min(0)]
    [SerializeField] private int turretBuildTime = 5;

    [Tooltip("Ennyi életet gyógyul másodpercenként a sérült torony játékos bázisán.")]
    [Min(0)]
    [SerializeField] private float turretRegenPerSecond = 5f;
    [Tooltip("Az utolsó sebződés után ennyi másodperccel kezd gyógyulni.")]
    [Min(0)]
    [SerializeField] private float turretRegenDelay = 5f;
    [SerializeField] private Sprite turretIcon;

    [Header("Wall Upgrade")]
    [Min(0)]
    [SerializeField] private int wallUpgradeCostCoal = 500;
    [Min(0)]
    [SerializeField] private int wallUpgradeTime = 30;
    [Tooltip("A fejlesztett fal mellett a tornyok a sebzés ennyied részét kapják.")]
    [Range(0f, 1f)]
    [SerializeField] private float wallDamageMultiplier = 0.5f;
    [SerializeField] private Sprite wallIcon;

    [Header("Unit Production")]
    [Tooltip("A központi épületben gyártható egységek, a gombok sorrendjében.")]
    [SerializeField] private UnitProductionSettings[] units = Array.Empty<UnitProductionSettings>();

    [Header("Buildings")]
    [SerializeField] private int startingLevelPlayer = 1;
    [SerializeField] private int startingLevelOther = 0;

    [Tooltip("Sorrend: szén, acél, olaj, beton (az index adja a nyersanyagot).")]
    [SerializeField] private BuildingSettings[] buildings = new BuildingSettings[4];

    public GameObjectDefinition Turret => turret;
    public int StartingTurretCount => startingTurretCount;
    public int TurretCostSteel => turretCostSteel;
    public int TurretBuildTime => turretBuildTime;
    public float TurretRegenPerSecond => turretRegenPerSecond;
    public float TurretRegenDelay => turretRegenDelay;
    public Sprite TurretIcon => turretIcon;
    public int WallUpgradeCostCoal => wallUpgradeCostCoal;
    public int WallUpgradeTime => wallUpgradeTime;
    public float WallDamageMultiplier => wallDamageMultiplier;
    public Sprite WallIcon => wallIcon;
    public UnitProductionSettings[] Units => units;
    public int StartingLevelPlayer => startingLevelPlayer;
    public int StartingLevelOther => startingLevelOther;
    public BuildingSettings[] Buildings => buildings;

#if UNITY_EDITOR
    private void OnValidate()
    {
        for (int i = 0; i < buildings.Length; i++)
        {
            if (buildings[i] != null)
            {
                buildings[i].name = $"{BaseData.GetResource(i)}Building";
            }
        }
    }
#endif
}

[Serializable]
public class UnitProductionSettings
{
    public UnitGroupMember prefab;

    public int costSteel;
    public int costCoal;
    public int buildTime;
}

[Serializable]
public class BuildingSettings
{
    [HideInInspector] public string name;

    public const int LevelCount = 10;

    public int[] productionAmountByLevel = new int[LevelCount];
    public int[] productionTimeByLevel = new int[LevelCount];
    public int[] upgradeCostConcreteByLevel = new int[LevelCount];
    public int[] upgradeTimeByLevel = new int[LevelCount];
}
