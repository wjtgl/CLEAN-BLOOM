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
        readonly Transform index, middle, ring, pinky, thumb;
        readonly Material glove;
        string state;
        float blend;
        readonly Pose[] sampled;

        public Transform Right { get; }
        public Transform Left { get; }

        // BloomHands의 Grip.R 기준. FBX의 100배 스케일은 제외하고 미터 단위로 맞춘다.
        public Pose CupGrip => new Pose(
            Right.position + Right.rotation * new Vector3(.006f, .002f, -.013f),
            Right.rotation * Quaternion.LookRotation(Vector3.down, new Vector3(1f, 0f, .045f)));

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
            var palm = Right.Find("Palm.R");
            index = palm.Find("Index1.R");
            middle = palm.Find("Middle1.R");
            ring = palm.Find("Ring1.R");
            pinky = palm.Find("Pinky1.R");
            thumb = palm.Find("Thumb1.R");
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
                    {
                        previous[i] = sampled[i];
                        // 줍기를 취소할 때도 실제로 뻗은 위치에서부터 손을 거둔다.
                        if (state == "Collect" && bones[i] == Right) previous[i].position = Right.localPosition;
                    }
                    blend = 0f;
                }
                else blend = 1f;
                state = next;
            }
            var clip = clips[state];
            clip.SampleAnimation(model, Mathf.Clamp01(phase) * clip.length);
            if (state == "Collect") FitCupFingers(phase);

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

        // Collect의 좁은 주먹을 지름 64mm인 컵에 맞춘다. 엄지가 먼저 벌어지고 나머지 손가락이 감긴다.
        void FitCupFingers(float p)
        {
            float fingers = Mathf.SmoothStep(0f, 1f, Mathf.Min((p - .32f) / .1f, (.82f - p) / .1f));
            float opposition = Mathf.SmoothStep(0f, 1f, Mathf.Min((p - .24f) / .11f, (.87f - p) / .08f));
            Vector3 axis = Right.right;
            OpenFinger(index, fingers, 10, 21, 21);
            OpenFinger(middle, fingers, 8, 19, 19);
            OpenFinger(ring, fingers, 5, 17, 23);
            OpenFinger(pinky, fingers, 11, 24, 20);
            OpenFinger(thumb, opposition, -14, -9, 0);

            void OpenFinger(Transform root, float weight, float first, float second, float third)
            {
                if (weight <= 0) return;
                var joint = root.GetChild(0);
                root.Rotate(axis, first * weight, Space.World);
                joint.Rotate(axis, second * weight, Space.World);
                joint.GetChild(0).Rotate(axis, third * weight, Space.World);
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
