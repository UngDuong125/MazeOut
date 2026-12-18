using System;
using System.Collections.Generic;
using UnityEngine;

namespace MazeOut
{
    /// <summary>Màn chơi đã đọc xong, sẵn sàng đưa cho ArrowGame.</summary>
    public class LevelData
    {
        public int width;
        public int height;
        public List<ArrowData> arrows = new();

        public RectInt Bounds => new(0, 0, width, height);
    }

    /// <summary>
    /// Đọc màn chơi từ JSON. Gốc (0,0) là ô dưới-trái, x sang phải, y lên trên.
    /// <code>
    /// {
    ///   "width": 6, "height": 4,
    ///   "arrows": [
    ///     { "path": [0,0, 3,0], "color": "#FF6B6B" },   // đuôi (0,0) → đầu (3,0): chỉ sang phải
    ///     { "path": [0,3], "dir": "up" }               // 1 ô: bắt buộc có dir
    ///   ]
    /// }
    /// </code>
    /// path: các ô then chốt (đuôi, các ô rẽ, đầu) viết phẳng x,y liên tiếp.
    /// color: tuỳ chọn, mã hex; bỏ trống thì lấy theo bảng màu mặc định.
    /// dir: up | down | left | right, chỉ cần cho mũi tên 1 ô.
    /// id của mũi tên = thứ tự trong file, bắt đầu từ 1.
    /// </summary>
    public static class LevelLoader
    {
        static readonly Color[] Palette =
        {
            new(0.95f, 0.42f, 0.42f), new(0.35f, 0.70f, 0.95f), new(0.45f, 0.85f, 0.50f),
            new(0.98f, 0.78f, 0.30f), new(0.70f, 0.50f, 0.95f), new(0.98f, 0.58f, 0.25f),
            new(0.30f, 0.85f, 0.80f), new(0.95f, 0.50f, 0.75f),
        };

        public static bool TryLoad(TextAsset file, out LevelData level, out string error)
        {
            if (file == null)
            {
                level = null;
                error = "Chưa gán file màn chơi";
                return false;
            }
            bool ok = TryParse(file.text, out level, out error);
            if (!ok) error = $"{file.name}: {error}";
            return ok;
        }

        public static bool TryParse(string json, out LevelData level, out string error)
        {
            level = null;
            error = null;

            LevelJson raw;
            try
            {
                raw = JsonUtility.FromJson<LevelJson>(json);
            }
            catch (ArgumentException e)
            {
                error = $"JSON sai cú pháp: {e.Message}";
                return false;
            }

            if (raw == null) { error = "file rỗng"; return false; }
            if (raw.width <= 0 || raw.height <= 0)
            {
                error = $"width/height phải > 0 (đang là {raw.width}x{raw.height})";
                return false;
            }

            var result = new LevelData { width = raw.width, height = raw.height };
            var arrows = raw.arrows ?? Array.Empty<ArrowJson>();
            for (int i = 0; i < arrows.Length; i++)
            {
                if (!TryConvert(arrows[i], i, out var data, out error))
                {
                    error = $"arrow {i + 1}: {error}";
                    return false;
                }
                result.arrows.Add(data);
            }

            level = result;
            return true;
        }

        static bool TryConvert(ArrowJson src, int index, out ArrowData data, out string error)
        {
            data = null;
            error = null;

            var p = src.path;
            if (p == null || p.Length == 0) { error = "thiếu path"; return false; }
            if (p.Length % 2 != 0) { error = "path phải có số phần tử chẵn (cặp x,y)"; return false; }

            data = new ArrowData { id = index + 1, color = Palette[index % Palette.Length] };
            for (int k = 0; k < p.Length; k += 2)
                data.path.Add(new Vector2Int(p[k], p[k + 1]));

            if (!string.IsNullOrEmpty(src.color))
            {
                if (!ColorUtility.TryParseHtmlString(src.color, out data.color))
                {
                    error = $"màu không hợp lệ \"{src.color}\"";
                    return false;
                }
            }

            if (!string.IsNullOrEmpty(src.dir))
            {
                if (!TryParseDir(src.dir, out data.direction))
                {
                    error = $"dir không hợp lệ \"{src.dir}\" (up/down/left/right)";
                    return false;
                }
            }
            else if (data.path.Count == 1)
            {
                error = "mũi tên 1 ô cần có dir";
                return false;
            }

            return true;
        }

        static bool TryParseDir(string s, out Vector2Int dir)
        {
            switch (s.Trim().ToLowerInvariant())
            {
                case "up": dir = Vector2Int.up; return true;
                case "down": dir = Vector2Int.down; return true;
                case "left": dir = Vector2Int.left; return true;
                case "right": dir = Vector2Int.right; return true;
                default: dir = Vector2Int.zero; return false;
            }
        }

        // Hình dạng thô của file JSON, chỉ dùng cho JsonUtility.
        [Serializable]
        class LevelJson
        {
            public int width;
            public int height;
            public ArrowJson[] arrows;
        }

        [Serializable]
        class ArrowJson
        {
            public int[] path;
            public string dir;
            public string color;
        }
    }
}
