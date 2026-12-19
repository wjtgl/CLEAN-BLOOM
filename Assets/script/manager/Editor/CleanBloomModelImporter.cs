#if UNITY_EDITOR
using UnityEditor;

namespace CleanBloom.EditorTools
{
    /// <summary>손 애니메이션과 1인칭 도구 재질을 보존하고 청소 소품의 메시와 텍스처를 가져온다.</summary>
    public class CleanBloomModelImporter : AssetPostprocessor
    {
        const string Folder = "Assets/Art/Resources/Models/";
        const string Rig = Folder + "FirstPerson/";

        public override uint GetVersion() => 2;

        void OnPreprocessModel()
        {
            string path = assetPath.Replace('\\', '/');
            if (!path.StartsWith(Folder)) return;
            var mi = (ModelImporter)assetImporter;
            bool firstPerson = path.StartsWith(Rig);
            bool hands = path == Rig + "BloomHands.fbx";
            mi.isReadable = !firstPerson;
            mi.importAnimation = hands;
            mi.importCameras = false;
            mi.importLights = false;
            mi.addCollider = false;
            // 도구 재질 이름에 색상과 오염되는 패드 구분을 담았다.
            mi.materialImportMode = firstPerson && !hands
                ? ModelImporterMaterialImportMode.ImportStandard
                : ModelImporterMaterialImportMode.None;
            if (hands)
            {
                mi.animationType = ModelImporterAnimationType.Generic;
                mi.animationCompression = ModelImporterAnimationCompression.Off;
                mi.optimizeGameObjects = false;
            }
        }

        void OnPreprocessTexture()
        {
            string p = assetPath.Replace('\\', '/');
            if (!p.StartsWith(Folder)) return;
            var ti = (TextureImporter)assetImporter;
            string file = System.IO.Path.GetFileNameWithoutExtension(p).ToLowerInvariant();
            if (file.EndsWith("_normal"))
            {
                ti.textureType = TextureImporterType.NormalMap;
                ti.maxTextureSize = 1024;
            }
            else if (file.EndsWith("_basecolor"))
            {
                ti.textureType = TextureImporterType.Default;
                ti.sRGBTexture = true;
                ti.maxTextureSize = 1024;
            }
        }
    }
}
#endif
