using System.Collections;
using System.IO;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.Experimental.Rendering;
using UnityEngine.Rendering;

namespace SixtyFun.Cats
{
    /// <summary>The bell rings: the inspector walks in, two angels sit on the floor, the verdict lands, the camera clicks.</summary>
    public class CatsFinale : MonoBehaviour
    {
        public Camera cam;
        public CharacterAnimator inspector;
        public GameObject clipboard;
        public Transform inspectorFrom, inspectorAt, painterAt;
        public Transform[] catsAt;
        public bool Done { get; private set; }
        public bool Active { get; private set; }
        /// <summary>0..1 while the percentage counts up, then 1.</summary>
        public float Count { get; private set; }
        public bool Verdict { get; private set; }
        public float FlashAt { get; private set; } = -9f;
        public Texture2D Photo { get; private set; }
        public string PhotoPath { get; private set; }

        CharacterFace inspectorFace;
        Coroutine run;
        bool won, skip;
        float percent;

        void Awake()
        {
            inspectorFace = SfUtil.GetOrAdd<CharacterFace>(inspector.gameObject);
            var hat = SfUtil.FindDeep(inspector.transform, "Painter_Hat"); if (hat != null) hat.gameObject.SetActive(false);
            var hand = SfUtil.FindDeep(inspector.transform, "Hand.L");
            if (clipboard != null && hand != null) { clipboard.transform.SetPositionAndRotation(hand.position + inspector.transform.forward * 0.1f + inspector.transform.right * -0.12f, inspector.transform.rotation * Quaternion.Euler(20f, 0f, 0f)); clipboard.transform.SetParent(hand, true); }
            cam.enabled = false; inspector.gameObject.SetActive(false); homeAt = cam.transform.position; homeTurn = cam.transform.rotation; homeFov = cam.fieldOfView;
        }

        Vector3 homeAt; Quaternion homeTurn; float homeFov; bool lent;
        /// <summary>The evening in the attic borrows this camera; End puts it back.</summary>
        public void Lend(Vector3 eye, Vector3 look, float fov) { lent = true; cam.transform.SetPositionAndRotation(eye, Quaternion.LookRotation(look - eye)); cam.fieldOfView = fov; cam.enabled = true; inspector.gameObject.SetActive(false); }

        int mask; CameraClearFlags clear; float depth; bool spare;
        /// <summary>
        /// A full-screen picture needs buffers that half a screen does not, and a Radeon takes 50 to 250 ms to make them, right at the cut. So this camera runs empty behind the others a moment before:
        /// it draws nothing, but the buffers are there.
        /// </summary>
        public void Spare(bool on)
        {
            if (on == spare) return; spare = on;
            if (on) { mask = cam.cullingMask; clear = cam.clearFlags; depth = cam.depth; cam.cullingMask = 0; cam.clearFlags = CameraClearFlags.SolidColor; cam.depth = -90f; cam.enabled = true; }
            else { cam.cullingMask = mask; cam.clearFlags = clear; cam.depth = depth; cam.enabled = false; }
        }

        public void Begin(bool catsWon, float pct)
        {
            won = catsWon; percent = pct; Done = Verdict = skip = false; Count = 0f; Active = true;
            run = StartCoroutine(Show());
        }

        public void Skip() => skip = true;

        public void End()
        {
            if (run != null) StopCoroutine(run); run = null; Spare(false); if (lent) { lent = false; cam.transform.SetPositionAndRotation(homeAt, homeTurn); cam.fieldOfView = homeFov; }
            Active = Done = false;
            cam.enabled = false; inspector.gameObject.SetActive(false);
            foreach (var c in CatsRound.Instance.allCats) c.Scripted = false;
            foreach (var c in CatsRound.Instance.cameras) c.GetComponent<Camera>().enabled = true;
            if (CatsRound.Instance.painter.State == PainterState.Scripted) CatsRound.Instance.painter.Script(false);
        }

        IEnumerator Wait(float s) { for (float t = 0f; t < s && !skip; t += Time.deltaTime) yield return null; }

