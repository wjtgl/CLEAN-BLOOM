using System.Collections.Generic;
using UnityEngine;
using static CleanBloom.CleaningParticles;

namespace CleanBloom
{
    /// <summary>노즐에서 퍼지는 물방울과 안개, 얼룩 표면에서 튀는 물과 잔물결.</summary>
    public sealed class WaterSprayEffect
    {
        readonly ParticleSystem drops, mist, splash, ripples;
        readonly Transform nozzle;
        readonly Queue<(float time, Vector3 point)> impacts = new Queue<(float, Vector3)>();
        Renderer surface;
        float budget, nextRipple;
        int sequence;

        public WaterSprayEffect(GameObject sprayer)
        {
            foreach (var part in sprayer.GetComponentsInChildren<EquipmentVisual>())
            {
                if (part.type != UpgradeType.Nozzle) continue;
                var model = part.GetComponentInChildren<MeshRenderer>();
                if (model != null) nozzle = model.transform;
            }
            if (nozzle == null) return;

            // 도구를 바꿔도 이미 바닥에 튄 물은 제자리에서 사라진다.
            var parent = sprayer.transform.parent;
            drops = Create(parent, "SprayDrops", Shape.Drop, 192, null, 1f);
            var streaks = drops.GetComponent<ParticleSystemRenderer>();
            streaks.renderMode = ParticleSystemRenderMode.Stretch;
            streaks.velocityScale = 0.006f;
            streaks.lengthScale = 1f;
            mist = Create(parent, "SprayMist", Shape.Mist, 48, AnimationCurve.Linear(0, 0.12f, 1, 1));
            splash = Create(parent, "WaterSplash", Shape.Drop, 96, AnimationCurve.Linear(0, 1, 1, 0.4f), 1f);
            ripples = Create(parent, "WaterRipples", Shape.Ring, 12, AnimationCurve.EaseInOut(0, 0.15f, 1, 1));
        }

        public void SprayAt(Interactable stain)
        {
            if (nozzle == null || Time.deltaTime <= 0f) return;
            if (surface == null) surface = stain.GetComponentInChildren<Renderer>();
            if (surface == null) return;

            var bounds = surface.bounds;
            Vector3 center = bounds.center + Vector3.up * (bounds.extents.y + 0.005f);
            Vector3 tip = nozzle.TransformPoint(Vector3.forward * 0.5f);
            float distance = Vector3.Distance(tip, center);
            float flight = Mathf.Max(0.06f, distance / 8.5f);
            // 얼룩이 줄어들면 분사 범위도 표면 안으로 좁힌다.
            float radius = Mathf.Min(distance * 0.20f, Mathf.Min(bounds.extents.x, bounds.extents.z) * 0.86f);
            float rate = 420f + 95f * Mathf.Sin(Time.time * 18f);
            budget += Mathf.Min(Time.deltaTime, 0.05f) * rate;
            while (budget >= 1f)
            {
                budget--;
                // 한 프레임에 여러 방울을 뿌려도 물줄기에 빈 구간이 생기지 않게 한다.
                float age = budget / rate;
                Vector2 spot = Random.insideUnitCircle * radius;
                Vector3 point = center + new Vector3(spot.x, 0f, spot.y);
                Vector3 velocity = (point - tip) / flight - Physics.gravity * (0.5f * flight);
                Vector3 start = tip + (velocity + 0.5f * Physics.gravity * age) * age;
                Color tint = Color.Lerp(new Color(0.08f, 0.62f, 1f, 0.92f), Color.white, Random.value);
                Emit(drops, start, velocity + Physics.gravity * age, Random.Range(0.005f, 0.017f), flight - age, tint);
                if (++sequence % 5 != 0) continue;

                Emit(mist, tip, (point - tip) / flight, Random.Range(0.31f, 0.5f), flight,
                    new Color(0.26f, 0.78f, 1f, 0.32f));
                impacts.Enqueue((Time.time + flight - age, point));
            }

            // 물방울이 실제로 도착하는 시각과 위치에 맞춰 물보라를 낸다.
            while (impacts.Count > 0 && impacts.Peek().time <= Time.time)
            {
                Vector3 hit = impacts.Dequeue().point;
                Vector2 side = Random.insideUnitCircle * 0.9f;
                float up = Random.Range(0.7f, 1.75f);
                Emit(splash, hit, new Vector3(side.x, up, side.y), Random.Range(0.014f, 0.037f),
                    2f * up / Mathf.Max(1f, -Physics.gravity.y), new Color(0.32f, 0.84f, 1f));
                if (Time.time < nextRipple) continue;
                nextRipple = Time.time + 0.095f;
                Emit(ripples, hit, Vector3.zero, Random.Range(0.16f, 0.29f), 0.28f, Color.white);
            }
        }

        public void Stop()
        {
            if (surface == null) return;
            surface = null;
            impacts.Clear();
            budget = nextRipple = 0f;
            drops.Clear(false);
            mist.Clear(false);
        }
    }
}
