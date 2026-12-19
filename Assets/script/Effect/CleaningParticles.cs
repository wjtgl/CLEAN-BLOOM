using UnityEngine;
using UnityEngine.Rendering;

namespace CleanBloom
{
    /// <summary>청소 효과용 입자. 렌더러마다 모양을 지정하고 한 머티리얼을 공유한다.</summary>
    static class CleaningParticles
    {
        const float SizeMultiplier = 1.35f;

        // CleaningParticles.shader의 _Shape 순서
        public enum Shape { Drop, Mist, Ring, Star, Smile, Dust }

        public static ParticleSystem Create(Transform parent, string name, Shape shape, int capacity,
            AnimationCurve size, float gravity = 0f)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(false, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.playOnAwake = false;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = capacity;
            main.gravityModifier = gravity;
            main.cullingMode = ParticleSystemCullingMode.AlwaysSimulate;
            var emission = ps.emission;
            emission.enabled = false;
            var emitter = ps.shape;
            emitter.enabled = false;

            if (size != null)
            {
                var scale = ps.sizeOverLifetime;
                scale.enabled = true;
                scale.size = new ParticleSystem.MinMaxCurve(1f, size);
            }

            var renderer = go.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = Resources.Load<Material>("Effect/CleaningParticles");
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            renderer.renderMode = shape == Shape.Ring
                ? ParticleSystemRenderMode.HorizontalBillboard : ParticleSystemRenderMode.Billboard;
            if (shape == Shape.Smile) renderer.sortingOrder = 2;
            var properties = new MaterialPropertyBlock();
            properties.SetFloat("_Shape", (int)shape);
            renderer.SetPropertyBlock(properties);

            var gradient = new Gradient();
            float fadeStart = shape == Shape.Smile ? 0.72f : 0.32f;
            gradient.SetKeys(
                new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(1f, fadeStart), new GradientAlphaKey(0f, 1f) });
            var tint = ps.colorOverLifetime;
            tint.enabled = true;
            tint.color = gradient;
            ps.Play(false);
            return ps;
        }

        public static void Emit(ParticleSystem ps, Vector3 position, Vector3 velocity,
            float size, float lifetime, Color color, float rotation = 0f)
        {
            ps.Emit(new ParticleSystem.EmitParams
            {
                position = position,
                velocity = velocity,
                startSize = size * SizeMultiplier,
                startLifetime = lifetime,
                startColor = color,
                rotation = rotation
            }, 1);
        }
    }
}
