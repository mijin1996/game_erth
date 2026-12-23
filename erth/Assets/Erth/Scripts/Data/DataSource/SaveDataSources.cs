using System;
using System.IO;
using UnityEngine;

namespace Erth.Data.DataSource {
    /// <summary>저장 파일 원문을 읽고 쓰는 최하단 계층.</summary>
    public interface ISaveDataSource {
        bool Exists { get; }

        string Read();

        void Write(string text);
    }

    /// <summary>이 기기의 persistentDataPath에 파일로 저장한다.</summary>
    public sealed class FileSaveDataSource : ISaveDataSource {
        private readonly string path;

        public FileSaveDataSource(string path = null) {
            this.path = path ?? Path.Combine(Application.persistentDataPath, "erth-save.json");
        }

        public bool Exists => File.Exists(path);

        public string Read() {
            return File.Exists(path) ? File.ReadAllText(path) : null;
        }

        /// <summary>임시 파일에 먼저 쓰고 바꿔 끼워, 쓰는 도중 꺼져도 기존 저장이 깨지지 않게 한다.</summary>
        public void Write(string text) {
            string tmp = path + ".tmp";
            using (var writer = new StreamWriter(tmp, false)) {
                writer.Write(text);
            }
            if (File.Exists(path)) {
                File.Replace(tmp, path, null);   // 한 번에 바꿔 끼워, 지운 뒤 옮기는 틈이 없다
            } else {
                File.Move(tmp, path);
            }
        }
    }

    /// <summary>메모리에만 저장 (테스트용 대역).</summary>
    public sealed class MemorySaveDataSource : ISaveDataSource {
        private string text;

        public bool Exists => text != null;

        public string Read() {
            return text;
        }

        public void Write(string value) {
            text = value ?? throw new ArgumentNullException(nameof(value));
        }
    }
}
