#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;

namespace CleanBloom.EditorTools
{
    /// <summary>
    /// 바닥 그림(발자국·진흙) 준비.
    /// - Art/Resources/Props 그림: 가장자리 반복 없음(Clamp), 투명 배경 그대로
    /// - 반투명 바닥 그림 재질(Decal_Paw, Decal_Mud)이 없으면 만들어 둔다 → 빌드에서도 반투명 셰이더가 포함됨
    /// - 3D 청소 오브젝트(Art/Resources/Models/Props/이름/)마다 바탕 그림 + 노멀 맵 재질(이름_Mat)을 만들어 둔다
    /// </summary>
    [InitializeOnLoad]
    public class CleanBloomPropMaterials : AssetPostprocessor
    {
        const string Folder = "Assets/Art/Resources/Props/";

        public override uint GetVersion() => 1;

        void OnPreprocessTexture()
        {
            if (!assetPath.Replace('\\', '/').StartsWith(Folder)) return;
            var ti = (TextureImporter)assetImporter;
            ti.textureType = TextureImporterType.Default;
            ti.alphaIsTransparency = true;
            ti.wrapMode = TextureWrapMode.Clamp;
            ti.mipmapEnabled = true;
        }

        static CleanBloomPropMaterials()
        {
            EditorApplication.delayCall += Ensure;
        }

        [MenuItem("CleanBloom/바닥 얼룩 재질 다시 만들기")]
        static void Rebuild()
        {
            AssetDatabase.DeleteAsset(Folder + "Decal_Paw.mat");
            AssetDatabase.DeleteAsset(Folder + "Decal_Mud.mat");
            Ensure();
        }

        static void Ensure()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;
            Make("Decal_Paw", "Stain_Paw");
            Make("Decal_Mud", "Stain_Mud");
            EnsureModelMaterials();
        }

        const string ModelFolder = "Assets/Art/Resources/Models/Props";

        [MenuItem("CleanBloom/3D 오브젝트 재질 다시 만들기")]
        static void RebuildModelMaterials()
        {
            if (!AssetDatabase.IsValidFolder(ModelFolder)) return;
            foreach (var dir in AssetDatabase.GetSubFolders(ModelFolder))
            {
                string key = System.IO.Path.GetFileName(dir);
                AssetDatabase.DeleteAsset(dir + "/" + key + "_Mat.mat");
            }
            EnsureModelMaterials();
        }

        static void EnsureModelMaterials()
        {
            if (!AssetDatabase.IsValidFolder(ModelFolder)) return;
            var sh = Shader.Find("Universal Render Pipeline/Lit");
            if (sh == null) return;
            bool made = false;
            foreach (var dir in AssetDatabase.GetSubFolders(ModelFolder))
            {
                string key = System.IO.Path.GetFileName(dir);
                string matPath = dir + "/" + key + "_Mat.mat";
                if (AssetDatabase.LoadAssetAtPath<Material>(matPath) != null) continue;
                var albedo = AssetDatabase.LoadAssetAtPath<Texture2D>(dir + "/" + key + "_baseColor.png");
                if (albedo == null) continue;
                var normal = AssetDatabase.LoadAssetAtPath<Texture2D>(dir + "/" + key + "_normal.png");
                var m = new Material(sh) { name = key + "_Mat" };
                m.mainTexture = albedo;
                if (m.HasProperty("_BaseMap")) m.SetTexture("_BaseMap", albedo);
                if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", Color.white);
                if (normal != null && m.HasProperty("_BumpMap"))
                {
                    m.SetTexture("_BumpMap", normal);
                    m.EnableKeyword("_NORMALMAP");
                }
                if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", 0.3f);
                AssetDatabase.CreateAsset(m, matPath);
                made = true;
            }
            if (made) AssetDatabase.SaveAssets();
        }

        static void Make(string mat, string tex)
        {
            string matPath = Folder + mat + ".mat";
            if (AssetDatabase.LoadAssetAtPath<Material>(matPath) != null) return;
            var t = AssetDatabase.LoadAssetAtPath<Texture2D>(Folder + tex + ".png");
            var sh = Shader.Find("Universal Render Pipeline/Lit");
            if (t == null || sh == null) return;
            var m = new Material(sh) { name = mat };
            PropArt.MakeDecal(m, t);
            AssetDatabase.CreateAsset(m, matPath);
            AssetDatabase.SaveAssets();
        }
    }
}
#endif
