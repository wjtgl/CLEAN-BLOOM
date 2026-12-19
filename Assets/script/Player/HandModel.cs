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

<<<<<<< HEAD
        static void SetLayer(Transform t, int layer)
        {
            t.gameObject.layer = layer;
            foreach (Transform c in t) SetLayer(c, layer);
        }
    }

    /// <summary>
    /// 뼈 없는 손 모델의 손가락을 메시를 직접 휘어서 접는다.
    /// 손가락마다 관절 3개(손가락 뿌리 · 가운데 · 끝마디)를 차례로 접고, 엄지는 손바닥 쪽으로 감싼다.
    /// 관절 위치는 Clean Bloom 장갑 모델(Hand.fbx)을 재서 정함(손 길이 0.24 m, 손가락 끝 +0.09 m 기준, 크기에 맞춰 늘어남).
    /// SetCurl(전체 쥐는 각도, 엄지 각도): 0 = 편 손, 70 = 손잡이를 쥔 손, 90 = 주먹.
    /// </summary>
    public class HandRig
    {
        public readonly Transform pivot;

        const float RefLength = 0.24f, RefTip = 0.09f;
        const float JointMcp = -0.02f, JointPip = 0.03f, JointDip = 0.063f;   // 손가락 뿌리 / 가운데 / 끝마디
        const float Blend = 0.007f, CenterY = 0.002f;
        const float PalmEdge = 0.046f;                                        // 이보다 바깥(엄지 쪽) = 엄지
        const float ThumbPivotX = 0.036f, ThumbPivotZ = -0.078f;
        const float ThumbMinZ = -0.105f, ThumbMaxZ = 0.035f;
        const float PinkyShift = 0.010f;                                      // 새끼손가락은 짧아서 관절이 뒤에 있음

        readonly List<Part> parts = new List<Part>();
        readonly int thumbSign;
        readonly float yc, zMcp, zPip, zDip;
        readonly Vector3 thumbPivot;
        float lastCurl = float.NaN, lastThumb = float.NaN;

        class Part
        {
            public Mesh mesh;
            public Matrix4x4 fromPivot;
            public Vector3[] p0, n0, outV, outN;
            public float[] wMcp, wPip, wDip, wThumb, dz;
        }

        public HandRig(Transform pivot, GameObject model, float handLength, float tipForward, int thumbSign)
        {
            this.pivot = pivot;
            this.thumbSign = thumbSign;
            float s = handLength / RefLength;
            zMcp = JointZ(JointMcp, tipForward, s); zPip = JointZ(JointPip, tipForward, s); zDip = JointZ(JointDip, tipForward, s);
            yc = CenterY * s;
            float blend = Blend * s;
            float edge = PalmEdge * s;
            float thumbMin = JointZ(ThumbMinZ, tipForward, s), thumbMax = JointZ(ThumbMaxZ, tipForward, s);
            thumbPivot = new Vector3(thumbSign * ThumbPivotX * s, 0f, JointZ(ThumbPivotZ, tipForward, s));

            var pivotInv = pivot.worldToLocalMatrix;
            foreach (var mf in model.GetComponentsInChildren<MeshFilter>(true))
            {
                if (mf.sharedMesh == null || !mf.sharedMesh.isReadable) continue;
                var mesh = Object.Instantiate(mf.sharedMesh); // 원본 에셋은 건드리지 않음
                mesh.name = mf.sharedMesh.name + "_Rig";
                mesh.MarkDynamic();
                mf.sharedMesh = mesh;
                var toPivot = pivotInv * mf.transform.localToWorldMatrix;
                var part = new Part { mesh = mesh, fromPivot = toPivot.inverse };
                var vs = mesh.vertices;
                var ns = mesh.normals;
                int n = vs.Length;
                part.p0 = new Vector3[n]; part.n0 = new Vector3[n];
                part.outV = new Vector3[n]; part.outN = new Vector3[n];
                part.wMcp = new float[n]; part.wPip = new float[n]; part.wDip = new float[n];
                part.wThumb = new float[n]; part.dz = new float[n];
                for (int i = 0; i < n; i++)
                {
                    var p = toPivot.MultiplyPoint3x4(vs[i]);
                    part.p0[i] = p;
                    part.n0[i] = ns != null && ns.Length == n ? toPivot.MultiplyVector(ns[i]).normalized : Vector3.up;
                    float side = p.x * thumbSign;   // + = 엄지 쪽
                    float thumbW = Smooth(edge - 0.002f * s, edge + 0.012f * s, side) * (p.z > thumbMin && p.z < thumbMax ? 1f : 0f);
                    float dz = -PinkyShift * s * Smooth(0.022f * s, 0.045f * s, -side);
                    float z = p.z - dz;
                    float finger = 1f - thumbW;
                    part.wThumb[i] = thumbW;
                    part.dz[i] = dz;
                    part.wMcp[i] = Smooth(zMcp - blend, zMcp + blend, z) * finger;
                    part.wPip[i] = Smooth(zPip - blend, zPip + blend, z) * finger;
                    part.wDip[i] = Smooth(zDip - blend, zDip + blend, z) * finger;
                }
                parts.Add(part);
            }
        }

        /// <summary>기준 손(0.24 m, 끝 +0.09)에서 잰 z를 실제 손 크기·위치로 옮김.</summary>
        static float JointZ(float refZ, float tipForward, float s) => tipForward + (refZ - RefTip) * s;

        static float Smooth(float a, float b, float x)
        {
            float t = Mathf.Clamp01((x - a) / (b - a));
            return t * t * (3f - 2f * t);
        }

        /// <param name="curl">손가락 전체를 쥐는 정도(도): 0 편 손 ~ 90 주먹. 관절마다 0.75 / 1.05 / 0.65 배로 나눠 접음</param>
        /// <param name="thumb">엄지를 손바닥 쪽으로 감싸는 각도(도)</param>
        public void SetCurl(float curl, float thumb)
        {
            if (!float.IsNaN(lastCurl) && Mathf.Abs(curl - lastCurl) < 0.25f && Mathf.Abs(thumb - lastThumb) < 0.25f) return;
            lastCurl = curl; lastThumb = thumb;
            float a1 = 0.75f * curl, a2 = 1.05f * curl, a3 = 0.65f * curl;
            var thumbRot = Quaternion.AngleAxis(-thumbSign * 0.55f * thumb, Vector3.up) * Quaternion.AngleAxis(-thumbSign * thumb, Vector3.forward);

            foreach (var part in parts)
            {
                for (int i = 0; i < part.p0.Length; i++)
                {
                    Vector3 p0 = part.p0[i];
                    Vector3 p = p0, n = part.n0[i];
                    float dz = part.dz[i];
                    // 끝마디 → 가운데 → 뿌리 순서로 접어야 앞 관절이 뒤 관절을 따라 움직임
                    Bend(ref p, ref n, zDip + dz, a3 * part.wDip[i]);
                    Bend(ref p, ref n, zPip + dz, a2 * part.wPip[i]);
                    Bend(ref p, ref n, zMcp + dz, a1 * part.wMcp[i]);
                    float tw = part.wThumb[i];
                    if (tw > 0f)
                    {
                        Vector3 tp = thumbPivot + thumbRot * (p0 - thumbPivot);
                        Vector3 tn = thumbRot * part.n0[i];
                        p = Vector3.Lerp(p, tp, tw);
                        n = Vector3.Lerp(n, tn, tw);
                    }
                    part.outV[i] = part.fromPivot.MultiplyPoint3x4(p);
                    part.outN[i] = part.fromPivot.MultiplyVector(n).normalized;
                }
                part.mesh.vertices = part.outV;
                part.mesh.normals = part.outN;
                part.mesh.RecalculateBounds();
            }
        }

        void Bend(ref Vector3 p, ref Vector3 n, float jointZ, float deg)
        {
            if (deg == 0f) return;
            var q = Quaternion.AngleAxis(deg, Vector3.right);
            var c = new Vector3(0f, yc, jointZ);
            p = c + q * (p - c);
            n = q * n;
        }
=======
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
>>>>>>> 2ae6368f0ac12dfb0e05c157bb151e4aa6abb6b9
    }
}
