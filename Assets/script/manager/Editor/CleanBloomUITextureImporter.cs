#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;

namespace CleanBloom.EditorTools
{
    /// <summary>
    /// Assets/Art/Resources/UI 아래 그림을 'UI 스프라이트'로 가져온다.
    /// 일반 텍스처로 가져오면 크기가 2의 거듭제곱(예: 200×90 → 256×64)으로 바뀌어 글자·그림이 찌그러지고,
    /// 압축·밉맵 때문에 흐려진다. 원본 크기, 무압축, 밉맵 없음으로 고정.
    /// 버전 숫자를 올리면 해당 그림이 자동으로 다시 가져와진다.
    /// </summary>
    public class CleanBloomUITextureImporter : AssetPostprocessor
    {
        const string UIRoot = "Assets/Art/Resources/UI/";

        public override uint GetVersion() => 2;

        void OnPreprocessTexture()
        {
            if (!assetPath.Replace('\\', '/').StartsWith(UIRoot)) return;
            var ti = (TextureImporter)assetImporter;
            ti.textureType = TextureImporterType.Sprite;
            ti.spriteImportMode = SpriteImportMode.Single;
            ti.npotScale = TextureImporterNPOTScale.None;   // 크기 그대로(찌그러짐 방지)
            ti.mipmapEnabled = false;                        // 흐려짐 방지
            ti.alphaIsTransparency = true;
            ti.textureCompression = TextureImporterCompression.Uncompressed;
            ti.filterMode = FilterMode.Bilinear;
            ti.wrapMode = TextureWrapMode.Clamp;
            ti.maxTextureSize = 4096;
            var st = new TextureImporterSettings();
            ti.ReadTextureSettings(st);
            st.spriteMeshType = SpriteMeshType.FullRect;
            ti.SetTextureSettings(st);
        }

        [MenuItem("CleanBloom/UI 그림 다시 가져오기 (찌그러짐·흐림 수정)", priority = 30)]
        static void ReimportAll()
        {
            AssetDatabase.ImportAsset("Assets/Art/Resources/UI", ImportAssetOptions.ImportRecursive | ImportAssetOptions.ForceUpdate);
            Debug.Log("[CleanBloom] Art/Resources/UI 그림을 다시 가져왔어요.");
        }
    }
}
#endif
