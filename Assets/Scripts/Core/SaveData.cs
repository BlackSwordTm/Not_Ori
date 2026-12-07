using System;
using System.Collections.Generic;

/// <summary>
/// Полное состояние прохождения. Сериализуется в JSON через JsonUtility.
/// Все коллекции — List, потому что JsonUtility не умеет HashSet.
/// </summary>
[Serializable]
public class SaveData
{
    public int version = 1;

    // --- точка возрождения ---
    public bool hasCheckpoint;
    public float spawnX;
    public float spawnY;
    public string checkpointId = "";

    // --- характеристики ---
    public int health = 5;
    public int maxHealth = 5;
    public float energy = 100f;
    public float maxEnergy = 100f;
    public int essence;

    // --- прогресс ---
    public int abilities;
    public int upgradeAttack;      // +1 урона за уровень
    public int upgradeVitality;    // +1 макс. здоровья за уровень
    public int upgradeFlow;        // +20 макс. энергии за уровень
    public int upgradeFocus;       // -5 энергии за Bash

    public List<string> flags = new List<string>();
    public List<string> rooms = new List<string>();

    public float playTime;
    public string savedAtUtc = "";
    public bool finished;

    public bool HasFlag(string id)
    {
        if (string.IsNullOrEmpty(id) || flags == null)
            return false;
        return flags.Contains(id);
    }

    public void SetFlag(string id)
    {
        if (string.IsNullOrEmpty(id))
            return;
        if (flags == null)
            flags = new List<string>();
        if (!flags.Contains(id))
            flags.Add(id);
    }

    public bool HasRoom(string id)
    {
        if (string.IsNullOrEmpty(id) || rooms == null)
            return false;
        return rooms.Contains(id);
    }

    public void DiscoverRoom(string id)
    {
        if (string.IsNullOrEmpty(id))
            return;
        if (rooms == null)
            rooms = new List<string>();
        if (!rooms.Contains(id))
            rooms.Add(id);
    }

    public SaveData Clone()
    {
        SaveData copy = new SaveData();
        copy.version = version;
        copy.hasCheckpoint = hasCheckpoint;
        copy.spawnX = spawnX;
        copy.spawnY = spawnY;
        copy.checkpointId = checkpointId;
        copy.health = health;
        copy.maxHealth = maxHealth;
        copy.energy = energy;
        copy.maxEnergy = maxEnergy;
        copy.essence = essence;
        copy.abilities = abilities;
        copy.upgradeAttack = upgradeAttack;
        copy.upgradeVitality = upgradeVitality;
        copy.upgradeFlow = upgradeFlow;
        copy.upgradeFocus = upgradeFocus;
        copy.flags = new List<string>(flags ?? new List<string>());
        copy.rooms = new List<string>(rooms ?? new List<string>());
        copy.playTime = playTime;
        copy.savedAtUtc = savedAtUtc;
        copy.finished = finished;
        return copy;
    }
}
