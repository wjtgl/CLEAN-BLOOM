#if UNITY_EDITOR
using UnityEditor;

namespace CleanBloom.EditorTools
{
    /// <summary>
    /// Art/Resources/Models 아래 모델(손 모델 등)을 게임에서 읽을 수 있게 가져온다.
    /// - 메시 읽기 허용(손 모델 방향을 UV로 자동으로 맞추기 위해)
    /// - 재질은 게임에서 텍스처로 만들기 때문에 가져오지 않음, 애니메이션 없음
    /// </summary>
    public class CleanBloomModelImporter : AssetPostprocessor
    {
        const string Folder = "Assets/Art/Resources/Models/";

        public override uint GetVersion() => 1;

        void OnPreprocessModel()
        {
            if (!assetPath.Replace('\\', '/').StartsWith(Folder)) return;
            var mi = (ModelImporter)assetImporter;
            mi.isReadable = true;
            mi.materialImportMode = ModelImporterMaterialImportMode.None;
            mi.importAnimation = false;
            mi.importCameras = false;
            mi.importLights = false;
            mi.addCollider = false;
        }
    }
}
#endif
