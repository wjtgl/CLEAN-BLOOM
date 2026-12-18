using System.Collections;
using UnityEngine;
using static CleanBloom.CleaningParticles;

namespace CleanBloom
{
    /// <summary>청소가 끝난 자리에서 이모티콘과 별빛을 띄운다.</summary>
    public sealed class CleanFinishEffect
    {
        static readonly Color Mint = new Color(0.19f, 1f, 0.8f);
        static readonly Color Gold = new Color(1f, 0.78f, 0.19f);
        readonly ParticleSystem smile, stars, ring;

        public CleanFinishEffect(Transform parent)
        {
            smile = Create(parent, "CleanSmile", Shape.Smile, 4, new AnimationCurve(
                new Keyframe(0f, 0.1f), new Keyframe(0.15f, 1.18f),
                new Keyframe(0.28f, 1f), new Keyframe(0.8f, 1f), new Keyframe(1f, 0.75f)));
            stars = Create(parent, "FloorSparkles", Shape.Star, 256, new AnimationCurve(
                new Keyframe(0, 0), new Keyframe(0.32f, 1), new Keyframe(1, 0)));
            ring = Create(parent, "CleanRipple", Shape.Ring, 4, AnimationCurve.EaseInOut(0, 0.25f, 1, 1));
        }

        public void Play(Interactable item, Transform view)
        {
            Vector3 origin = item.transform.position;
            if (item is Furnace) origin += Vector3.up * 1.04f - view.forward * 0.48f;
            // 아래를 볼 때도 조준점 위로 올라오도록 카메라의 위쪽 방향을 사용한다.
            Vector3 lift = view.up + 0.45f * Vector3.up;
            Emit(smile, origin + lift * 0.17f, lift * 0.30f, 0.23f, 1.08f, Color.white);
            if (item is Furnace) return;

            Vector3 floor = new Vector3(origin.x, 0.012f, origin.z);
            Emit(ring, floor, Vector3.zero, 1.34f, 0.6f, Mint);
            for (int i = 0; i < 14; i++)
            {
                float angle = i * (2 * Mathf.PI / 14);
                Vector3 dir = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
                Vector3 start = floor + dir * Random.Range(0.12f, 0.35f) + Vector3.up * 0.06f;
                Twinkle(start, dir * 0.28f + Vector3.up * Random.Range(0.06f, 0.35f), Random.Range(0.5f, 0.95f));
            }
        }

        void Twinkle(Vector3 start, Vector3 velocity, float lifetime)
        {
            Emit(stars, start, velocity, Random.Range(0.085f, 0.20f), lifetime,
                Random.value < 0.5f ? Mint : Gold, Random.Range(-25f, 25f));
        }

        // 마지막 얼룩을 지우면 바닥 전체를 훑고 결과 화면이 열리기 전에 끝낸다.
        public IEnumerator SweepFloor()
        {
            var floor = GameObject.Find("Environment/Floor");
            if (floor == null || !floor.TryGetComponent<Renderer>(out var renderer)) yield break;
            Bounds bounds = renderer.bounds;
            int emitted = 0;
            const int count = 320;
            for (float t = 0f; emitted < count; t += Time.deltaTime)
            {
                int target = Mathf.Min(count, (int)(count * t / 0.85f));
                while (emitted < target)
                {
                    float x = Mathf.Lerp(bounds.min.x, bounds.max.x, (float)emitted++ / count);
                    float z = Random.Range(bounds.min.z, bounds.max.z);
                    Twinkle(new Vector3(x, bounds.max.y + 0.07f, z), Vector3.up * 0.12f, Random.Range(0.32f, 0.53f));
                }
                yield return null;
            }
        }
    }
}
