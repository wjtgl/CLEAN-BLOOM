using UnityEngine;
using static CleanBloom.CleaningParticles;

namespace CleanBloom
{
    /// <summary>걸레 패드를 얼룩 위로 뻗어 쓸고, 바닥에 닿은 경로를 따라 먼지를 일으킨다.</summary>
    public sealed class MopWipeEffect
    {
        readonly Transform grip, pad;
        readonly Pose padHome;
        readonly Vector3 padScale;
        readonly ParticleSystem clouds, flecks;
        Renderer surface;
        Vector3 right, contact;
        Quaternion flatRotation;
        float halfHeight, extension, swept;

        public MopWipeEffect(GameObject mop)
        {
            grip = mop.transform;
            pad = mop.GetComponentInChildren<EquipmentVisual>(true)?.transform;
            if (pad == null) return;

            padHome = new Pose(pad.localPosition, pad.localRotation);
            padScale = pad.localScale;
            clouds = Create(grip.parent, "MopDust", Shape.Dust, 48, new AnimationCurve(
                new Keyframe(0, 0.25f), new Keyframe(0.42f, 0.9f), new Keyframe(1, 1.25f)));
            flecks = Create(grip.parent, "DustFlecks", Shape.Dust, 96,
                AnimationCurve.Linear(0, 1, 1, 0.35f), 0.55f);
        }

        public void WipeAt(Stain stain, Transform view, float phase)
        {
            if (pad == null || Time.deltaTime <= 0f) return;
            if (surface == null)
            {
                surface = stain.GetComponentInChildren<Renderer>();
                if (surface == null) return;
                halfHeight = .016f * padScale.y; // Blender 패드 원점에서 바닥까지의 거리
                // 작업 중 시점을 돌려도 쓸고 있던 방향과 얼룩 위치를 유지한다.
                right = Vector3.ProjectOnPlane(view.right, Vector3.up).normalized;
            }

            Vector3 forward = Vector3.Cross(right, Vector3.up);
            Vector3 previous = contact;
            if (stain.HasRelief)
                contact = stain.StrokeContact;
            else
            {
                var bounds = surface.bounds;
                Vector3 stroke = right * (0.78f * Mathf.Sin(phase))
                               + forward * (0.38f * Mathf.Sin(phase * 0.55f));
                contact = bounds.center + Vector3.Scale(bounds.extents, stroke);
                contact.y = bounds.max.y + 0.002f;
            }
            flatRotation = Quaternion.LookRotation(forward) * Quaternion.Euler(0, 12f * Mathf.Cos(phase), 0);

            bool onFloor = extension >= 1f;
            extension = Mathf.MoveTowards(extension, 1f, Time.deltaTime / 0.18f);
            PositionMop();
            if (onFloor) SweepDust(previous, contact);
        }

        void PositionMop()
        {
            float t = Mathf.SmoothStep(0f, 1f, extension);
            Vector3 center = contact + Vector3.up * halfHeight;
            pad.SetPositionAndRotation(Vector3.Lerp(grip.TransformPoint(padHome.position), center, t),
                Quaternion.Slerp(grip.rotation * padHome.rotation, flatRotation, t));
            // 멀리 뻗은 패드가 조준점에 가리지 않게 가로와 세로만 넓힌다.
            pad.localScale = Vector3.Scale(padScale, new Vector3(1f + .36f * t, 1f, 1f + .3f * t));
        }

        void SweepDust(Vector3 from, Vector3 to)
        {
            // 패드가 일정 거리를 쓸 때마다 먼지를 낸다. 방향을 바꿀 때는 자연스럽게 줄어든다.
            const float spacing = 0.055f;
            Vector3 motion = to - from;
            float distance = motion.magnitude;
            swept += distance;
            if (swept < spacing) return;
            Vector3 direction = motion / distance;
            Vector3 side = Vector3.Cross(direction, Vector3.up);
            while (swept >= spacing)
            {
                swept -= spacing;
                Vector3 start = to - direction * swept + side * Random.Range(-0.075f, 0.075f) + Vector3.up * 0.025f;
                Vector3 drift = direction * Random.Range(0.18f, 0.42f) + side * Random.Range(-0.35f, 0.35f);
                Emit(clouds, start, drift + Vector3.up * Random.Range(0.22f, 0.44f),
                    Random.Range(0.10f, 0.19f), Random.Range(0.34f, 0.56f),
                    Color.Lerp(new Color(0.69f, 0.48f, 0.27f, 0.65f), new Color(1f, 0.9f, 0.7f, 0.78f), Random.value),
                    Random.Range(-35f, 35f));
                for (int i = 0; i < 2; i++)
                    Emit(flecks, start, drift * 1.8f + Vector3.up * Random.Range(0.65f, 1.16f),
                        Random.Range(0.012f, 0.032f), 0.34f, new Color(0.53f, 0.34f, 0.18f), Random.Range(0, 360));
            }
        }

        public void Stop(bool immediate)
        {
            if (extension <= 0f) return;
            surface = null;
            swept = 0f;
            extension = immediate ? 0f : Mathf.MoveTowards(extension, 0f, Time.deltaTime / 0.16f);
            if (extension > 0f)
            {
                PositionMop();
                return;
            }
            pad.SetLocalPositionAndRotation(padHome.position, padHome.rotation);
            pad.localScale = padScale;
        }
    }
}
