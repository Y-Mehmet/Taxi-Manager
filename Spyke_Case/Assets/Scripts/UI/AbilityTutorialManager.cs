using UnityEngine;

public class AbilityTutorialManager : MonoBehaviour
{
    [SerializeField] Transform panelContainer;
    AbilityType currentAbilityType;

    void Start()
    {
        var data = GameDataManager.Instance ? GameDataManager.Instance.GetSaveData() : null;
        var type = data?.currentAbilityTutorial;
        int index = type == "UniversalPathfinding" ? 1 : type == "Flasher" ? 2 : type == "Shuffle" ? 3 : 0;
        currentAbilityType = new[]{AbilityType.AddNewStop,AbilityType.UniversalPathfinding,
            AbilityType.RemoveWagons,AbilityType.ShuffleWagonColors}[index];
        var canvas = panelContainer ? panelContainer.GetComponentInParent<Canvas>() : FindFirstObjectByType<Canvas>();
        var root = YuleUI.ScreenArt((RectTransform)canvas.rootCanvas.transform,"Workshop lesson");
        if (panelContainer && panelContainer.TryGetComponent<UnityEngine.UI.RawImage>(out var background))
            background.enabled = false;
        root.gameObject.AddComponent<WinterLesson>().Build(index,CompleteTutorialAndLoadLevel);
    }
    private void CompleteTutorialAndLoadLevel()
    {
        // Save that this specific ability tutorial has been seen
        if (GameDataManager.Instance != null && GameDataManager.Instance.GetSaveData() != null)
        {
            SaveGameData saveData = GameDataManager.Instance.GetSaveData();
            
            switch (currentAbilityType)
            {
                case AbilityType.AddNewStop:
                    saveData.hasSeenAddStopTutorial = true;
                    break;
                case AbilityType.UniversalPathfinding:
                    saveData.hasSeenUniversalPathfindingTutorial = true;
                    break;
                case AbilityType.RemoveWagons: // Flasher
                    saveData.hasSeenFlasherTutorial = true;
                    break;
                case AbilityType.ShuffleWagonColors:
                    saveData.hasSeenShuffleTutorial = true;
                    break;
            }
            
            // Clear current tutorial type
            saveData.currentAbilityTutorial = "";
            
            GameDataManager.Instance.SaveGame();
            /* Debug.Log($"[AbilityTutorialManager] Saved {currentAbilityType} tutorial as seen"); */
        }
        
        // Load level scene
        LoadLevel();
    }
    
    /// <summary>
    /// Level sahnesini yükle
    /// </summary>
    private void LoadLevel()
    {
        /* Debug.Log("[AbilityTutorialManager] Loading AllLevel scene (build index 1)"); */
        // Directly load AllLevel scene (build index 1)
        UnityEngine.SceneManagement.SceneManager.LoadScene(2); // Go back to AllLevel
    }
    
}