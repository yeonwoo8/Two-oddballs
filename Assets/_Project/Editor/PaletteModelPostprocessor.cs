#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;

namespace Game.EditorTools
{
    /// <summary>
    /// Two Oddballs 팔레트 모델 임포트 자동 설정.
    /// ModelsFolder 아래 FBX의 "M_Palette" 슬롯을 프로젝트의 공용 머티리얼로 리맵하고,
    /// 카메라·라이트 임포트를 끄고, Characters 하위 폴더가 아니면 애니메이션 임포트도 끈다.
    /// Ship 하위 폴더 모델은 MeshCollider를 자동 생성한다.
    /// 실행 주체: 에디터(임포트 시). 런타임 코드 아님.
    /// </summary>
    public class PaletteModelPostprocessor : AssetPostprocessor
    {
        private const string ModelsFolder = "Assets/_Project/Art/Models/";
        private const string PaletteMaterialPath = "Assets/_Project/Art/Materials/M_Palette.mat";
        private const string PaletteSlotName = "M_Palette";

        private void OnPreprocessModel()
        {
            if (!assetPath.StartsWith(ModelsFolder)) return;

            var importer = (ModelImporter)assetImporter;
            bool isCharacter = assetPath.Contains("/Characters/");
            importer.importAnimation = isCharacter; // 캐릭터(SK_*)만 애니메이션 임포트
            importer.importCameras = false;
            importer.addCollider = assetPath.Contains("/Ship/");   // 우주선 내부: 벽·바닥 MeshCollider 자동 생성
            importer.importLights = false;
            importer.importNormals = ModelImporterNormals.Import; // 플랫 셰이딩 유지
            importer.isReadable = assetPath.Contains("/Walls/");   // 부서지는 벽: 게임 중에 조각을 이어 붙이므로 정점을 읽어야 한다
            importer.materialImportMode = ModelImporterMaterialImportMode.ImportStandard;

            var mat = AssetDatabase.LoadAssetAtPath<Material>(PaletteMaterialPath);
            if (mat == null)
            {
                Debug.LogWarning($"[PaletteModelPostprocessor] {PaletteMaterialPath} 없음. 리맵 생략: {assetPath}");
                return;
            }
            importer.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), PaletteSlotName), mat);
        }
    }
}
#endif
