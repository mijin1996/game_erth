using System;
using System.IO;
using Erth.Domain.Common;

namespace Erth.Photo {
    public enum PhotoError {
        CannotWrite
    }

    public interface IPhotoStore {
        /// <summary>성공하면 저장한 파일 경로.</summary>
        Result<string, PhotoError> Save(string name, byte[] png);
    }

    public sealed class FilePhotoStore : IPhotoStore {
        private readonly string folder;

        public FilePhotoStore(string folder) {
            this.folder = folder;
        }

        public Result<string, PhotoError> Save(string name, byte[] png) {
            try {
                Directory.CreateDirectory(folder);
                string path = Path.Combine(folder, name);
                File.WriteAllBytes(path, png);
                return Result<string, PhotoError>.Ok(path);
            } catch (Exception e) when (e is IOException || e is UnauthorizedAccessException) {
                return Result<string, PhotoError>.Fail(PhotoError.CannotWrite);
            }
        }
    }
}
