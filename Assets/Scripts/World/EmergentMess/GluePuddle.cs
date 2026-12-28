using UnityEngine;

namespace SixtyFun
{
    /// <summary>Glossy sticky wallpaper-glue puddle (12s). Traps pests 3.5s (4.5s Gorilla) AND slows the Painter -60%.</summary>
    public class GluePuddle : MonoBehaviour
    {
        public float Radius { get; private set; }
        public bool Active => gameObject.activeSelf && life > 0f;
        float life, maxLife;

        public void Spawn(Vector3 pos, float radius, float lifetime)
        {
            Radius = radius;
            life = maxLife = lifetime;
            transform.position = pos;
            transform.localScale = new Vector3(radius * 2f, 0.008f, radius * 2f * 0.85f);
            transform.rotation = Quaternion.Euler(0, Random.Range(0f, 360f), 0);
            gameObject.SetActive(true);
        }

        public void Despawn() { life = 0f; gameObject.SetActive(false); }

        public bool Contains(Vector3 p)
        {
            Vector3 d = p - transform.position;
            if (Mathf.Abs(d.y) > 0.6f) return false;
            d.y = 0f;
            return d.sqrMagnitude < Radius * Radius * 0.85f;
        }

        void Update()
        {
            life -= Time.deltaTime;
            float k = Mathf.Clamp01(life / 1.5f);
            float s = Radius * 2f * Mathf.Lerp(0.2f, 1f, k);
            transform.localScale = new Vector3(s, 0.008f, s * 0.85f);
            if (life <= 0f) gameObject.SetActive(false);
        }
    }
}
