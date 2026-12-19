using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace CleanBloom
{
    /// <summary>Blender 도구를 기존 업그레이드 단계에 연결한다. 모든 도구의 원점은 손이 쥐는 지점이다.</summary>
    sealed class ToolArt
    {
        const string Root = "Models/FirstPerson/";
        readonly List<(Material mat, Color clean)> cloth = new();
        readonly List<(Renderer part, Material material, ShadowCastingMode shadows, bool receive)> cupParts = new();
        readonly Dictionary<(Color color, Texture texture), Material> palette = new();
        readonly Shader shader;
        readonly Transform bag, trigger, stick, pad, handle, rollerA, rollerB;
        readonly EquipmentVisual nozzle;
        readonly Transform[] tips = new Transform[3];
        readonly PlayerEquipment equipment;
        float fill, lastDirt = -1, swing, speed;
        public Transform Mouth { get; }
        public Transform Tip => tips[nozzle.previewLevel >= 0
            ? Mathf.Clamp(nozzle.previewLevel, 0, 2) : Mathf.Clamp(ShopSystem.Level(UpgradeType.Nozzle), 0, 2)];

        public ToolArt(GameObject sack, GameObject mop, GameObject spray, PlayerEquipment eq, Shader viewShader)
        {
            equipment = eq;
            shader = viewShader;
            ArtKit.UseTemplateFrom(sack);
            var bagModel = Load("Bag", sack);
            var mopModel = Load("Mop", mop);
            var sprayModel = Load("Spray", spray);
            var body = Mount(sack, UpgradeType.Bag, bagModel, "Bag");
            var head = Mount(mop, UpgradeType.Mop, mopModel, "Mop");
            Mount(spray, UpgradeType.WaterTank, sprayModel, "Bottle");
            nozzle = Mount(spray, UpgradeType.Nozzle, sprayModel, "Nozzle");

            Transform knot = sack.transform.Find("Knot");
            if (knot) knot.gameObject.SetActive(false);
            bag = body.transform;
            Mouth = ArtKit.Group("Opening", bag, new Vector3(.068f, -.002f, .004f));
            fill = Fill;
            pad = head.transform;
            pad.SetLocalPositionAndRotation(new Vector3(-.067f, -.144f, .298f), Quaternion.Euler(-31, -13, -8));
            var rollers = head.levelObjects[2].transform;
            rollerA = mopModel.Find("RollerA");
            rollerB = mopModel.Find("RollerB");
            rollerA.SetParent(rollers, false);
            rollerB.SetParent(rollers, false);
            trigger = sprayModel.Find("Trigger");
            trigger.SetParent(spray.transform, false);

            for (int i = 0; i < tips.Length; i++)
            {
                var spout = nozzle.levelObjects[i].transform;
                float length = spout.GetComponent<MeshFilter>().sharedMesh.bounds.max.z;
                tips[i] = ArtKit.Group("Outlet", spout, new Vector3(0, .062f, length));
            }

            Object.Destroy(bagModel.gameObject);
            Object.Destroy(mopModel.gameObject);
            Object.Destroy(sprayModel.gameObject);

            stick = mop.transform.Find("Stick");
            Finish(stick.GetComponent<Renderer>(), Paint(ArtKit.Yellow));
            var grip = ArtKit.Group("Grip", mop.transform);
            ArtKit.Part(PrimitiveType.Cylinder, "Rubber", grip, Vector3.zero,
                new Vector3(.034f,.14f,.034f), ArtKit.Green, default, false);
            ArtKit.Part(PrimitiveType.Sphere, "Cap", grip, Vector3.up*.07f,
                new Vector3(.036f,.029f,.036f), ArtKit.Teal, default, false);
            foreach (int sign in new[]{-1,1})
                ArtKit.Part(PrimitiveType.Cylinder, "Ring", grip, Vector3.up*(.062f*sign),
                    new Vector3(.037f,.009f,.037f), ArtKit.Cream, default, false);
            foreach (var r in grip.GetComponentsInChildren<Renderer>())
                Finish(r, Paint(r.sharedMaterial.color));
            handle = grip;
        }

        float Fill => equipment ? equipment.BagCount / (float)Mathf.Max(1,equipment.BagCapacity) : 0;

        Transform Load(string file, GameObject parent)
        {
            var model = Object.Instantiate(Resources.Load<GameObject>(Root + file), parent.transform, false);
            foreach (var r in model.GetComponentsInChildren<MeshRenderer>())
            {
                var slots = r.sharedMaterials;
                for (int i = 0; i < slots.Length; i++)
                {
                    string label = slots[i].name;
                    if (!ColorUtility.TryParseHtmlString("#" + label.Substring(label.IndexOf('_') + 1), out var c)) continue;
                    var mat = Paint(c);
                    if (label.StartsWith("PAD_"))
                    {
                        mat = new Material(mat);
                        cloth.Add((mat,c));
                    }
                    slots[i] = mat;
                }
                r.sharedMaterials = slots;
                Finish(r, null);
            }
            return model.transform;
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

        static EquipmentVisual Mount(GameObject tool, UpgradeType type, Transform source, string prefix)
        {
            foreach (var vis in tool.GetComponentsInChildren<EquipmentVisual>(true))
            {
                if (vis.type != type) continue;
                foreach (var old in vis.levelObjects)
                    if (old) { old.SetActive(false); Object.Destroy(old); }
                vis.transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
                vis.levelObjects = new GameObject[3];
                for (int i = 0; i < 3; i++)
                {
                    var level = source.Find(prefix+i);
                    level.SetParent(vis.transform, false);
                    vis.levelObjects[i] = level.gameObject;
                }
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

        public void Squeeze(float pull) => trigger.localRotation = Quaternion.Euler(5f + 20f*pull,0,0);

        public Vector3 FitShaft(float stroke)
        {
            Vector3 joint = pad.TransformPoint(Vector3.up*.055f);
            Vector3 axis = (handle.position-joint).normalized;
            Vector3 cap = handle.position + axis*.068f;
            Quaternion tilt = Quaternion.FromToRotation(Vector3.up,axis);
            stick.SetPositionAndRotation((cap+joint)*.5f, tilt);
            stick.localScale = new Vector3(.021f,Vector3.Distance(cap,joint)*.5f,.021f);
            handle.rotation = tilt;
            rollerA.localRotation = rollerB.localRotation = Quaternion.Euler(250*stroke,0,0);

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
            foreach (var part in cloth) Object.Destroy(part.mat);
            foreach (var mat in palette.Values) Object.Destroy(mat);
        }
    }
}