        IEnumerator Show()
        {
            var r = CatsRound.Instance; var p = r.painter;
            Spare(r.cats.Length > 1); yield return Wait(0.9f); Spare(false);           // the frozen last second, alarm bell ringing
            foreach (var a in SandboxAppliance.All) a.ResetForRound(true);
            if (ApartmentLightingController.Instance != null) ApartmentLightingController.Instance.EndBlackout(false);
            p.Script(true);
            p.body.Hold(p.HasRoller ? Tool.Roller : Tool.None);
            p.body.Teleport(painterAt.position, painterAt.rotation);
            p.body.Clips.Play("Idle", 0f); p.body.Face.mood = Mood.Calm; p.body.Face.lookAt = null;
            for (int i = 0; i < r.cats.Length; i++)
            {
                var c = r.cats[i];
                c.ResetForRound(true); c.Character.ResetForRound(true); c.Scripted = true;
                c.Teleport(catsAt[i].position, catsAt[i].rotation);
                c.Clips.Play("Innocent", 0f); c.Face.mood = Mood.Innocent; c.Face.lookAt = null; c.Face.drowse = c.Face.overact = 0f;
            }
            foreach (var c in r.cameras) c.GetComponent<Camera>().enabled = false;
            cam.enabled = true;
            inspector.gameObject.SetActive(true);
            var it = inspector.transform;
            it.SetPositionAndRotation(inspectorFrom.position, inspectorFrom.rotation);
            inspectorFace.mood = Mood.Suspicious;
            if (SwingingFrontDoor.Instance != null) SwingingFrontDoor.Instance.Kick(800f);
            inspector.Gait("Walk", 2f, 0f);
            Vector3 camPos = cam.transform.position; Quaternion camRot = cam.transform.rotation;
            float len = Vector3.Distance(inspectorFrom.position, inspectorAt.position);
            for (float t = 0f; t < 1f && !skip; t += Time.deltaTime * 2f / len)
            {
                it.position = Vector3.Lerp(inspectorFrom.position, inspectorAt.position, t);
                if (Mathf.Repeat(t * len, 0.75f) < Time.deltaTime * 2f) AudioManager.Play(Sfx.Step, it.position, 0.8f);
                p.body.Face.lookAt = it.position + Vector3.up * 1.5f;
                yield return null;
            }
            it.SetPositionAndRotation(inspectorAt.position, inspectorAt.rotation);
            inspector.Play("Write", 0.2f);
            foreach (var c in r.cats) c.Face.lookAt = it.position + Vector3.up * 1.5f;
            for (float t = 0f; t < 1.7f && !skip; t += Time.deltaTime)
            {
                Count = Mathf.SmoothStep(0f, 1f, t / 1.7f);
                if (Mathf.Repeat(t, 0.12f) < Time.deltaTime) AudioManager.Play(Sfx.Tick, null, 0.7f, 0.9f + Count * 0.5f);
                yield return null;
            }
            Count = 1f;
            if (won && Story.On && CatsHouse.Instance.Finished) { yield return Wait(0.9f); Done = true; yield break; }        // the verdict on the last shift is a scene of its own
            yield return Wait(0.35f);
            Verdict = true;
            AudioManager.Play(Sfx.Stamp); AudioManager.Play(won ? Sfx.Fanfare : Sfx.Buzzer);
            p.body.Face.lookAt = null;
            if (won)
            {
                p.body.Hold(Tool.None);
                p.body.Clips.Play("Despair", 0.15f); p.body.Face.mood = Mood.Dizzy;
                inspector.Play("ShakeFist", 0.15f, 0.8f, true); inspectorFace.mood = Mood.Angry;
                // still angels: nobody must know
                yield return Wait(0.9f);
                JuiceVfxPool.Play(Vfx.Confetti, catsAt[0].position + Vector3.up * 1.4f, Quaternion.identity, null, 1.5f);
                foreach (var c in r.cats) c.Face.mood = Mood.Smug;
            }
            else
            {
                p.body.Clips.Play("Triumph", 0.15f); p.body.Face.mood = Mood.Triumph;
                inspector.Play("Admire", 0.15f, 1f, true); inspectorFace.mood = Mood.Happy;
                foreach (var c in r.cats) { c.Clips.Play(c.Own("Sad"), 0.25f); c.Face.mood = Mood.Offended; }
                yield return Wait(0.9f);
            }
            yield return Wait(0.5f);
            cam.transform.SetPositionAndRotation(camPos, camRot);
            yield return null;
            Shoot();
            FlashAt = Time.unscaledTime;
            AudioManager.Play(Sfx.UnlockLatch); AudioManager.Play(Sfx.CardFlip);
            if (won) foreach (var c in r.cats) { c.Clips.Play(c.Own("Victory"), 0.2f); c.Face.mood = Mood.Happy; c.Face.lookAt = null; }
            yield return new WaitForSeconds(0.6f);
            for (float t = 0f; developing && t < 2f; t += Time.unscaledDeltaTime) yield return null;      // the results card shows the photo
            Done = true;
        }

