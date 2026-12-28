using UnityEngine;

namespace SixtyFun.Cats
{
    /// <summary>A thread of steam over something hot of the painter's: he will drink it while it is warm, one of these years. Three to five soft puffs at a time, none of them reaches the height of a player's camera.</summary>
    public static class MugSteam
    {
        public static void Over(Transform cup)
        {
            bool pots = cup.name.StartsWith("Pots_"); var b = SfUtil.RendererBounds(cup.gameObject); foreach (float dx in pots ? new[] { -0.115f, 0.115f } : new[] { 0f })
            {
                var go = new GameObject("Steam"); go.transform.SetParent(cup, false); go.transform.position = pots ? cup.TransformPoint(new Vector3(dx, 0.13f, 0f)) : new Vector3(b.center.x, b.max.y - 0.01f, b.center.z); go.transform.rotation = Quaternion.LookRotation(Vector3.up);
                var ps = go.AddComponent<ParticleSystem>(); ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear); float s = pots ? 1.7f : 1f;
                var m = ps.main; m.loop = true; m.prewarm = true; m.duration = 4f; m.startLifetime = new ParticleSystem.MinMaxCurve(1.5f, 2.3f); m.startSpeed = new ParticleSystem.MinMaxCurve(0.07f, 0.12f); m.startSize = new ParticleSystem.MinMaxCurve(0.035f * s, 0.055f * s); m.startRotation = new ParticleSystem.MinMaxCurve(0f, 6.28f); m.startColor = new Color(0.86f, 0.88f, 0.94f, 0.30f); m.maxParticles = 12; m.simulationSpace = ParticleSystemSimulationSpace.World;
                var e = ps.emission; e.rateOverTime = 2.2f; var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Cone; sh.angle = 4f; sh.radius = 0.014f * s;
                var g = ps.sizeOverLifetime; g.enabled = true; g.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.EaseInOut(0f, 0.6f, 1f, 2.3f)); var n = ps.noise; n.enabled = true; n.strength = 0.045f; n.frequency = 1.1f; n.scrollSpeed = 0.35f; n.quality = ParticleSystemNoiseQuality.Low; var r = ps.rotationOverLifetime; r.enabled = true; r.z = new ParticleSystem.MinMaxCurve(-0.5f, 0.5f);
                var c = ps.colorOverLifetime; c.enabled = true; var k = new Gradient(); k.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) }, new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.22f), new GradientAlphaKey(0.55f, 0.6f), new GradientAlphaKey(0f, 1f) }); c.color = k;
                var t = ps.textureSheetAnimation; t.enabled = true; t.numTilesX = t.numTilesY = VfxAtlas.Tiles; t.frameOverTime = new ParticleSystem.MinMaxCurve(0f); t.startFrame = new ParticleSystem.MinMaxCurve((VfxAtlas.Puff + 0.5f) / (VfxAtlas.Tiles * VfxAtlas.Tiles));
                var q = go.GetComponent<ParticleSystemRenderer>(); q.sharedMaterial = JuiceVfxPool.Instance != null && JuiceVfxPool.Instance.alphaMaterial != null ? JuiceVfxPool.Instance.alphaMaterial : VfxAtlas.MakeMaterial(false); q.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; q.receiveShadows = false; ps.Play();
            }
        }
    }
}
