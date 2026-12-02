using System.IO;
using Erth.UI;
using UnityEditor;
using UnityEngine;

namespace Erth.EditorTools {
    /// <summary>
    /// UI 테마 에셋 · 픽셀 글꼴 · UI 도트 모양 PNG 를 준비한다.
    /// 씬에 저장되는 화면(타이틀 · 캐릭터)은 실행 때 만든 그림을 쓸 수 없어, 모양을 PNG 로 구워 테마에 넣는다.
    /// </summary>
    public static class UiAssets {
        public const string FontPath = SetupPaths.Root + "/Fonts/Galmuri11.ttf";
        public const string ThemePath = SetupPaths.SettingsFolder + "/UiTheme.asset";
        public const string UiFolder = SetupPaths.SettingsFolder + "/UI";

        public static Font LoadFont() {
            var font = AssetDatabase.LoadAssetAtPath<Font>(FontPath);
            // 글꼴이 가져오기 설정보다 먼저 들어왔을 수 있어, 도트가 번지지 않게 한 번 더 맞춘다
            if (AssetImporter.GetAtPath(FontPath) is TrueTypeFontImporter fontImporter && fontImporter.fontRenderingMode != FontRenderingMode.HintedRaster) {
                fontImporter.fontRenderingMode = FontRenderingMode.HintedRaster;
                fontImporter.SaveAndReimport();
            }
            return font;
        }

        /// <summary>테마 에셋을 찾거나 만들고, 비어 있는 그림 칸은 구운 PNG 로 채운다.</summary>
        public static UiTheme EnsureTheme() {
            var theme = AssetDatabase.LoadAssetAtPath<UiTheme>(ThemePath);
            if (theme == null) {
                SetupPaths.EnsureFolder(SetupPaths.SettingsFolder);
                theme = ScriptableObject.CreateInstance<UiTheme>();
                AssetDatabase.CreateAsset(theme, ThemePath);
            }
            if (theme.panelSprite == null || theme.buttonSprite == null || theme.smallSprite == null || theme.circleSprite == null) {
                Bake(theme, false);
            }
            return theme;
        }

        [MenuItem("erth/UI 모양 다시 굽기 (테마의 둥글기로)", false, 30)]
        public static void BakeFromMenu() {
            var theme = AssetDatabase.LoadAssetAtPath<UiTheme>(ThemePath);
            if (theme == null) {
                theme = EnsureTheme();
            }
            Bake(theme, true);
            EditorUtility.DisplayDialog("erth", "UI 모양을 다시 구웠어요.\n" + UiFolder + "\n\n열려 있는 화면은 ▶ 하거나 씬을 다시 열면 바뀌어요.", "확인");
        }

        // overwrite = false 면 비어 있는 칸만 채운다 (사용자가 넣은 그림은 그대로)
        private static void Bake(UiTheme theme, bool overwrite) {
            SetupPaths.EnsureFolder(UiFolder);
            var round = UiSkin.Rounded(theme.cornerRadius);
            if (overwrite || theme.panelSprite == null) {
                theme.panelSprite = Write("ui_round", round);
            }
            if (overwrite || theme.buttonSprite == null) {
                theme.buttonSprite = theme.panelSprite;
            }
            if (overwrite || theme.smallSprite == null) {
                theme.smallSprite = Write("ui_small", UiSkin.Rounded(1));
            }
            if (overwrite || theme.circleSprite == null) {
                theme.circleSprite = Write("ui_circle", UiSkin.Circle());
            }
            EditorUtility.SetDirty(theme);
            AssetDatabase.SaveAssets();
        }

        private static Sprite Write(string name, Sprite source) {
            string path = UiFolder + "/" + name + ".png";
            File.WriteAllBytes(path, source.texture.EncodeToPNG());
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.spritePixelsPerUnit = source.pixelsPerUnit;
            importer.filterMode = FilterMode.Point;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.mipmapEnabled = false;
            importer.alphaIsTransparency = true;
            importer.spriteBorder = source.border;
            importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }
    }
}
