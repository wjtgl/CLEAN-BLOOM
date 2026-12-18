using UnityEngine;

namespace CleanBloom
{
    /// <summary>분사 작업 동안 현재 노즐 끝에서 얼룩까지 물방울을 뿌린다.</summary>
    public sealed class WaterSprayEffect
    {
        readonly ParticleSystem drops;
        readonly Transform nozzle;

        public WaterSprayEffect(GameObject sprayer)
        {
            // 장착된 강화 단계의 노즐 길이와 물통 색을 사용한다.
            Material water = null;
            foreach (var part in sprayer.GetComponentsInChildren<EquipmentVisual>())
            {
                var model = part.GetComponentInChildren<MeshRenderer>();
                if (model == null) continue;
                if (part.type == UpgradeType.Nozzle) nozzle = model.transform;
                if (part.type == UpgradeType.WaterTank) water = model.sharedMaterial;
            }
            if (nozzle == null || water == null) return;

            var go = new GameObject("WaterSpray");
            go.transform.SetParent(sprayer.transform, false);
            drops = go.AddComponent<ParticleSystem>();
            drops.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = drops.main;
            main.playOnAwake = false;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.gravityModifier = 1f;
            main.startSize = new ParticleSystem.MinMaxCurve(0.01f, 0.022f);
            var emission = drops.emission;
            emission.rateOverTime = 110f;
            var shape = drops.shape;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.radius = 0.005f;
            shape.angle = 3f;

            var renderer = go.GetComponent<ParticleSystemRenderer>();
            renderer.renderMode = ParticleSystemRenderMode.Mesh;
            renderer.mesh = Resources.GetBuiltinResource<Mesh>("Sphere.fbx");
            renderer.sharedMaterial = water;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        public void SprayAt(Vector3 target)
        {
            if (drops == null || nozzle == null) return;
            Vector3 tip = nozzle.TransformPoint(Vector3.forward * 0.5f);
            Vector3 delta = target - tip;
            float flightTime = Mathf.Max(0.05f, delta.magnitude / 8f);
            // 중력으로 떨어지는 거리만큼 위를 향해 쏜다.
            Vector3 velocity = delta / flightTime - Physics.gravity * (0.5f * flightTime);
            drops.transform.SetPositionAndRotation(tip, Quaternion.LookRotation(velocity));
            var main = drops.main;
            main.startLifetime = flightTime;
            main.startSpeed = velocity.magnitude;
            if (!drops.isPlaying) drops.Play();
        }

        public void Stop()
        {
            if (drops != null && drops.isPlaying)
                drops.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        }
    }
}
