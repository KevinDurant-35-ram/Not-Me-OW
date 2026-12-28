using System.Collections.Generic;
using UnityEngine;

namespace SixtyFun
{
    /// <summary>Apartment front door on a damped spring hinge. Football-punt target; the Cat re-enters through it.</summary>
    public class SwingingFrontDoor : MonoBehaviour, IRoundResettable
    {
        public static SwingingFrontDoor Instance { get; private set; }
        public Transform leaf;
        public Transform outsidePoint, insidePoint;
        float angle, vel, holdOpenUntil;

        void Awake()
        {
            Instance = this;
            if (leaf == null) leaf = SfUtil.FindDeep(transform, "DoorLeaf_Pivot");
        }
        void Start() { MatchStateController.Instance?.RegisterResettable(this); }
        void OnDestroy() { if (Instance == this) Instance = null; }
        public void ResetForRound(bool full) { angle = vel = 0f; holdOpenUntil = 0f; }

        public void Kick(float strength = 900f) { vel += strength; holdOpenUntil = Time.time + 0.6f; AudioManager.Play(Sfx.DoorSlam, transform.position + Vector3.up, 1f); }
        public void OpenFor(float seconds) { holdOpenUntil = Time.time + seconds; vel += 300f; }

        void Update()
        {
            float target = Time.time < holdOpenUntil ? 100f : 0f;
            float k = 60f, d = 9f;
            vel += ((target - angle) * k - vel * d) * Time.deltaTime;
            angle += vel * Time.deltaTime;
            angle = Mathf.Clamp(angle, -5f, 115f);
            if (leaf) leaf.localRotation = Quaternion.Euler(0, angle, 0);
        }
    }
}
