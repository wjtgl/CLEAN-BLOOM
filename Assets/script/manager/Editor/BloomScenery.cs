#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace CleanBloom.EditorTools
{
    // 플레이 모드에서는 생성 코드를 실행하지 않고 미리 만든 프리팹만 사용한다.
    public static partial class BloomScenery
    {
        const string Prefabs = "Assets/Art/Prefab/Environment";
        const string Materials = "Assets/Art/image/Materials/Scenery";
        static readonly string[] Rooms = { "Level1_Cafe", "Level2_Laundry", "Level3_Pottery", "Level4_Dock" };

        static Color Tint(string code)
        {
            if (!ColorUtility.TryParseHtmlString("#"+code,out Color color)) throw new ArgumentException(code);
            return color;
        }

        static Material Finish(string name, int kind = 0, string a = null, string b = null)
        {
            string path = $"{Materials}/{name}.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (!mat)
            {
                var shader = Shader.Find(kind < 0 ? "CleanBloom/SummerSky" : "CleanBloom/Daylight");
                if (!shader) throw new InvalidOperationException("Missing scenery shader");
                mat = new Material(shader);
                AssetDatabase.CreateAsset(mat,path);
            }
            if (kind >= 0) mat.SetFloat("_SurfaceKind",kind);
            if (a != null) mat.SetColor("_TileA",Tint(a));
            if (b != null) mat.SetColor("_TileB",Tint(b));
            return mat;
        }

        static Material Ground(int index) => index switch
        {
            0 => Finish("Buttercream", 1,"FFF4DE","F4D3B4"),
            1 => Finish("PowderBlue", 1,"C1E3FF","AED4F9"),
            2 => Finish("Apricot", 1,"FFD0A7","F7BA91"),
            _ => Finish("HoneyPine", 2,"FFCE97","F3A575")
        };

        [MenuItem("CleanBloom/배경 프리팹 다시 만들기",priority=6)]
        static void RebuildMenu()
        {
            if (!EditorUtility.DisplayDialog("배경 프리팹 다시 만들기",
                "레벨 배경과 시설 외형에 적용한 프리팹 편집 사항을 덮어씁니다.", "다시 만들기", "취소")) return;
            Bake();
        }

        public static void Bake()
        {
            if (!AssetDatabase.IsValidFolder(Prefabs))
                AssetDatabase.CreateFolder("Assets/Art/Prefab","Environment");
            Finish("Summer", -1);
            Finish("Daylight");
            Finish("Lagoon",3);
            for (int i=0;i<Rooms.Length;i++)
            {
                var floor = Ground(i);
                Build(Rooms[i], root =>
                {
                    var slab = Group(root, "Floor");
                    Box(slab, V(0,-.11f,0), V(12,.22f,7), "FFFFFF");
                    Solid(slab,V(0,-.11f,0), V(12,.22f,7));
                    var edge = Group(root, "Boundaries");
                    for (int s=-1; s<=1; s+=2)
                    {
                        Solid(edge, V(0,1.5f,3.6f*s), V(12.4f,3,.2f));
                        Solid(edge, V(6.1f*s,1.5f,0), V(.2f,3,7));
                    }
                    switch(i)
                    {
                        case 0: Cafe(root); break;
                        case 1: Architecture(root,true); Laundry(root); break;
                        case 2: Architecture(root,false); Pottery(root); break;
                        case 3:
                            var sea = Group(root, "Sea");
                            Box(sea,V(0,-.62f,0),V(580,.12f,580),"FFFFFF");
                            Pier(root);
                            break;
                    }
                    Outside(root,i==3);
                },floor);
            }
            Build("Furnace", FurnaceBody);
            Build("Lid", root =>
            {
                var lid = Group(root, "Enamel lid");
                Box(lid,V(0,.052f,.5f),V(1.06f,.114f,1.06f),"F97431",.048f);
                Box(lid,V(0,.114f,.5f),V(.88f,.055f,.88f),"FF9B46",.026f);
                Box(lid,V(0,.164f,.78f),V(.32f,.085f,.109f),"FFE092",.036f);
            });
            Build("WaterStation", Basin);
            AssetDatabase.SaveAssets();
        }

        static void Build(string name, Action<Transform> design, Material floor = null)
        {
            var root = Group(null,name);
            string file = $"{Prefabs}/{name}.asset";
            var saved = AssetDatabase.LoadAllAssetsAtPath(file).OfType<Mesh>().ToDictionary(m=>m.name);
            Mesh main = AssetDatabase.LoadAssetAtPath<Mesh>(file);
            var paint = Finish("Daylight");
            var names = new HashSet<string>();
            try
            {
                design(root);
                foreach (Transform t in root)
                {
                    string label = t.name;
                    for(int n=2; !names.Add(t.name); n++) t.name = label+" "+n;
                    for (int i=t.childCount-1;i>=0;i--)
                        if (!t.GetChild(i).GetComponent<Collider>()) Object.DestroyImmediate(t.GetChild(i).gameObject);
                    if (!batches.TryGetValue(t,out var geometry)) continue;
                    // Unity는 주 메시 이름을 .asset 파일 이름으로 저장한다. 다시 생성할 때도 같은 ID를 쓴다.
                    Mesh mesh = geometry.Finish(t.GetSiblingIndex() == 0 ? name : t.name);
                    if (saved.TryGetValue(mesh.name,out Mesh old))
                    {
                        EditorUtility.CopySerialized(mesh,old);
                        EditorUtility.SetDirty(old);
                        Object.DestroyImmediate(mesh);
                        mesh = old;
                    }
                    else if (!main)
                    {
                        AssetDatabase.CreateAsset(mesh,file);
                        main = mesh;
                    }
                    else AssetDatabase.AddObjectToAsset(mesh,main);
                    t.gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
                    var r = t.gameObject.AddComponent<MeshRenderer>();
                    r.sharedMaterial = t.name switch
                    {
                        "Floor" => floor, "Sea" => Finish("Lagoon",3), _ => paint
                    };
                    if (t.name is "Cloudbanks" or "Plaster and ceiling" or "Sea" or "Daisy garden" or "Ceiling trim" or "Beech vaults")
                        r.shadowCastingMode = ShadowCastingMode.Off;
                }
                AssetDatabase.SaveAssets();
                if (!PrefabUtility.SaveAsPrefabAsset(root.gameObject,$"{Prefabs}/{name}.prefab"))
                    throw new InvalidOperationException(name);
            }
            finally
            {
                batches.Clear();
                Object.DestroyImmediate(root.gameObject);
            }
        }

        static GameObject Place(string key,Transform parent)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{Prefabs}/{key}.prefab");
            if (!prefab) throw new InvalidOperationException("Missing background prefab: "+key);
            return (GameObject)PrefabUtility.InstantiatePrefab(prefab,parent);
        }

        public static void Install(int index, Light sun, Transform facilities)
        {
            Place(Rooms[index],null).name = "Environment";
            sun.transform.rotation = Quaternion.Euler(47, -133, 0);
            sun.color = Tint("FFF6E9");
            sun.intensity = 1.18f;
            sun.shadows = LightShadows.Soft;
            sun.shadowStrength = .78f;
            sun.shadowBias = .06f;
            sun.shadowNormalBias = .28f;
            RenderSettings.sun = sun;
            RenderSettings.skybox = AssetDatabase.LoadAssetAtPath<Material>(Materials+"/Summer.mat");
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = Tint("D5E9FF");
            RenderSettings.ambientEquatorColor = Tint("FFF4E5");
            RenderSettings.ambientGroundColor = Tint("EBCAA5");

            // 시설의 클릭 판정과 뚜껑 경첩은 원래 씬에 그대로 둔다.
            foreach (Transform facility in facilities)
            {
                foreach (var r in facility.GetComponentsInChildren<MeshRenderer>()) r.enabled = false;
                if (facility.TryGetComponent<Furnace>(out var f))
                {
                    Place("Furnace",facility);
                    Place("Lid",f.lid);
                }
                else if (facility.GetComponent<WaterStation>()) Place("WaterStation",facility);
            }
        }

        static void FurnaceBody(Transform root)
        {
            var p = Group(root,"Tangerine stove");
            Box(p,V(0,.095f,0),V(.98f,.19f,.98f),"D9692B",.078f);
            Box(p,V(0,.53f,0),V(1,.882f,1),"FF9943",.105f);
            Box(p,V(0,.94f,0),V(1.03f,.11f,1.03f),"FFB647",.046f);
            Box(p,V(0,.995f,0),V(.85f,.014f,.85f),"AE4925",.006f);
            Box(p,V(0,.54f,.49f),V(.66f,.59f,.08f),"FFE7AA",.037f);
            Box(p,V(0,.54f,.53f),V(.555f,.487f,.048f),"A54827",.023f);
            for (int i=-1; i<=1;i++)
            {
                Ball(p,V(i*.085f,.493f,.564f),V(.144f,.28f-.088f*i*i,.065f),"FF9835",V(0,0,-i*28));
                Glow(p,V(i*.056f,.449f,.596f),V(.081f,.19f-.061f*i*i,.041f),"FFDE55");
            }
            for (int i=-2; i<=2;i++) Box(p,V(.12f*i,.193f,.493f),V(.07f,.067f,.033f),"BD5425",.014f);
        }

        static void Basin(Transform root)
        {
            var p = Group(root,"Sky blue sink");
            Box(p,V(0,.114f,0),V(1.04f,.215f,.69f),"468EC4",.071f);
            Box(p,V(0,.45f,0),V(1.14f,.63f,.743f),"6BBEF3",.09f);
            Box(p,V(0,.782f,0),V(1.22f,.204f,.85f),"D4F6FF",.09f);
            Box(p,V(0,.874f,0),V(1.087f,.047f,.71f),"3F9ADD",.023f);
            Box(p,V(0,.89f,0),V(1.02f,.026f,.65f),"5DE3ED",.012f);
            Tube(p,new[]{ V(0,.88f,-.263f),V(0,1.254f,-.263f),V(0,1.34f,-.21f),
                V(0,1.38f,-.12f),V(0,1.38f,0),V(0,1.31f,.09f),V(0,1.205f,.09f) },.052f,"BCDDEB");
            for (int sign=-1;sign<=1;sign+=2)
                Cylinder(p,V(.32f*sign,.925f,-.26f),.08f,.088f,sign<0?"FF9877":"469AE8",default,.02f);
            Cylinder(p,V(0,.45f,.373f),.226f,.052f,"EFFCFF",V(90,0,0),.019f);
            Lathe(p,V(0,.31f,.39f),"2CAFF0",new Vector2(0,0),new Vector2(.072f,.012f),
                new Vector2(.105f,.055f),new Vector2(.113f,.105f),new Vector2(.085f,.165f),new Vector2(0,.303f));
        }
    }
}
#endif
