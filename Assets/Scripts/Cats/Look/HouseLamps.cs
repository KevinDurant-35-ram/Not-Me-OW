using System;
using System.Collections.Generic;
using UnityEngine;

namespace SixtyFun.Cats
{
    /// <summary>
    /// Every room has one main lamp with a shadow, but only the lamps near the cats burn: a shadow map per lamp and per player is what costs time, and a lamp without a shadow would shine through walls.
    /// A lamp that goes to sleep hands its room over to the old weak point lights, so a room seen through a door keeps its brightness.
    /// </summary>
    [DefaultExecutionOrder(50)]
    public class HouseLamps : MonoBehaviour
    {
        [Serializable] public class Lamp { public Light beam; public RoomId room; [Tooltip("What stays of the old lights in this room; 0 = as in the other rooms. For a lamp that turns its back on half of the room.")] public float keep; [Tooltip("For a place that is no room (the stairs): the box this lamp looks after. Zero = its room.")] public Bounds place; [NonSerialized] public float power, level; [NonSerialized] public bool on; [NonSerialized] public Bounds area; [NonSerialized] public LampLife life; }
        class Glow { public Light light; public float power; public Lamp lamp; }

        public Lamp[] lamps = new Lamp[0];
        [Tooltip("How many lamps burn for each cat. Two cats x 2 = four maps, which is what the shadow atlas holds at full size.")] public int perCat = 2;
        [Tooltip("Seconds to go to sleep or wake up.")] public float fade = 0.6f;
        /// <summary>Set by the camera protocol: light the rooms around this place instead of around the cats.</summary>
        public static Vector3? Focus;

        readonly List<Glow> glows = new List<Glow>(); readonly List<Vector3> spots = new List<Vector3>(), last = new List<Vector3>(); PlayerCat[] cats; HouseLookData data; float[] far; bool ready; readonly HashSet<int> taken = new HashSet<int>();

        /// <summary>Called by HouseLook. The old point lights of a room with a lamp are dimmed here, the others keep glowNoLamp.</summary>
        public void Begin(HouseLookData d, List<Light> old)
        {
            data = d; far = new float[lamps.Length]; cats = FindObjectsByType<PlayerCat>(FindObjectsInactive.Include, FindObjectsSortMode.None); var rooms = FindObjectsByType<ApartmentRoom>(FindObjectsSortMode.None);
            foreach (var l in lamps)
            {
                l.power = l.beam.intensity; l.life = l.beam.GetComponentInParent<LampLife>(); l.area = new Bounds(l.beam.transform.position, Vector3.one);
                foreach (var r in rooms) if (r.id == l.room) l.area = new Bounds(r.transform.position + Vector3.up * r.size.y * 0.5f, r.size);
                if (l.place.size.sqrMagnitude > 0.1f) { l.area = l.place; continue; }
                // a long hall has a row of lamps, each looks after its own piece
                float x = l.beam.transform.position.x, lo = Mathf.Max(l.area.min.x, x - 3.4f), hi = Mathf.Min(l.area.max.x, x + 3.4f); float top = l.room == RoomId.Dining ? l.area.max.y + 0.5f : l.area.max.y - 0.7f;       // the dining room is open to the gallery, the others end at their ceiling
                l.area.SetMinMax(new Vector3(lo, l.area.min.y, l.area.min.z), new Vector3(hi, top, l.area.max.z));
            }
            foreach (var g in old)
            {
                if (g == null) continue; Lamp near = null; float best = 1e9f; Vector3 p = g.transform.position;
                foreach (var r in rooms) if (r.Contains(p)) foreach (var l in lamps) if (l.room == r.id) { float q = (l.beam.transform.position - p).sqrMagnitude; if (q < best) { best = q; near = l; } }
                glows.Add(new Glow { light = g, power = g.intensity, lamp = near });
            }
            ready = true; Step(true);
        }

        void LateUpdate() { if (ready) Step(false); }

        void Step(bool snap)
        {
            spots.Clear(); if (Focus.HasValue) spots.Add(Focus.Value); else foreach (var c in cats) if (c != null && c.gameObject.activeInHierarchy) spots.Add(c.transform.position);
            if (spots.Count == 0 && Camera.main != null) spots.Add(Camera.main.transform.position);
            // a cat that was put somewhere else (new round, thrown out of the house) must not see the light arrive late
            if (spots.Count != last.Count) snap = true; else for (int i = 0; i < spots.Count; i++) if ((spots[i] - last[i]).sqrMagnitude > 6f) snap = true;
            last.Clear(); last.AddRange(spots);
            for (int i = 0; i < lamps.Length; i++) { far[i] = lamps[i].on ? 0.6f : 0f; lamps[i].on = false; }                  // the bonus keeps a lamp from flickering while a cat sits on the border
            foreach (var p in spots)
            {
                taken.Clear();
                for (int n = 0; n < perCat; n++)
                {
                    int pick = -1; float best = 1e9f;
                    for (int i = 0; i < lamps.Length; i++) { if (taken.Contains(i)) continue; Vector3 d = p + Vector3.up * 0.2f - lamps[i].area.ClosestPoint(p + Vector3.up * 0.2f); d.y *= 6f; float q = d.magnitude - far[i]; if (q < best) { best = q; pick = i; } }
                    if (pick < 0) break; taken.Add(pick); lamps[pick].on = true;
                }
            }
            float step = snap ? 1f : Time.deltaTime / Mathf.Max(0.01f, fade);
            foreach (var l in lamps)
            {
                l.level = Mathf.MoveTowards(l.level, l.on ? 1f : 0f, step); float k = Mathf.SmoothStep(0f, 1f, l.level); var want = l.level > 0f ? LightShadows.Soft : LightShadows.None; if (l.beam.shadows != want) l.beam.shadows = want;
                if (l.life != null) l.life.level = k; else l.beam.intensity = l.power * k;
            }
            foreach (var g in glows) g.light.intensity = g.power * (g.lamp == null ? data.glowNoLamp : Mathf.Lerp(data.glowNoLamp, g.lamp.keep > 0f ? g.lamp.keep : data.glow, Mathf.SmoothStep(0f, 1f, g.lamp.level)));
        }
    }
}
