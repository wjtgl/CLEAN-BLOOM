#if UNITY_EDITOR
using UnityEditor;

namespace CleanBloom.EditorTools
{
<<<<<<< HEAD
    /// <summary>
    /// Art/Resources/Models 아래 모델(손 모델, 3D 청소 오브젝트)을 게임에서 읽을 수 있게 가져온다.
    /// - 메시 읽기 허용(손 방향 맞추기, 걸레·분사기를 부분으로 자르기 위해)
    /// - 재질은 게임에서 그림으로 만들기 때문에 가져오지 않음, 애니메이션 없음
    /// - 이름이 _normal로 끝나는 그림은 노멀 맵으로, _baseColor는 일반 그림으로(최대 1024)
    /// </summary>
=======
>>>>>>> 2ae6368f0ac12dfb0e05c157bb151e4aa6abb6b9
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
