using System.Collections.Generic;
using UnityEngine;

namespace SixtyFun
{
    /// <summary>Hallway supply stack. Mouse chews it => -50% renovation speed until you hold [E] for 1.2s to tape it.</summary>
    public class SupplyStack : MonoBehaviour, IInteractable, IRoundResettable
    {
        public static SupplyStack Instance { get; private set; }
        public Transform chewPoint;
        public GameObject chewedDebris;
        public bool Chewed { get; private set; }
        public float ChewProgress { get; private set; }
        float puffTimer;

        void Awake() { Instance = this; }
        void Start() { MatchStateController.Instance?.RegisterResettable(this); }
        void OnDestroy() { if (Instance == this) Instance = null; }

        public void ResetForRound(bool full) { SetChewed(false, false); ChewProgress = 0f; }

        public void Chew(float dt)
        {
            if (Chewed) return;
            ChewProgress += dt / 2.0f;
            puffTimer -= dt;
            if (puffTimer <= 0f) { puffTimer = 0.4f; JuiceVfxPool.Play(Vfx.DustPuff, (chewPoint ? chewPoint.position : transform.position) + Vector3.up * 0.15f, Quaternion.identity, null, 0.6f); AudioManager.Play(Sfx.Chew, transform.position, 0.7f); }
            if (ChewProgress >= 1f) SetChewed(true, true);
        }

        public void RestoreSupplies() => SetChewed(false, false);

        void SetChewed(bool v, bool announce)
        {
            Chewed = v;
            if (!v) ChewProgress = 0f;
            if (chewedDebris) chewedDebris.SetActive(v);
            GameEventBus.Publish(new SupplyStateEvent { chewed = v });
            if (announce && v) GameEventBus.Banner("SUPPLIES CHEWED!  -50% SPEED", SfUtil.PestColor(PestKind.Mouse), 1f);
        }

        public string GetPrompt(PainterToolSystem p) => Chewed ? "[E] HOLD: TAPE SUPPLIES" : null;
        public bool CanInteract(PainterToolSystem p) => Chewed;
        public float HoldSeconds => MatchStateController.Balance.supplyTapeHoldSeconds;
        public void Interact(PainterToolSystem p)
        {
            AudioManager.Play(Sfx.Tape, transform.position);
            SetChewed(false, false);
            GameEventBus.Banner("TAPED UP!", new Color(0.55f, 1f, 0.8f), 0.8f);
        }
    }

}
