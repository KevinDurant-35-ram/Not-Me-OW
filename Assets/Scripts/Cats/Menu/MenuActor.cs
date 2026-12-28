using UnityEngine;

namespace SixtyFun.Cats.Menu
{
    /// <summary>A character on the menu stage: model, clips and face only. No AI, no input, no physics.</summary>
    [DefaultExecutionOrder(-10)]
    public class MenuActor : MonoBehaviour
    {
        public string idle = "Idle";
        public float speed = 1f;
        public Mood mood = Mood.Calm;
        public Transform lookTarget;
        public GameObject toolPrefab;

        public CharacterAnimator Clips { get; private set; }
        public CharacterFace Face { get; private set; }
        public Transform Tool { get; private set; }
        float wrist;

        void Awake()
        {
            Clips = GetComponent<CharacterAnimator>();
            Face = SfUtil.GetOrAdd<CharacterFace>(gameObject);
            // same as PainterBody: he wears the newspaper hat only
            var bow = SfUtil.FindDeep(transform, "Painter_Bowler"); if (bow != null) bow.gameObject.SetActive(false);
            if (toolPrefab != null) HoldTool();
        }

        void Start()
        {
            Face.mood = mood;
            if (Clips.Has(idle)) Clips.Play(idle, 0f, speed);
        }

        void LateUpdate()
        {
            if (lookTarget != null) Face.lookAt = lookTarget.position;
            if (Tool == null) return;
            // the clip lays the roller across his face; while he paints, the wrist keeps it upright against the wall
            wrist = Mathf.MoveTowards(wrist, Clips.Current == "RollWall" ? 1f : 0f, Time.deltaTime * 6f);
            Tool.localRotation = Quaternion.identity;
            Tool.rotation = Quaternion.Slerp(Tool.rotation, transform.rotation, wrist);
        }

        /// <summary>The socket bone has its own axes: the tool hangs on a child that is aligned with the body at rest.</summary>
        void HoldTool()
        {
            var hand = SfUtil.FindDeep(transform, "ToolSocket"); if (hand == null) return;
            var grip = new GameObject("Grip").transform;
            grip.SetPositionAndRotation(hand.position, transform.rotation); grip.SetParent(hand, true);
            var go = Instantiate(toolPrefab, grip);
            foreach (var c in go.GetComponentsInChildren<Collider>(true)) Destroy(c);
            go.transform.localPosition = new Vector3(0f, 0f, 0.06f); go.transform.localRotation = Quaternion.identity;
            Tool = go.transform;
        }
    }
}
