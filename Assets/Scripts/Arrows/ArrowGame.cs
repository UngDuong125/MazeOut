using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace MazeOut
{
    /// <summary>
    /// Luật chơi: tap 1 mũi tên → nếu đường thẳng từ đầu nó tới mép lưới trống thì nó lao ra,
    /// có mũi tên khác chặn thì rung.
    /// </summary>
    public class ArrowGame : MonoBehaviour, IArrowGame
    {
        [SerializeField] ArrowBoardView board;

        [Tooltip("Số ô tối thiểu bay thêm sau khi đuôi đã ra khỏi lưới (tự tăng nếu màn hình rộng hơn)")]
        [SerializeField] float exitMargin = 6f;

        [Header("Danh sách màn")]
        [Tooltip("Các file JSON theo thứ tự chơi")]
        [SerializeField] List<TextAsset> levels = new();

        [Tooltip("Chờ bao lâu (giây) sau khi mũi tên cuối bay xong thì sang màn kế")]
        [SerializeField] float nextLevelDelay = 0.6f;

        [Tooltip("Lưu màn đang chơi vào PlayerPrefs, mở lại game chơi tiếp")]
        [SerializeField] bool rememberProgress = true;

        [Tooltip("Màn chơi nhập tay để thử, chỉ dùng khi danh sách màn trống")]
        [SerializeField] List<ArrowData> testLevel = new();

        [Header("Mạng")]
        [Tooltip("Số mạng mỗi màn; tap trúng mũi tên bị chặn mất 1 mạng")]
        [SerializeField] int maxLives = 3;

        const string ProgressKey = "MazeOut.LevelIndex";

        /// <summary>Mũi tên được phép đi (bắt đầu lao ra).</summary>
        public event Action<ArrowView> ArrowMoved;
        /// <summary>Mũi tên bị chặn.</summary>
        public event Action<ArrowView> ArrowBlocked;
        /// <summary>Mũi tên cuối cùng đã bay xong.</summary>
        public event Action LevelCleared;
        /// <summary>Một màn trong danh sách vừa được nạp (tham số: chỉ số, từ 0).</summary>
        public event Action<int> LevelStarted;
        /// <summary>Đã xong màn cuối của danh sách (sau đó quay lại màn đầu).</summary>
        public event Action AllLevelsCleared;
        /// <summary>Số mạng thay đổi (cả khi nạp màn và hồi đầy).</summary>
        public event Action<int> LivesChanged;
        /// <summary>Hết mạng: màn bị khoá cho tới khi chơi lại.</summary>
        public event Action LevelFailed;

        readonly Dictionary<Vector2Int, ArrowView> occupied = new();
        readonly Dictionary<ArrowView, List<Vector2Int>> cellsOf = new();
        RectInt bounds;
        int remaining;
        int levelVersion;
        IReadOnlyList<ArrowData> lastArrows;
        RectInt? lastBounds;

        public int Remaining => remaining;
        public int Lives { get; private set; }
        public int MaxLives => maxLives;
        public bool IsFailed { get; private set; }
        /// <summary>Chỉ số màn đang chơi trong danh sách; -1 nếu đang chơi màn ngoài danh sách.</summary>
        public int CurrentLevelIndex { get; private set; } = -1;
        public int LevelCount => levels.Count;

        void Start()
        {
            if (levels.Count > 0)
            {
                int saved = rememberProgress ? PlayerPrefs.GetInt(ProgressKey, 0) : 0;
                LoadLevelAt(Mathf.Clamp(saved, 0, levels.Count - 1));
            }
            else if (testLevel.Count > 0)
            {
                LoadLevel(testLevel);
            }
        }

        /// <summary>Nạp màn thứ index (từ 0) trong danh sách.</summary>
        public bool LoadLevelAt(int index)
        {
            if (index < 0 || index >= levels.Count)
            {
                Debug.LogError($"Không có màn {index} (danh sách có {levels.Count} màn)");
                return false;
            }
            if (!LoadLevel(levels[index])) return false;

            CurrentLevelIndex = index;
            if (rememberProgress)
            {
                PlayerPrefs.SetInt(ProgressKey, index);
                PlayerPrefs.Save();
            }
            LevelStarted?.Invoke(index);
            return true;
        }

        /// <summary>Sang màn kế; hết danh sách thì báo AllLevelsCleared và quay về màn đầu.</summary>
        public void NextLevel()
        {
            if (levels.Count == 0) return;
            int next = CurrentLevelIndex + 1;
            if (next >= levels.Count)
            {
                AllLevelsCleared?.Invoke();
                next = 0;
            }
            LoadLevelAt(next);
        }

        /// <summary>Chơi lại màn hiện tại từ đầu, hồi đầy mạng.</summary>
        public void RestartLevel()
        {
            if (CurrentLevelIndex >= 0) LoadLevelAt(CurrentLevelIndex);
            else if (lastArrows != null) LoadLevel(lastArrows, lastBounds);
        }

        [ContextMenu("Xoá tiến trình đã lưu")]
        void ResetProgress()
        {
            PlayerPrefs.DeleteKey(ProgressKey);
            Debug.Log("Đã xoá tiến trình, lần chơi sau bắt đầu từ màn 1");
        }

        IEnumerator AdvanceAfterDelay(int version)
        {
            yield return new WaitForSeconds(nextLevelDelay);
            if (version == levelVersion) NextLevel(); // không ai nạp màn khác trong lúc chờ
        }

        public bool LoadLevel(TextAsset file)
        {
            if (LevelLoader.TryLoad(file, out var level, out var error)) return LoadLevel(level);
            Debug.LogError(error);
            return false;
        }

        public bool LoadLevel(LevelData level) => LoadLevel(level.arrows, level.Bounds);

        /// <summary>
        /// Nạp màn chơi. gridBounds: kích thước lưới; bỏ trống thì lấy khung bao mọi mũi tên.
        /// Trả về false (và log lỗi) nếu dữ liệu sai.
        /// </summary>
        public bool LoadLevel(IReadOnlyList<ArrowData> arrows, RectInt? gridBounds = null)
        {
            // 1. Kiểm tra dữ liệu: path hợp lệ, các mũi tên không đè lên nhau / tự cắt nhau.
            var owner = new Dictionary<Vector2Int, int>();
            var cellLists = new List<List<Vector2Int>>(arrows.Count);
            foreach (var data in arrows)
            {
                if (!data.IsValid(out var error))
                {
                    Debug.LogError(error);
                    return false;
                }
                var cells = data.GetCells();
                foreach (var c in cells)
                {
                    if (gridBounds.HasValue && !gridBounds.Value.Contains(c))
                    {
                        var b = gridBounds.Value;
                        Debug.LogError($"Arrow {data.id}: ô {c} nằm ngoài bảng {b.width}x{b.height}");
                        return false;
                    }
                    if (owner.TryGetValue(c, out int other))
                    {
                        Debug.LogError(other == data.id
                            ? $"Arrow {data.id}: path tự cắt tại {c}"
                            : $"Arrow {data.id} đè lên arrow {other} tại {c}");
                        return false;
                    }
                    owner[c] = data.id;
                }
                cellLists.Add(cells);
            }

            // 2. Dựng view và bảng ô → mũi tên.
            levelVersion++;
            CurrentLevelIndex = -1; // LoadLevelAt gán lại nếu màn thuộc danh sách
            bounds = gridBounds ?? ComputeBounds(owner.Keys);
            board.Build(arrows, this, bounds);
            occupied.Clear();
            cellsOf.Clear();
            for (int i = 0; i < board.Views.Count; i++)
            {
                var view = board.Views[i];
                cellsOf[view] = cellLists[i];
                foreach (var c in cellLists[i]) occupied[c] = view;
            }

            remaining = arrows.Count;
            lastArrows = arrows;
            lastBounds = gridBounds;
            IsFailed = false;
            Lives = maxLives;
            LivesChanged?.Invoke(Lives);
            return true;
        }

        public void TryMove(ArrowView arrow)
        {
            if (IsFailed) return;
            if (!cellsOf.TryGetValue(arrow, out var cells)) return;

            if (!IsPathClear(arrow, cells, arrow.Data.Direction, out int stepsToLeave))
            {
                arrow.PlayBlocked();
                ArrowBlocked?.Invoke(arrow);
                LoseLife();
                return;
            }

            // Giải phóng ô ngay để người chơi tap mũi tên tiếp theo không phải chờ animation.
            foreach (var c in cells) occupied.Remove(c);
            cellsOf.Remove(arrow);
            ArrowMoved?.Invoke(arrow);

            // Đầu đi stepsToLeave ô là ra khỏi lưới; thêm độ dài thân (+1 cho đuôi/mũi) để cả thân ra hết.
            // Bay thêm ít nhất exitMargin ô, hoặc đủ ra khỏi phần màn hình quanh bảng nếu lớn hơn.
            float margin = Mathf.Max(exitMargin, board.VisibleMarginCells + 1f);
            float distance = stepsToLeave + (cells.Count - 1) + 1 + margin;
            int version = levelVersion;
            arrow.PlayExit(distance, () =>
            {
                if (version != levelVersion) return; // màn đã bị nạp lại giữa chừng
                if (--remaining > 0 || IsFailed) return;
                LevelCleared?.Invoke();
                if (CurrentLevelIndex >= 0) StartCoroutine(AdvanceAfterDelay(version));
            });
        }

        void LoseLife()
        {
            Lives = Mathf.Max(0, Lives - 1);
            LivesChanged?.Invoke(Lives);
            if (Lives > 0) return;
            IsFailed = true;
            LevelFailed?.Invoke();
        }

        /// <summary>
        /// Đi từng ô từ đầu mũi tên theo dir cho tới khi ra khỏi lưới.
        /// Bị chặn nếu gặp ô của mũi tên khác, hoặc ô thân của chính nó mà lúc đầu tới nơi
        /// thân vẫn chưa rời đi (mũi tên cong quay đầu vào thân mình).
        /// </summary>
        bool IsPathClear(ArrowView arrow, List<Vector2Int> cells, Vector2Int dir, out int steps)
        {
            var c = cells[^1];
            steps = 0;
            while (true)
            {
                c += dir;
                steps++;
                if (!bounds.Contains(c)) return true;
                if (!occupied.TryGetValue(c, out var other)) continue;
                if (other != arrow) return false;

                // Sau k bước, thân còn chiếm cells[k..]; ô cells[i] với i >= k vẫn đang bận.
                if (cells.IndexOf(c) >= steps) return false;
            }
        }

        static RectInt ComputeBounds(IEnumerable<Vector2Int> cells)
        {
            var min = new Vector2Int(int.MaxValue, int.MaxValue);
            var max = new Vector2Int(int.MinValue, int.MinValue);
            foreach (var c in cells)
            {
                min = Vector2Int.Min(min, c);
                max = Vector2Int.Max(max, c);
            }
            return new RectInt(min, max - min + Vector2Int.one);
        }
    }
}
