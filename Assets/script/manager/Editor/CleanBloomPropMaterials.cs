#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;

namespace CleanBloom.EditorTools
{
    /// <summary>
    /// 바닥 그림(발자국·진흙) 준비.
    /// - Art/Resources/Props 그림: 가장자리 반복 없음(Clamp), 투명 배경 그대로
    /// - 반투명 바닥 그림 재질(Decal_Paw, Decal_Mud)이 없으면 만들어 둔다 → 빌드에서도 반투명 셰이더가 포함됨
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
