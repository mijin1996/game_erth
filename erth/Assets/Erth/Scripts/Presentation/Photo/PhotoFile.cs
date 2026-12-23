using System;
using System.Globalization;
using System.IO;

namespace Erth.Photo {
    /// <summary>사진 파일의 이름과 저장 자리.</summary>
    public static class PhotoFile {
        public static string Name(string kind, DateTime at) {
            return "erth-" + kind + "-" + at.ToString("yyyyMMdd-HHmmss-fff", CultureInfo.InvariantCulture) + ".png";
        }

        public static string Folder(bool isMobile, string appData, string pictures) {
            // 모바일의 사진 앨범은 네이티브 권한이 필요하다. 사진 폴더가 없는 환경도 앱 폴더로
            return isMobile || string.IsNullOrEmpty(pictures)
                ? Path.Combine(appData, "photos")
                : Path.Combine(pictures, "erth");
        }
    }
}
