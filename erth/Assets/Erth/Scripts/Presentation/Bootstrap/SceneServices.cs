using Erth.Data.DataSource;
using Erth.Data.Repository;
using Erth.Domain.Common;
using Erth.Domain.Model;
using Erth.Domain.Repository;
using Erth.Photo;
using System;
using UnityEngine;

namespace Erth {
    /// <summary>
    /// 플레이 씬 밖(타이틀 · 캐릭터 · 프롤로그 · 편집 도구)에서 쓰는 데이터 부품 조립 한곳.
    /// 화면 스크립트가 구체 저장소 · DataSource 를 직접 만들지 않게 한다.
    /// </summary>
    public static class SceneServices {
        public static ISettingsRepository CreateSettings() {
            return new PlayerPrefsSettingsRepository();
        }

        /// <summary>이 기기의 사진 저장 자리.</summary>
        public static IPhotoStore CreatePhotoStore() {
            return new FilePhotoStore(PhotoFile.Folder(Application.isMobilePlatform, Application.persistentDataPath,
                Environment.GetFolderPath(Environment.SpecialFolder.MyPictures)));
        }

        public static Result<GameConfig, ConfigFailure> LoadConfig() {
            IGameConfigRepository repo = new GameConfigRepository(new ResourcesConfigDataSource());
            return repo.Load();
        }
    }
}
