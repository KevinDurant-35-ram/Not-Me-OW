using System.Collections.Generic;
using UnityEngine;

namespace SixtyFun
{
    /// <summary>Hallway breaker panel: ends Blow-the-Fuse blackouts.</summary>
    public class FuseBox : MonoBehaviour, IInteractable
    {
        public Transform door, breaker;
        float doorAngle, flippedAt = -10f;

        void Awake()
        {
            if (door == null) door = SfUtil.FindDeep(transform, "Door_Pivot");
            if (breaker == null) breaker = SfUtil.FindDeep(transform, "BreakerSwitch_Pivot");
        }

        bool BlackoutActive => ApartmentLightingController.Instance != null && ApartmentLightingController.Instance.Blackout;

        public string GetPrompt(PainterToolSystem p) => BlackoutActive ? "[E] FLIP FUSE BOX!" : null;
        public bool CanInteract(PainterToolSystem p) => BlackoutActive;
        public float HoldSeconds => 0.2f;
        public void Interact(PainterToolSystem p)
        {
            flippedAt = Time.time;
            ApartmentLightingController.Instance?.EndBlackout(true);
        }

        void Update()
        {
            bool open = BlackoutActive || Time.time - flippedAt < 1.5f;
            doorAngle = Mathf.MoveTowards(doorAngle, open ? -110f : 0f, Time.deltaTime * 420f);
            if (door) door.localRotation = Quaternion.Euler(0, doorAngle, 0);
            if (breaker) breaker.localRotation = Quaternion.RotateTowards(breaker.localRotation, Quaternion.Euler(BlackoutActive ? 140f : 0f, 0, 0), 850f * Time.deltaTime);
        }
    }

}