        bool developing;
        /// <summary>The same photo without stopping the game: the video card hands it over when it is ready, another thread packs and saves the PNG.</summary>
        IEnumerator Develop(RenderTexture rt, int w, int h)
        {
            developing = true; var ask = AsyncGPUReadback.Request(rt, 0, TextureFormat.RGBA32);
            while (!ask.done) yield return null;
            RenderTexture.ReleaseTemporary(rt);
            if (ask.hasError) { developing = false; Debug.LogWarning("[Cats] no photo"); yield break; }
            var four = ask.GetData<byte>().ToArray();
            var strip = Task.Run(() => { var three = new byte[w * h * 3]; for (int a = 0, b = 0; b < three.Length; a += 4, b += 3) { three[b] = four[a]; three[b + 1] = four[a + 1]; three[b + 2] = four[a + 2]; } return three; });
            while (!strip.IsCompleted) yield return null;
            if (strip.IsFaulted) { developing = false; yield break; }
            var rgb = strip.Result; if (Photo == null) Photo = new Texture2D(w, h, TextureFormat.RGB24, false);
            Photo.LoadRawTextureData(rgb); Photo.Apply(); developing = false;
            if (Playtest.Automation) yield break;
            string dir = Path.Combine(Application.persistentDataPath, "Photos"), path = PhotoPath = Path.Combine(dir, "shift_" + System.DateTime.Now.ToString("yyyyMMdd_HHmmss") + ".png");
            _ = Task.Run(() =>
            {
                try { Directory.CreateDirectory(dir); File.WriteAllBytes(path, ImageConversion.EncodeArrayToPNG(rgb, GraphicsFormat.R8G8B8_SRGB, (uint)w, (uint)h)); }
                catch (System.Exception e) { Debug.LogWarning("[Cats] photo not saved: " + e.Message); }
            });
        }

        /// <summary>The freeze-frame: kept for the results card and saved as a PNG next to the player's saves.</summary>
        void Shoot()
        {
            const int W = 1280, H = 800;
            var rt = RenderTexture.GetTemporary(W, H, 24, RenderTextureFormat.ARGB32);
            var old = cam.targetTexture; var act = RenderTexture.active;
            cam.targetTexture = rt; cam.Render(); cam.targetTexture = old;
#if !UNITY_WEBGL
            if (SystemInfo.supportsAsyncGPUReadback) { StartCoroutine(Develop(rt, W, H)); return; }
#endif
            RenderTexture.active = rt;
            if (Photo == null) Photo = new Texture2D(W, H, TextureFormat.RGB24, false);
            Photo.ReadPixels(new Rect(0, 0, W, H), 0, 0); Photo.Apply();
            RenderTexture.active = act; RenderTexture.ReleaseTemporary(rt);
            if (Playtest.Automation) return;
            try
            {
                string dir = Path.Combine(Application.persistentDataPath, "Photos"); Directory.CreateDirectory(dir);
                PhotoPath = Path.Combine(dir, "shift_" + System.DateTime.Now.ToString("yyyyMMdd_HHmmss") + ".png");
                File.WriteAllBytes(PhotoPath, Photo.EncodeToPNG());
            }
            catch (System.Exception e) { Debug.LogWarning("[Cats] photo not saved: " + e.Message); }
        }
    }
}
