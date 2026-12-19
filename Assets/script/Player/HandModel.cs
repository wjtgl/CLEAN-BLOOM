using System.Collections.Generic;
using UnityEngine;

namespace CleanBloom
{
    /// <summary>
    /// 손 모델(Art/Resources/Models/Hand/Hand.fbx + Hand_BaseColor.png)을 ToolHolder의 손 자리에 붙인다.
    /// 모델이 어느 축으로 들어와도 텍스처 UV(장갑·소매·주름 커프 위치)를 보고
    /// 손가락 = 앞(+Z), 손등 = 위(+Y), 오른손(엄지 = 왼쪽)이 되도록 스스로 맞춘다.
    /// 모델이 없거나 메시를 읽을 수 없으면 null을 돌려주고, 예전 도형 손을 그대로 쓴다.
    /// </summary>
    public static class HandModel
    {
        public const string ModelPath = "Models/Hand/Hand";
        public const string TexturePath = "Models/Hand/Hand_BaseColor";

        /// <param name="hand">예전 도형 손(이 아래에 붙이고, 도형은 숨김)</param>
        /// <param name="handLength">손가락 끝 ~ 손목 주름 커프 길이(m)</param>
        /// <param name="tipForward">손가락 끝이 놓일 손 기준 앞쪽 거리(m)</param>
        public static HandRig Attach(GameObject hand, float handLength, float tipForward)
        {
            if (hand == null) return null;
            var prefab = Resources.Load<GameObject>(ModelPath);
            if (prefab == null) return null;

            var pivot = new GameObject("HandModel").transform;
            pivot.SetParent(hand.transform, false);
            var align = new GameObject("Align").transform;
            align.SetParent(pivot, false);
            var model = Object.Instantiate(prefab, align, false);
            model.name = "Hand";

            if (!Fit(pivot, align, model, handLength, tipForward, out int thumbSign))
            {
                Debug.LogWarning("[HandModel] 손 모델 메시를 읽을 수 없어 예전 손을 씁니다. Hand.fbx 를 다시 가져오기(Reimport) 해 주세요.");
                Object.Destroy(pivot.gameObject);
                return null;
            }

            // 재질: 예전 손 재질(URP Lit)을 복사해 텍스처만 바꿈 → 빌드에서도 셰이더가 빠지지 않음
            var oldRenderers = hand.GetComponentsInChildren<Renderer>(true);
            Material baseMat = null;
            foreach (var r in oldRenderers)
                if (!r.transform.IsChildOf(pivot) && r.sharedMaterial != null) { baseMat = r.sharedMaterial; break; }
            var tex = Resources.Load<Texture2D>(TexturePath);
            Material mat = baseMat != null ? new Material(baseMat) : null;
            if (mat != null)
            {
                mat.name = "Hand_Model";
                if (tex != null)
                {
                    mat.mainTexture = tex;
                    if (mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", tex);
                }
                mat.color = Color.white;
                if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", Color.white);
            }

            foreach (var r in model.GetComponentsInChildren<Renderer>(true))
            {
                if (mat != null)
                {
                    var mats = new Material[Mathf.Max(1, r.sharedMaterials.Length)];
                    for (int i = 0; i < mats.Length; i++) mats[i] = mat;
                    r.sharedMaterials = mats;
                }
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                r.receiveShadows = false;
            }
            foreach (var c in model.GetComponentsInChildren<Collider>(true)) Object.Destroy(c);
            SetLayer(pivot, hand.layer);

            // 예전 도형 손은 숨김(손가락 관절은 그대로 남아 있어도 보이지 않음)
            foreach (var r in oldRenderers)
                if (!r.transform.IsChildOf(pivot)) r.enabled = false;
            return new HandRig(pivot, model, handLength, tipForward, thumbSign);
        }

        static bool Fit(Transform pivot, Transform align, GameObject model, float handLength, float tipForward, out int thumbSign)
        {
            thumbSign = -1;
            var glove = new List<Vector3>();
            var sleeve = new List<Vector3>();
            var ruffle = new List<Vector3>();
            var back = new List<Vector3>();
            var palm = new List<Vector3>();

            foreach (var mf in model.GetComponentsInChildren<MeshFilter>(true))
            {
                var mesh = mf.sharedMesh;
                if (mesh == null || !mesh.isReadable) continue;
                var vs = mesh.vertices;
                var uvs = mesh.uv;
                if (uvs == null || uvs.Length != vs.Length) continue;
                for (int i = 0; i < vs.Length; i++)
                {
                    Vector3 p = pivot.InverseTransformPoint(mf.transform.TransformPoint(vs[i]));
                    float u = uvs[i].x, v = uvs[i].y;
                    bool isRuffle = u > 0.64f && u < 0.99f && v > 0.06f && v < 0.26f;
                    if (v < 0.5f && u < 0.76f && !(u > 0.63f && v < 0.26f))
                    {
                        glove.Add(p);
                        if (u < 0.38f) back.Add(p);       // 텍스처 왼쪽 = 손등
                        else if (u > 0.42f) palm.Add(p);  // 오른쪽(점무늬) = 손바닥
                    }
                    else if (isRuffle) ruffle.Add(p);
                    else if (v > 0.52f && u < 0.58f) sleeve.Add(p);
                }
            }
            if (glove.Count < 10 || sleeve.Count < 3 || ruffle.Count < 3 || back.Count < 3 || palm.Count < 3) return false;

            Vector3 fwd = (Mean(glove) - Mean(sleeve)).normalized;
            Vector3 up = Vector3.ProjectOnPlane(Mean(back) - Mean(palm), fwd).normalized;
            if (fwd == Vector3.zero || up == Vector3.zero) return false;

            float tip = float.MinValue;
            foreach (var p in glove) tip = Mathf.Max(tip, Vector3.Dot(p, fwd));
            float wrist = 0f;
            foreach (var p in ruffle) wrist += Vector3.Dot(p, fwd);
            wrist /= ruffle.Count;
            float len = tip - wrist;
            if (len <= 1e-5f) return false;

            // 손가락 끝 중심(앞쪽 12%)을 기준점으로
            Vector3 tipCenter = Vector3.zero; int n = 0;
            foreach (var p in glove)
                if (Vector3.Dot(p, fwd) > tip - 0.12f * len) { tipCenter += p; n++; }
            tipCenter /= Mathf.Max(1, n);

            // 엄지 쪽 찾기: 손가락~손바닥 구간에서 옆으로 더 튀어나온 쪽
            Vector3 right = Vector3.Cross(up, fwd);
            float maxR = 0f, maxL = 0f;
            foreach (var p in glove)
            {
                float d = Vector3.Dot(p, fwd);
                if (d > tip - 0.15f * len || d < tip - 0.45f * len) continue;
                float x = Vector3.Dot(p - tipCenter, right);
                maxR = Mathf.Max(maxR, x);
                maxL = Mathf.Max(maxL, -x);
            }

            var rot = Quaternion.Inverse(Quaternion.LookRotation(fwd, up));
            float s = handLength / len;
            Vector3 anchor = tipCenter; // 손가락 끝 중심이 손 앞쪽 tipForward 에 오도록
            align.localRotation = rot;
            align.localScale = Vector3.one * s;
            align.localPosition = new Vector3(0f, 0f, tipForward) - rot * (anchor * s);
            // 오른손이 되도록: 엄지가 오른쪽(+X)에 있으면 좌우 뒤집기
            thumbSign = maxR > maxL ? 1 : -1;
            if (maxR > maxL) pivot.localScale = new Vector3(-1f, 1f, 1f);
            return true;
        }

        static Vector3 Mean(List<Vector3> ps)
        {
            Vector3 m = Vector3.zero;
            foreach (var p in ps) m += p;
            return m / Mathf.Max(1, ps.Count);
        }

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
    }
}
