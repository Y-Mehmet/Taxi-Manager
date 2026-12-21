using UnityEngine;
using System.IO;

/// <summary>
/// Kaydetme ve yÃ¼kleme iÅŸlemlerini dosya sistemi seviyesinde yÃ¶neten statik sÄ±nÄ±f.
/// SaveGameData nesnesini JSON formatÄ±na Ã§evirip diske yazar ve okur.
/// </summary>
public static class SaveSystem
{
    private static readonly string SAVE_FILE_NAME = "savegame.json";

    /// <summary>
    /// Verilen SaveGameData nesnesini JSON olarak diske kaydeder.
    /// </summary>
    /// <param name="data">Kaydedilecek veri nesnesi.</param>
    public static void Save(SaveGameData data) => TrySave(data);

    public static bool TrySave(SaveGameData data)
    {
        if (NoelDeneme.TestData != null) return false;
        string path = Path.Combine(Application.persistentDataPath, SAVE_FILE_NAME);
        try
        {
            string json = JsonUtility.ToJson(data, true); // 'true' for pretty print
            string temp = path + ".tmp";
            File.WriteAllText(temp, json);
            if (File.Exists(path)) File.Replace(temp, path, null);
            else File.Move(temp, path);
            return true;
            /* Debug.Log($"<color=green>Game saved successfully to:</color> {path}"); */
        }
        catch (System.Exception e)
        {
            Debug.LogError($"Failed to save data to {path}. Error: {e.Message}");
            return false;
        }
    }

    /// <summary>
    /// KayÄ±t dosyasÄ±nÄ± diskten okur ve SaveGameData nesnesine dÃ¶nÃ¼ÅŸtÃ¼rÃ¼r.
    /// </summary>
    /// <returns>YÃ¼klenen veri nesnesi. Dosya yoksa null dÃ¶ner.</returns>
    public static SaveGameData Load()
    {
        if (NoelDeneme.TestData != null) return NoelDeneme.TestData;
        string path = Path.Combine(Application.persistentDataPath, SAVE_FILE_NAME);
        if (File.Exists(path))
        {
            try
            {
                string json = File.ReadAllText(path);
                SaveGameData data = JsonUtility.FromJson<SaveGameData>(json);
                /* Debug.Log($"<color=cyan>Game loaded successfully from:</color> {path}"); */
                return data;
            }
            catch (System.Exception e)
            {
                Debug.LogError($"Failed to load data from {path}. Error: {e.Message}");
                return null;
            }
        }
        else
        {
//             Debug.LogWarning("Save file not found. A new game will be started.");
            return null;
        }
    }
}
