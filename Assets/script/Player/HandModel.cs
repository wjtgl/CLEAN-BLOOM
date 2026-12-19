using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace CleanBloom
{
    /// <summary>Blender에서 스킨을 입힌 양손. 두 손과 손가락을 같은 클립 시간에 평가한다.</summary>
    sealed class HandModel
    {
        const string Path = "Models/FirstPerson/BloomHands";
        readonly Dictionary<string, AnimationClip> clips = new();
        readonly GameObject model;
        readonly Transform[] bones;
        readonly Pose[] previous;
        readonly Transform sleeve;
        readonly Material glove;
        string state;
        float blend;
        readonly Pose[] sampled;

        public Transform Right { get; }
        public Transform Left { get; }

        public HandModel(Transform parent, Shader shader)
        {
            model = Object.Instantiate(Resources.Load<GameObject>(Path), parent, false);
            model.name = "BloomHands";
            if (model.TryGetComponent<Animator>(out var animator)) animator.enabled = false;
            foreach (var clip in Resources.LoadAll<AnimationClip>(Path)) clips[clip.name] = clip;
            var root = model.transform.Find("Bloom Rig");
            Right = root.Find("Grip.R");
            Left = root.Find("Grip.L");
            sleeve = Right.Find("Sleeve.R");
            bones = root.GetComponentsInChildren<Transform>();
            previous = new Pose[bones.Length];
            sampled = new Pose[bones.Length];

            glove = new Material(shader) { name = "Daisy Glove", color = Color.white };
            glove.mainTexture = Resources.Load<Texture2D>("Models/Hand/Hand_BaseColor");
            glove.SetFloat("_Smoothness", .29f);
            foreach (var r in model.GetComponentsInChildren<SkinnedMeshRenderer>())
            {
                r.sharedMaterial = glove;
                r.shadowCastingMode = ShadowCastingMode.Off;
                r.receiveShadows = false;
                r.updateWhenOffscreen = true;
            }

            // 첫 프레임 전에 이미 손잡이를 쥔 자세로 시작한다.
            Sample("Carry", 0f, 0f);
        }

        public void Sample(string next, float phase, float dt)
        {
            if (state != next)
            {
                if (state != null)
                {
                    for (int i = 0; i < bones.Length; i++)
                        previous[i] = sampled[i];
                    blend = 0f;
                }
                else blend = 1f;
                state = next;
            }
            var clip = clips[state];
            clip.SampleAnimation(model, Mathf.Clamp01(phase) * clip.length);

            blend = Mathf.Min(1f, blend + dt / .15f);
            float t = Mathf.SmoothStep(0f, 1f, blend);
            for (int i = 0; i < bones.Length; i++)
            {
                var bone = bones[i];
                if (blend < 1f)
                    bone.SetLocalPositionAndRotation(
                        Vector3.Lerp(previous[i].position, bone.localPosition, t),
                        Quaternion.Slerp(previous[i].rotation, bone.localRotation, t));
                sampled[i] = new Pose(bone.localPosition, bone.localRotation);
            }
        }

        // 손잡이는 오른손 엄지 방향과 나란하다. 소매는 손목을 돌려도 팔꿈치 쪽을 향한다.
        public void MatchGrip(Vector3 axis)
        {
            Quaternion correction = Quaternion.FromToRotation(Right.right, axis);
            Quaternion sleeveRotation = sleeve.rotation;
            Right.rotation = correction * Right.rotation;
            sleeve.rotation = sleeveRotation;
        }

        public void Dispose() => Object.Destroy(glove);
    }
}
