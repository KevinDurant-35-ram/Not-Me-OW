using SixtyFun.Cats.Sound;
using UnityEngine;

namespace SixtyFun.Cats
{
    /// <summary>The phone in the hall. A paw on the dial, two rings, and it is his mother. While she talks he cannot put it down; a pull at the cord makes the talk longer.</summary>
    public class ToyPhone : CatToy
    {
        Transform receiver; Vector3 restAt; Quaternion restTurn; LineRenderer cord; Material skin; float ringAt = -1f, tugAt = -9f; int rings; bool used; PlayerCat by; int fx; Vector3 nail;
        public bool Lifted { get; private set; } public float Longer { get; private set; }
        void Awake()
        {
            reach = 0.9f; up = 1.1f; down = 0.6f; receiver = BigPranks.Part(transform, "Receiver"); restAt = receiver.position; restTurn = receiver.rotation; nail = transform.position + Vector3.up * 0.05f;
            cord = gameObject.AddComponent<LineRenderer>(); skin = new Material(Shader.Find("Universal Render Pipeline/Unlit")); skin.SetColor("_BaseColor", new Color(0.16f, 0.13f, 0.17f)); cord.sharedMaterial = skin; cord.positionCount = 60; cord.widthMultiplier = 0.013f; cord.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; cord.enabled = false;
        }
        void OnDestroy() { if (skin != null) Destroy(skin); }
        public override string Verb => Lifted ? "Потянуть провод" : "Позвонить его маме";
        public override Vector3 Point => transform.position + Vector3.up * 0.1f;
        public override bool CanUse(PlayerCat cat) => BigPranks.On && (Lifted ? Longer < 3f && Time.time > tugAt + 0.8f : !used && ringAt < 0f && Painter != null && Painter.Reachable);
        public override void Use(PlayerCat cat)
        {
            if (Lifted) { tugAt = Time.time; Longer += 1f; DemoSound.Play("Cord_Stretch", receiver.position); return; }
            used = true; by = cat; rings = 0; ringAt = Time.time + 0.9f; DemoSound.Play("Dial", Point);
        }
        void Update()
        {
            if (ringAt > 0f && Time.time > ringAt)
            {
                if (rings < 2) { rings++; ringAt = Time.time + 1.35f; DemoSound.Play("Phone_Ring", Point); if (fx == 0) fx = MischiefFx.Play("phone_ring", transform, Vector3.up * 0.3f); if (rings == 1 && Painter != null && !Painter.MumCalls(this, by)) { Quiet(); used = false; } }
                else if (Lifted || Painter == null || Painter.State != PainterState.Phone) Quiet(); else { ringAt = Time.time + 1.35f; DemoSound.Play("Phone_Ring", Point); }
            }
            if (ringAt > 0f && fx != 0) receiver.SetPositionAndRotation(restAt + Vector3.up * 0.006f * Mathf.Abs(Mathf.Sin(Time.time * 60f)), restTurn * Quaternion.Euler(0f, 0f, 3f * Mathf.Sin(Time.time * 70f)));
        }
        void Quiet() { ringAt = -1f; MischiefFx.Stop(fx); fx = 0; if (!Lifted) receiver.SetPositionAndRotation(restAt, restTurn); }

        public void Lift() { Quiet(); Lifted = true; Longer = 0f; cord.enabled = true; DemoSound.Play("Phone_Pick", Point); }
        public Transform Receiver => receiver;
        /// <summary>At his ear, after the pose of this frame is final.</summary>
        public void Hold(Vector3 at, Quaternion man)
        {
            receiver.SetPositionAndRotation(at, man * Quaternion.Euler(0f, 90f, 0f) * Quaternion.Euler(0f, 0f, 78f)); float pull = Mathf.Exp(-(Time.time - tugAt) * 5f);
            for (int i = 0; i < 60; i++) { float k = i / 59f, a = k * 66f; Vector3 p = Vector3.Lerp(nail, at - Vector3.up * 0.09f, k) + Vector3.down * (0.16f * (1f - pull) * Mathf.Sin(k * Mathf.PI)); cord.SetPosition(i, p + new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f) * 0.014f); }
        }
        public void PutDown() { if (!Lifted) { Quiet(); return; } Lifted = false; cord.enabled = false; receiver.SetPositionAndRotation(restAt, restTurn); }
        public override void ResetForRound(bool full) { Quiet(); PutDown(); used = false; Longer = 0f; tugAt = -9f; }
    }
}
