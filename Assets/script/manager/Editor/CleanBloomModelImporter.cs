#if UNITY_EDITOR
using UnityEditor;

namespace CleanBloom.EditorTools
{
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
    }
}
#endif
