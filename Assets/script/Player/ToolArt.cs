using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace CleanBloom
{
    /// <summary>단계별 3D 소품을 기존 업그레이드 단계에 연결한다. 모든 도구의 원점은 손이 쥐는 지점이다.</summary>
    sealed class ToolArt
    {
        readonly List<(Material mat, Color clean)> cloth = new();
        readonly List<(Renderer part, Material material, ShadowCastingMode shadows, bool receive)> cupParts = new();
        readonly Dictionary<(Color color, Texture texture), Material> palette = new();
        readonly List<Mesh> meshes = new();
        readonly Shader shader;
        readonly Transform bag, stick, handle;
        readonly EquipmentVisual mopHead, nozzle;
        readonly Transform[] tips = new Transform[3], triggers = new Transform[3];
        readonly GameObject[] grips = new GameObject[3];
        readonly float[] joints = new float[3], gripEnds = new float[3];
        readonly PlayerEquipment equipment;
        float fill, lastDirt = -1, swing, speed;
        public Transform Mouth { get; }
        public Transform Pad => mopHead.transform;
        public Transform Tip => tips[nozzle.CurrentLevel];

        public ToolArt(GameObject sack, GameObject mop, GameObject spray, PlayerEquipment eq, Shader viewShader)
        {
            equipment = eq;
            shader = viewShader;
            ArtKit.UseTemplateFrom(sack);
            var body = Mount(sack, UpgradeType.Bag, PropModels.BagKey);
            mopHead = Mount(mop, UpgradeType.Mop, PropModels.MopKey);
            var tank = Mount(spray, UpgradeType.WaterTank, PropModels.SprayKey);
            nozzle = Mount(spray, UpgradeType.Nozzle, PropModels.SprayKey);

            Transform knot = sack.transform.Find("Knot");
            if (knot) knot.gameObject.SetActive(false);
            bag = body.transform;
            Mouth = ArtKit.Group("Opening", bag, new Vector3(.04f, -.035f, 0));
            fill = Fill;
            Pad.SetLocalPositionAndRotation(new Vector3(-.067f, -.144f, .298f), Quaternion.Euler(-31, -13, -8));
            stick = mop.transform.Find("Stick");
            Finish(stick.GetComponent<Renderer>(), Paint(PropModels.StickColor));
            handle = ArtKit.Group("Grip", mop.transform);
            for (int i = 0; i < 3; i++)
            {
                BuildBag(i, body.levelObjects[i].transform);
                BuildMop(i, mopHead.levelObjects[i].transform);
                BuildSprayer(i, tank.levelObjects[i].transform, nozzle.levelObjects[i].transform);
            }

            // 물통과 노즐 사이에 손이 감싸는 목을 두어 서로 다른 단계도 맞물리게 한다.
            Collar("Grip", 0, .032f, .08f, ArtKit.Mint);
            Collar("TankRing", -.038f, .063f, .012f, ArtKit.Yellow);
            Collar("NozzleRing", .022f, .061f, .01f, ArtKit.Mint);
            void Collar(string name, float y, float diameter, float height, Color color)
            {
                var ring = ArtKit.Part(PrimitiveType.Cylinder, name, spray.transform, Vector3.up * y,
                    new Vector3(diameter, height, diameter), color, default, false);
                Finish(ring.GetComponent<Renderer>(), Paint(color));
            }
        }

        float Fill => equipment ? equipment.BagCount / (float)Mathf.Max(1,equipment.BagCapacity) : 0;

        // 소품의 UV와 원본 색상 맵을 손과 같은 FirstPerson 셰이더로 그린다.
        MeshFilter Part(string key, string name, Transform root, System.Func<Vector3, bool> keep,
            Vector3 origin, float scale)
        {
            var go = PropModels.Part(key, name, root, keep, origin, scale, false);
            if (!go) throw new MissingReferenceException($"Missing tool model {key}/{name}");
            var renderer = go.GetComponent<MeshRenderer>();
            var mat = renderer.sharedMaterial;
            Finish(renderer, Paint(mat.color, mat.mainTexture));
            var filter = go.GetComponent<MeshFilter>();
            meshes.Add(filter.sharedMesh);
            return filter;
        }

        void BuildBag(int i, Transform root)
        {
            var model = Part(PropModels.BagKey(i), "Sack", root, null, PropModels.BagGrip[i], PropModels.BagScale);
            model.transform.localRotation = Quaternion.Euler(0, 158, 0);
            // 손 안의 매듭만 가늘게 조이고 몸통은 원본 크기로 유지한다.
            var mesh = model.sharedMesh;
            var vertices = mesh.vertices;
            for (int n = 0; n < vertices.Length; n++)
            {
                var v = vertices[n];
                float radius = new Vector2(v.x, v.z).magnitude;
                if (radius <= .019f) continue;
                float weight = Mathf.SmoothStep(1, 0, Mathf.InverseLerp(.024f, .075f, Mathf.Abs(v.y)));
                float k = Mathf.Lerp(1, .019f / radius, weight);
                vertices[n] = new Vector3(v.x * k, v.y, v.z * k);
            }
            mesh.vertices = vertices;
            mesh.RecalculateBounds();
        }

        void BuildMop(int i, Transform root)
        {
            string key = PropModels.MopKey(i);
            var top = Part(key, "Handle", handle, p => p.y > PropModels.MopTopCut[i],
                PropModels.MopGrip[i], PropModels.MopGripScale[i]);
            grips[i] = top.gameObject;
            grips[i].SetActive(i == mopHead.CurrentLevel);
            gripEnds[i] = top.sharedMesh.bounds.min.y + .012f;
            top.transform.localRotation = Quaternion.Euler(0, 180, 0);

            var head = Part(key, "Pad", root, p => p.y < PropModels.MopPadCut[i],
                PropModels.MopPadCenter[i], PropModels.MopScale);
            var bounds = head.sharedMesh.bounds;
            float y = -MopWipeEffect.PadBottom - bounds.min.y;
            head.transform.SetLocalPositionAndRotation(Vector3.up * y, Quaternion.Euler(0, 180, 0));
            joints[i] = bounds.max.y + y - .01f;
            // 오염은 패드에만 적용하고 같은 색상 맵을 쓰는 손잡이는 그대로 둔다.
            var renderer = head.GetComponent<MeshRenderer>();
            var mat = new Material(renderer.sharedMaterial);
            renderer.sharedMaterial = mat;
            cloth.Add((mat, mat.color));
        }

        void BuildSprayer(int i, Transform bottle, Transform head)
        {
            string key = PropModels.SprayKey(i);
            float scale = PropModels.SprayScale(i);
            Vector3 origin = PropModels.SprayGrip[i];
            origin.y = PropModels.SprayCut[i];
            bottle.localPosition = Vector3.down * .038f;
            head.localPosition = Vector3.up * .022f;
            Part(key, "Bottle", bottle, p => !PropModels.IsSprayHead(i, p), origin, scale);
            Part(key, "Nozzle", head, p => PropModels.IsSprayHead(i, p) && !PropModels.IsTrigger(i, p), origin, scale);
            var pivot = PropModels.TriggerPivot[i];
            var lever = Part(key, "Trigger", head, p => PropModels.IsSprayHead(i, p) && PropModels.IsTrigger(i, p),
                pivot, scale);
            triggers[i] = lever.transform;
            triggers[i].localPosition = (pivot - origin) * scale;
            tips[i] = ArtKit.Group("Outlet", head, (PropModels.SprayTip[i] - origin) * scale);
        }


        Material Paint(Color c, Texture texture = null)
        {
            if (!palette.TryGetValue((c, texture), out var m))
            {
                m = new Material(shader) { color = c, name = "Tool " + ColorUtility.ToHtmlStringRGB(c) };
                if (texture) m.mainTexture = texture;
                palette.Add((c, texture), m);
            }
            return m;
        }

        static void Finish(Renderer r, Material mat)
        {
            if (mat) r.sharedMaterial = mat;
            r.receiveShadows = false;
            r.shadowCastingMode = ShadowCastingMode.Off;
        }

        static EquipmentVisual Mount(GameObject tool, UpgradeType type, System.Func<int, string> key)
        {
            foreach (var vis in tool.GetComponentsInChildren<EquipmentVisual>(true))
            {
                if (vis.type != type) continue;
                foreach (var old in vis.levelObjects)
                    if (old) { old.SetActive(false); Object.Destroy(old); }
                vis.transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
                vis.levelObjects = new GameObject[3];
                for (int i = 0; i < vis.levelObjects.Length; i++)
                    vis.levelObjects[i] = ArtKit.Group(key(i), vis.transform).gameObject;
                vis.Refresh();
                return vis;
            }
            throw new MissingComponentException("Missing EquipmentVisual " + type);
        }

        public void Receive() => speed = -85f;

        // 손과 같은 깊이로 그려야 컵 앞뒤로 손가락이 나뉘어 보인다.
        public void HoldCup(Transform cup)
        {
            foreach (var part in cup.GetComponentsInChildren<MeshRenderer>())
            {
                var material = part.sharedMaterial;
                cupParts.Add((part, material, part.shadowCastingMode, part.receiveShadows));
                Finish(part, Paint(material.color, material.mainTexture));
            }
        }

        public void ReleaseCup()
        {
            foreach (var (part, material, shadows, receive) in cupParts)
            {
                if (!part) continue;
                part.sharedMaterial = material;
                part.shadowCastingMode = shadows;
                part.receiveShadows = receive;
            }
            cupParts.Clear();
        }

        public void Carry(float dt, float stride, float pitch, float pour)
        {
            // 입구에 무게를 걸어 손을 중심으로만 흔들린다.
            float step = Mathf.Min(dt, .05f);
            speed += ((stride*5f - swing)*68f - speed*10f)*step;
            swing = Mathf.Clamp(swing + speed*step, -14f,14f);
            fill = Mathf.Lerp(fill, Fill, 1-Mathf.Exp(-9*dt));
            bag.localScale = Vector3.one * Mathf.Lerp(.84f, .995f, fill);
            bag.localRotation = Quaternion.Euler(-12 + pitch + pour*118, 4, swing - 7*pour);
        }

        public void Squeeze(float pull) =>
            triggers[nozzle.CurrentLevel].localRotation = Quaternion.Euler(12f * pull, 0, 0);

        public Vector3 FitShaft()
        {
            int level = mopHead.CurrentLevel;
            for (int i = 0; i < grips.Length; i++)
                if (grips[i].activeSelf != (i == level)) grips[i].SetActive(i == level);

            // 패드는 바닥에 평평하게 두고, 손 안의 그립 끝부터 패드의 관절까지만 늘린다.
            Vector3 joint = Pad.TransformPoint(Vector3.up * joints[level]);
            Vector3 axis = (handle.position - joint).normalized;
            Vector3 end = handle.position + axis * gripEnds[level];
            Quaternion tilt = Quaternion.FromToRotation(handle.parent.up, axis) * handle.parent.rotation;
            stick.SetPositionAndRotation((end + joint) * .5f, tilt);
            float diameter = 2 * PropModels.StickRadius;
            stick.localScale = new Vector3(diameter, Vector3.Distance(end, joint) * .5f, diameter);
            handle.rotation = tilt;

            float dirt = equipment ? equipment.MopDirt / (float)Mathf.Max(1,equipment.MopCapacity) : 0;
            if (!Mathf.Approximately(dirt,lastDirt))
            {
                lastDirt = dirt;
                foreach (var part in cloth)
                    part.mat.color = Color.Lerp(part.clean, new Color(.62f,.45f,.3f), dirt*.85f);
            }
            return axis;
        }

        public void Dispose()
        {
            foreach (var mesh in meshes) Object.Destroy(mesh);
            foreach (var part in cloth) Object.Destroy(part.mat);
            foreach (var mat in palette.Values) Object.Destroy(mat);
        }
    }
}
