using System;
using System.Collections.Generic;
using UnityEngine;

namespace MazeOut
{
    /// <summary>Dữ liệu 1 mũi tên do loader trả về.</summary>
    [Serializable]
    public class ArrowData
    {
        public int id;

        /// <summary>
        /// Các điểm then chốt theo thứ tự đuôi → đầu: ô đuôi, các ô rẽ, ô đầu.
        /// Hai điểm liên tiếp phải cùng hàng hoặc cùng cột (đi thẳng, không chéo).
        /// </summary>
        public List<Vector2Int> path = new();

        /// <summary>Chỉ dùng khi path có đúng 1 ô (không suy ra được hướng).</summary>
        public Vector2Int direction = Vector2Int.right;

        public Color color = Color.white;

        public Vector2Int Head => path[^1];

        /// <summary>Hướng lao ra (bước ±1) = hướng của đoạn cuối cùng.</summary>
        public Vector2Int Direction => path.Count >= 2 ? Step(path[^2], path[^1]) : direction;

        /// <summary>Hướng đơn vị từ a tới b (a, b cùng hàng hoặc cùng cột).</summary>
        public static Vector2Int Step(Vector2Int a, Vector2Int b) =>
            new(Math.Sign(b.x - a.x), Math.Sign(b.y - a.y));

        /// <summary>Bung path ra thành mọi ô mũi tên chiếm, đuôi → đầu. Dùng cho logic va chạm.</summary>
        public List<Vector2Int> GetCells()
        {
            var cells = new List<Vector2Int> { path[0] };
            for (int i = 1; i < path.Count; i++)
            {
                var step = Step(path[i - 1], path[i]);
                for (var c = path[i - 1]; c != path[i];)
                {
                    c += step;
                    cells.Add(c);
                }
            }
            return cells;
        }

        /// <summary>Kiểm tra dữ liệu màn chơi: không rỗng, không đi chéo, không trùng điểm.</summary>
        public bool IsValid(out string error)
        {
            error = null;
            if (path == null || path.Count == 0) error = "path rỗng";
            else if (path.Count == 1 && Mathf.Abs(direction.x) + Mathf.Abs(direction.y) != 1)
                error = "mũi tên 1 ô cần direction là (±1,0) hoặc (0,±1)";
            else
                for (int i = 1; i < path.Count && error == null; i++)
                {
                    var a = path[i - 1];
                    var b = path[i];
                    if (a == b) error = $"điểm {i} trùng điểm trước";
                    else if (a.x != b.x && a.y != b.y) error = $"đoạn {a}→{b} đi chéo";
                }
            if (error != null) error = $"Arrow {id}: {error}";
            return error == null;
        }
    }
}
