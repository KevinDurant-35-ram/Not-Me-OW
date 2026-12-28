using UnityEngine;
using UnityEngine.SceneManagement;

namespace SixtyFun.Cats.Sound
{
    /// <summary>Puts the score and the foley into every scene that runs the cats mode. Nothing to wire, nothing to rebuild.</summary>
    static class CatsSoundBoot
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Begin()
        {
            SceneManager.sceneLoaded -= Loaded;
            SceneManager.sceneLoaded += Loaded;
            Attach();
        }

        static void Loaded(Scene s, LoadSceneMode m) => Attach();

        static void Attach()
        {
            if (CatsScore.Instance != null || Object.FindAnyObjectByType<CatsRound>() == null) return;
            var go = new GameObject("CatsSound");
            go.AddComponent<CatsScore>();
            go.AddComponent<CatsFoley>();
            go.AddComponent<PaperSound>();
            go.AddComponent<DemoSound>();
        }
    }
}
