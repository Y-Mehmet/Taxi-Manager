using UnityEngine;
using System.Collections;
using Scenes=UnityEngine.SceneManagement.SceneManager;

// Standalone entry point for the editor playground. No build-index changes.
public sealed class NoelDeneme : MonoBehaviour
{
    [Range(1,106)] public int bolum=12;
    internal static SaveGameData TestData { get; private set; }
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetTest(){TestData=null;}
    IEnumerator Start()
    {
        DontDestroyOnLoad(gameObject);
        int index=Mathf.Max(0,bolum-1);
        if(!Resources.Load<LevelSpawnSO>("Levels/Level_"+(index+1)))index=11;
        TestData=new SaveGameData{levelIndex=index,maxOpenedLevel=index};
        yield return Scenes.LoadSceneAsync("SplashScene");
        yield return new WaitUntil(()=>Scenes.GetActiveScene().name=="MainLevel" && ResourceManager.Instance && SceneManager.Instance);
        yield return null;
        SceneManager.Instance.LoadSpecificLevel(index);
    }
}
