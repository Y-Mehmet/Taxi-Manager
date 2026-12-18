using System;
using UnityEngine;

public class LevelSelectManager : MonoBehaviour
{
    public static LevelSelectManager Instance { get; private set; }
    public static event Action<int> OnLevelSelected;
    public int totalLevels = 100;
    public int currentLevel, maxOpenedLevel;
    public int SelectedLevelIndex { get; private set; }

    void Start()
    {
        // The panel pool also holds a copy of the legacy home panel.
        if (Instance && Instance != this) return;
        Instance = this;
        Time.timeScale = 1f;
        WinterMap.Create(this);
    }

    void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    public void SelectLevel(int levelIndex)
    {
        if (levelIndex < 0 || levelIndex > maxOpenedLevel) return;
        SelectedLevelIndex = levelIndex;
        OnLevelSelected?.Invoke(levelIndex);
    }

    public void PlaySelectedLevel()
    {
        if (!ResourceManager.Instance || !SceneManager.Instance) return;
        ResourceManager.Instance.CurrentLevel = SelectedLevelIndex;
        SceneManager.Instance.LoadLevelSceene();
    }
}