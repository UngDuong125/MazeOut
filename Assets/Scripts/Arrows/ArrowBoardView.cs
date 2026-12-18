using System.Collections.Generic;
using UnityEngine;

namespace MazeOut
{
    /// <summary>
    /// Nhận danh sách mũi tên từ loader và sinh ArrowView.
    /// Tâm bảng nằm đúng vị trí của transform này; camera (nếu gán) được chỉnh vừa khung bảng.
    /// </summary>
    public class ArrowBoardView : MonoBehaviour
    {
        [SerializeField] ArrowView arrowPrefab;
        [SerializeField] float cellSize = 1f;

        [Header("Camera")]
        [Tooltip("Camera orthographic sẽ được căn giữa và zoom vừa bảng mỗi khi nạp màn. Để trống thì bỏ qua.")]
        [SerializeField] Camera fitCamera;
        [Tooltip("Khoảng trống quanh bảng, đơn vị ô")]
        [SerializeField] float cameraPadding = 0.75f;
        [Tooltip("Phần chiều cao màn hình chừa ra ở MỖI phía trên/dưới cho HUD (0.1 = 10%)")]
        [Range(0f, 0.3f)]
        [SerializeField] float screenReserveY = 0.1f;

        readonly List<ArrowView> views = new();
        Transform content;

        public float CellSize => cellSize;
        public IReadOnlyList<ArrowView> Views => views;

        /// <summary>Khoảng nhìn thấy lớn nhất từ mép bảng tới mép màn hình, đơn vị ô (0 nếu không gán camera).</summary>
        public float VisibleMarginCells { get; private set; }

        public void Build(IReadOnlyList<ArrowData> arrows, IArrowGame game, RectInt bounds)
        {
            Clear();

            if (content == null)
            {
                content = new GameObject("Arrows").transform;
                content.SetParent(transform, false);
            }
            // Dời gốc lưới để tâm bảng trùng với board.
            Vector2 center = ((Vector2)bounds.min + (Vector2)(bounds.size - Vector2Int.one) * 0.5f) * cellSize;
            content.localPosition = -center;

            foreach (var data in arrows)
            {
                var view = Instantiate(arrowPrefab, content);
                view.name = $"Arrow_{data.id}";
                view.Init(data, game, cellSize);
                views.Add(view);
            }

            FitCamera(bounds);
        }

        public void Clear()
        {
            foreach (var v in views)
                if (v) Destroy(v.gameObject);
            views.Clear();
        }

        void FitCamera(RectInt bounds)
        {
            VisibleMarginCells = 0f;
            if (fitCamera == null) return;
            var cam = fitCamera.transform;
            cam.position = new Vector3(transform.position.x, transform.position.y, cam.position.z);
            float halfH = (bounds.height * 0.5f + cameraPadding) * cellSize;
            float halfW = (bounds.width * 0.5f + cameraPadding) * cellSize;
            float size = Mathf.Max(halfH / (1f - 2f * screenReserveY), halfW / fitCamera.aspect);
            fitCamera.orthographicSize = size;

            float extraY = size - bounds.height * 0.5f * cellSize;
            float extraX = size * fitCamera.aspect - bounds.width * 0.5f * cellSize;
            VisibleMarginCells = Mathf.Max(extraX, extraY) / cellSize;
        }
    }
}
