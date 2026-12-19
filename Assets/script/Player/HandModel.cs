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
    /// 손 기준(손가락 = +Z, 손등 = +Y)에서 손가락 마디선 앞쪽은 X축으로 말아 쥐고,
    /// 엄지는 손바닥 쪽으로 접는다. 비율은 Clean Bloom 장갑 모델(Hand.fbx)을 재서 정함.
    /// </summary>
    public class HandRig
    {
        public readonly Transform pivot;

        // 손 길이(손가락 끝~손목 커프) 대비 비율
        const float FingerLen = 0.25f;   // 손가락 길이
        const float PalmHalf = 0.21f;    // 손바닥 반폭(이보다 바깥 = 엄지)
        const float ThumbBand = 0.12f;   // 엄지가 완전히 접히는 데까지의 폭
        const float ThumbFrom = 0.64f;   // 손가락 끝에서 이만큼 뒤까지만 엄지로 봄

        readonly List<Part> parts = new List<Part>();
        readonly int thumbSign;
        readonly float zKnuckle, yKnuckle, fingerLen, palmHalf, thumbBand, zThumbEnd;
        float lastCurl = float.NaN;

        class Part
        {
            public Mesh mesh;
            public Matrix4x4 toPivot, fromPivot;
            public Vector3[] p0, n0, outV, outN;
        }

        public HandRig(Transform pivot, GameObject model, float handLength, float tipForward, int thumbSign)
        {
            this.pivot = pivot;
            this.thumbSign = thumbSign;
            fingerLen = FingerLen * handLength;
            palmHalf = PalmHalf * handLength;
            thumbBand = ThumbBand * handLength;
            zKnuckle = tipForward - fingerLen;
            zThumbEnd = tipForward - ThumbFrom * handLength;

            var pivotInv = pivot.worldToLocalMatrix;
            float ySum = 0f; int yN = 0;
            foreach (var mf in model.GetComponentsInChildren<MeshFilter>(true))
            {
                if (mf.sharedMesh == null || !mf.sharedMesh.isReadable) continue;
                var mesh = Object.Instantiate(mf.sharedMesh); // 원본 에셋은 건드리지 않음
                mesh.name = mf.sharedMesh.name + "_Rig";
                mesh.MarkDynamic();
                mf.sharedMesh = mesh;
                var part = new Part { mesh = mesh };
                part.toPivot = pivotInv * mf.transform.localToWorldMatrix;
                part.fromPivot = part.toPivot.inverse;
                var vs = mesh.vertices;
                var ns = mesh.normals;
                part.p0 = new Vector3[vs.Length];
                part.n0 = new Vector3[vs.Length];
                for (int i = 0; i < vs.Length; i++)
                {
                    part.p0[i] = part.toPivot.MultiplyPoint3x4(vs[i]);
                    part.n0[i] = ns != null && ns.Length == vs.Length ? part.toPivot.MultiplyVector(ns[i]).normalized : Vector3.up;
                    var p = part.p0[i];
                    if (Mathf.Abs(p.z - zKnuckle) < fingerLen * 0.3f && Mathf.Abs(p.x) < palmHalf) { ySum += p.y; yN++; }
                }
                part.outV = new Vector3[vs.Length];
                part.outN = new Vector3[vs.Length];
                parts.Add(part);
            }
            yKnuckle = yN > 0 ? ySum / yN : 0f;
        }

        /// <param name="fingerDeg">손가락이 접히는 전체 각도(도)</param>
        /// <param name="thumbDeg">엄지가 접히는 각도(도)</param>
        public void SetCurl(float fingerDeg, float thumbDeg)
        {
            float key = fingerDeg * 1000f + thumbDeg;
            if (!float.IsNaN(lastCurl) && Mathf.Abs(key - lastCurl) < 0.3f) return;
            lastCurl = key;

            foreach (var part in parts)
            {
                for (int i = 0; i < part.p0.Length; i++)
                {
                    Vector3 p = part.p0[i];
                    Vector3 n = part.n0[i];
                    float side = p.x * thumbSign;

                    if (side > palmHalf && p.z > zThumbEnd)
                    {
                        // 엄지: 손바닥 쪽(아래)으로 접기
                        float w = Mathf.Clamp01((side - palmHalf) / thumbBand);
                        var q = Quaternion.AngleAxis(-thumbSign * thumbDeg * w, Vector3.forward);
                        var c = new Vector3(thumbSign * palmHalf, yKnuckle, 0f);
                        p = c + q * (p - c);
                        n = q * n;
                    }
                    else if (p.z > zKnuckle)
                    {
                        // 손가락: 마디선부터 끝으로 갈수록 더 말림
                        float w = Mathf.Clamp01((p.z - zKnuckle) / fingerLen);
                        var q = Quaternion.AngleAxis(fingerDeg * w, Vector3.right);
                        var c = new Vector3(0f, yKnuckle, zKnuckle);
                        p = c + q * (p - c);
                        n = q * n;
                    }
                    part.outV[i] = part.fromPivot.MultiplyPoint3x4(p);
                    part.outN[i] = part.fromPivot.MultiplyVector(n).normalized;
                }
                part.mesh.vertices = part.outV;
                part.mesh.normals = part.outN;
                part.mesh.RecalculateBounds();
            }
        }
    }
}
