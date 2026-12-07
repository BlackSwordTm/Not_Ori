using System;
using System.IO;
using UnityEngine;

/// <summary>
/// Однослотовое сохранение в JSON. Файл лежит в Application.persistentDataPath,
/// поэтому работает и в редакторе, и в собранном билде.
/// </summary>
public static class SaveSystem
{
    const string FileName = "not_ori_save.json";

    public static string SavePath => Path.Combine(Application.persistentDataPath, FileName);

    public static bool HasSave => File.Exists(SavePath);

    public static void Save(SaveData data)
    {
        if (data == null)
            return;

        try
        {
            data.savedAtUtc = DateTime.UtcNow.ToString("o");
            string json = JsonUtility.ToJson(data, true);
            string tmp = SavePath + ".tmp";
            File.WriteAllText(tmp, json);
            if (File.Exists(SavePath))
                File.Delete(SavePath);
            File.Move(tmp, SavePath);
        }
        catch (Exception e)
        {
            Debug.LogError("SaveSystem: не удалось сохранить игру — " + e.Message);
        }
    }

    public static SaveData Load()
    {
        if (!HasSave)
            return null;

        try
        {
            string json = File.ReadAllText(SavePath);
            SaveData data = JsonUtility.FromJson<SaveData>(json);
            if (data == null || data.version <= 0)
                return null;
            if (data.flags == null)
                data.flags = new System.Collections.Generic.List<string>();
            if (data.rooms == null)
                data.rooms = new System.Collections.Generic.List<string>();
            return data;
        }
        catch (Exception e)
        {
            Debug.LogError("SaveSystem: не удалось загрузить сохранение — " + e.Message);
            return null;
        }
    }

    public static void Delete()
    {
        try
        {
            if (File.Exists(SavePath))
                File.Delete(SavePath);
        }
        catch (Exception e)
        {
            Debug.LogWarning("SaveSystem: не удалось удалить сохранение — " + e.Message);
        }
    }
}
