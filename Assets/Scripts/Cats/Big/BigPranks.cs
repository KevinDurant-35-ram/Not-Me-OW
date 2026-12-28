using UnityEngine;

namespace SixtyFun.Cats
{
    /// <summary>
    /// Stage 4: three pranks that take him out for ten to twelve seconds, each once a shift. The phone (mum calls, he is polite while they wreck the place before his eyes), the fan and his sheets, the ladder on wheels with him on it.
    /// What he does is in PainterBrain.Big. Attaches itself next to CatsRound; everything is behind CatsConfig.big and comes with the fourth shift of the story.
    /// </summary>
    [DefaultExecutionOrder(446)]
    public class BigPranks : MonoBehaviour
    {
        public static BigPranks Instance { get; private set; }
        public static bool On => Instance != null && Instance.kit != null && CatsConfig.I.big && Mischief.On && !(CatsHouse.On && CatsHouse.Instance.Now < CatsConfig.I.bigFrom);
        static CatsConfig C => CatsConfig.I; BigKit kit; Transform root;
        public ToyPhone Phone { get; private set; } public ToyFan Fan { get; private set; } public ToyLadder Ladder { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot() { UnityEngine.SceneManagement.SceneManager.sceneLoaded -= Loaded; UnityEngine.SceneManagement.SceneManager.sceneLoaded += Loaded; Attach(); }
        static void Loaded(UnityEngine.SceneManagement.Scene s, UnityEngine.SceneManagement.LoadSceneMode m) => Attach();
        static void Attach() { var r = FindAnyObjectByType<CatsRound>(); if (r != null && r.GetComponent<BigPranks>() == null) r.gameObject.AddComponent<BigPranks>(); }

        void Awake()
        {
            Instance = this; kit = Resources.Load<BigKit>("Big/BigKit"); if (kit == null) { Debug.LogWarning("[Big] no kit"); return; } root = new GameObject("BigPranks").transform;
            var old = GameObject.Find("Hall_Phone"); if (old != null)
            {   // the phone in the hall is part of the level's one big mesh: a loose copy takes its place
                var p = Mischief.Spawn(kit.phone, root, "Phone"); p.transform.SetPositionAndRotation(old.transform.position, old.transform.rotation); foreach (var r in old.GetComponentsInChildren<Renderer>()) r.enabled = false; Phone = p.AddComponent<ToyPhone>();
            }
            var f = Mischief.Spawn(kit.fan, root, "Fan"); f.transform.position = C.fanAt; Fan = f.AddComponent<ToyFan>(); Fan.Make(kit, root);
            var l = new GameObject("RollingLadder"); l.transform.SetParent(root, false); Ladder = l.AddComponent<ToyLadder>(); Ladder.Make(kit);
        }
        void OnDestroy() { if (Instance == this) Instance = null; if (root != null) Destroy(root.gameObject); }
        void LateUpdate() { if (kit == null) return; bool on = On; if (Fan.gameObject.activeSelf != on) { Fan.gameObject.SetActive(on); Fan.Stack(on); } if (Ladder.gameObject.activeSelf != on) Ladder.gameObject.SetActive(on); }
        public static Transform Part(Transform of, string end) { foreach (var t in of.GetComponentsInChildren<Transform>(true)) if (t.name.EndsWith("_" + end)) return t; return null; }
    }
}
