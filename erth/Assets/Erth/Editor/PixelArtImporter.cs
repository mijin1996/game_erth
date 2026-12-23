using Erth.Art;
using UnityEditor;
using UnityEngine;

namespace Erth.EditorTools {
    /// <summary>
    /// Resources/Art 와 SourceAssets 폴더에 새로 들어온 PNG는 도트 그림 설정(스프라이트·Point·무압축·16px=1칸)으로 가져온다.
    /// (SourceAssets 는 Project 창에서 바로 보려고 복사해 둔 것 — Resources 밖이라 게임 빌드에는 들어가지 않음)
    /// </summary>
    public sealed class PixelArtImporter : AssetPostprocessor {
        public const string SourceFolder = SetupPaths.Root + "/SourceAssets";

        // 픽셀 글꼴(갈무리)은 번지지 않게 래스터로 그린다
        private void OnPreprocessAsset() {
            if (assetPath.StartsWith(SetupPaths.Root + "/Fonts/") && assetImporter is TrueTypeFontImporter font && font.importSettingsMissing) {
                font.fontRenderingMode = FontRenderingMode.HintedRaster;
                font.fontTextureCase = FontTextureCase.Dynamic;
            }
        }

        private void OnPreprocessTexture() {
            bool pixelFolder = assetPath.StartsWith(AssetBaker.ArtFolder + "/") || assetPath.StartsWith(SourceFolder + "/");
            if (!pixelFolder || !assetImporter.importSettingsMissing) {
                return;
            }
            var importer = (TextureImporter)assetImporter;
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            // 줍는 아이템은 도트가 두 배라 PPU 도 두 배 (땅에서 크기 유지)
            bool fine = System.IO.Path.GetFileName(assetPath).StartsWith("pickup_");
            importer.spritePixelsPerUnit = PixelCanvas.PixelsPerUnit * (fine ? 2 : 1);
            importer.filterMode = UnityEngine.FilterMode.Point;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.mipmapEnabled = false;
            importer.alphaIsTransparency = true;
            // 주인공 부품은 실행 중에 겹쳐야 해서 읽을 수 있게 둔다
            importer.isReadable = assetPath.StartsWith(AssetBaker.ArtFolder + "/hero/");
        }
    }
}
