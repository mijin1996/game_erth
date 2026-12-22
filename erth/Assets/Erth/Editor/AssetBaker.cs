using System.IO;
using Erth.Art;
using Erth.Data.DataSource;
using Erth.Data.Repository;
using Erth.Domain.Common;
using Erth.Domain.Model;
using Erth.Fx;
using UnityEditor;
using UnityEngine;

namespace Erth.EditorTools {
    /// <summary>
    /// 지금 코드로 만드는 그림·소리를 실제 파일(Resources/Art/*.png, Resources/Audio/*.wav)로 저장한다.
    /// 이미 있는 파일은 건드리지 않는다 → 직접 고친 그림·소리가 지워지지 않는다. 다시 굽고 싶으면 그 파일을 지우고 실행.
    /// </summary>
    public static class AssetBaker {
        public const string ArtFolder = SetupPaths.Root + "/Resources/" + SpriteStore.Folder;
        public const string AudioFolder = SetupPaths.Root + "/Resources/" + SoundBank.Folder;

        [MenuItem("erth/Bake Art && Sound (missing files)")]
        public static void BakeFromMenu() {
            var (art, audio) = BakeMissing();
            EditorUtility.DisplayDialog("erth", $"새로 만든 파일: 그림 {art}개, 소리 {audio}개\n\n{ArtFolder}\n{AudioFolder}", "확인");
        }

        public static (int art, int audio) BakeMissing() {
            int art = BakeArt(LoadConfig()) + BakeHeroParts();
            int audio = BakeAudio();
            AssetDatabase.SaveAssets();
            Debug.Log($"[erth] 굽기 완료: 그림 {art}개, 소리 {audio}개");
            return (art, audio);
        }

        private static GameConfig LoadConfig() {
            var result = new GameConfigRepository(new ResourcesConfigDataSource()).Load();
            if (result is Result<GameConfig, ConfigFailure>.Success ok) {
                return ok.Data;
            }
            throw new IOException("데이터 파일을 읽지 못해 그림을 구울 수 없어요: " + ((Result<GameConfig, ConfigFailure>.Failure)result).Error);
        }

        public static int BakeArt(GameConfig config) {
            SetupPaths.EnsureFolder(ArtFolder);
            int written = 0;
            foreach (var pair in ArtCatalog.GenerateAll(config)) {
                string path = ArtFolder + "/" + pair.Key + ".png";
                if (File.Exists(path)) {
                    continue;
                }
                File.WriteAllBytes(path, pair.Value.texture.EncodeToPNG());
                AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
                ApplyPivot(path, pair.Value);
                written++;
            }
            return written;
        }

        /// <summary>주인공 부품 그림 (Resources/Art/hero). 이미 있는 파일은 둔다.</summary>
        public static int BakeHeroParts() {
            string folder = ArtFolder + "/hero";
            SetupPaths.EnsureFolder(folder);
            int written = 0;
            foreach (var name in HeroParts.Names) {
                string path = $"{folder}/{name}.png";
                if (File.Exists(path)) {
                    continue;
                }
                var sheet = HeroParts.Draw(name);
                var texture = new Texture2D(sheet.Width, sheet.Height, TextureFormat.RGBA32, false);
                texture.SetPixels32(sheet.Pixels);
                File.WriteAllBytes(path, texture.EncodeToPNG());
                Object.DestroyImmediate(texture);
                AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
                written++;
            }
            return written;
        }

        // 기본 설정은 PixelArtImporter가 넣고, 스프라이트마다 다른 기준점(pivot)만 여기서 맞춘다.
        internal static void ApplyPivot(string path, Sprite sprite) {
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            var settings = new TextureImporterSettings();
            importer.ReadTextureSettings(settings);
            settings.spriteAlignment = (int)SpriteAlignment.Custom;
            settings.spritePivot = new Vector2(sprite.pivot.x / sprite.rect.width, sprite.pivot.y / sprite.rect.height);
            settings.spritePixelsPerUnit = sprite.pixelsPerUnit;
            importer.SetTextureSettings(settings);
            importer.SaveAndReimport();
        }

        public static int BakeAudio() {
            SetupPaths.EnsureFolder(AudioFolder);
            int written = 0;
            foreach (var name in SoundBank.Names) {
                string path = AudioFolder + "/" + name + ".wav";
                if (File.Exists(path)) {
                    continue;
                }
                var clip = SoundBank.Synthesize(name);
                var samples = new float[clip.samples * clip.channels];
                clip.GetData(samples, 0);
                File.WriteAllBytes(path, WavEncoder.Encode(samples, clip.channels, clip.frequency));
                AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
                written++;
            }
            return written;
        }
    }
}
