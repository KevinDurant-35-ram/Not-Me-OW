using System.Collections;
using UnityEngine;

namespace SixtyFun.Cats
{
    /// <summary>In one grate, out of another. The painter can only shake his fist.</summary>
    public class ToyVent : CatToy
    {
        public ToyVent exit;
        public float floorOffset;
        Vector3 FloorPoint => Point + Vector3.down * floorOffset;
        readonly PlayerCat[] travellers = new PlayerCat[4];
        static float[] busy = new float[4];
        public override string Verb => "Нырнуть";
        public override string Clip => "VentDive";
        public override CatTouch Touch => CatTouch.None;
        public override Vector3 Point => transform.position;
        void Awake() { reach = 1f; up = 0.6f; }
        public override bool CanUse(PlayerCat cat) => exit != null && !cat.InVent && Time.time > busy[cat.slot & 3];
        public override void Use(PlayerCat cat) { if (CanUse(cat)) StartCoroutine(Crawl(cat)); }

        IEnumerator Crawl(PlayerCat cat)
        {
            int slot = cat.slot & 3;
            busy[slot] = Time.time + 2.5f;
            travellers[slot] = cat;
            cat.InVent = true;
            cat.Clips.Play("VentDive", 0.04f, 1.5f);                              // the leap has begun with the paw press: go on, do not restart
            AudioManager.Play(Sfx.LatchClank, Point, 0.8f, 1.3f);
            Vector3 a = cat.transform.position, mouth = FloorPoint - transform.forward * 0.1f;
            cat.transform.rotation = Quaternion.LookRotation(-transform.forward);
            for (float t = 0f; t < 1f; t += Time.deltaTime / 0.16f) { cat.transform.position = Vector3.Lerp(a, mouth, t); yield return null; }
            JuiceVfxPool.Play(Vfx.DustPuff, Point, transform.rotation, null, 0.6f);
            cat.Show(false);
            yield return new WaitForSeconds(0.25f);
            AudioManager.Play(Sfx.MouseScurry, exit.Point, 1f, 0.7f);
            Vector3 b = exit.FloorPoint;
            for (float t = 0f; t < 0.3f; t += Time.deltaTime) { cat.transform.position = Vector3.Lerp(mouth, b, t / 0.3f); yield return null; }
            if (cat.InVent)
            {
                cat.Show(true);
                cat.InVent = false;
                cat.Teleport(b + exit.transform.forward * 0.35f + Vector3.up * 0.02f, Quaternion.LookRotation(exit.transform.forward));
                cat.Push(exit.transform.forward * 4f);
                cat.Emerge();
                cat.Untouchable = Time.time + 0.5f;
                if (cat.cam != null) cat.cam.Snap();
                AudioManager.Play(Sfx.LatchClank, exit.Point, 1f, 1.1f);
                JuiceVfxPool.Play(Vfx.DustPuff, exit.Point, exit.transform.rotation, null, 0.8f);
                CatsBus.Do(Feat.Vent, cat);
            }
            travellers[slot] = null;
        }

        public override void ResetForRound(bool full)
        {
            StopAllCoroutines();
            for (int i = 0; i < busy.Length; i++)
            {
                var cat = travellers[i];
                if (cat != null && cat.InVent)
                {
                    cat.InVent = false;
                    cat.Show(true);
                    cat.Teleport(FloorPoint + transform.forward * 0.35f + Vector3.up * 0.02f,
                        Quaternion.LookRotation(transform.forward));
                }
                travellers[i] = null;
                busy[i] = 0f;
            }
        }
    }
}
