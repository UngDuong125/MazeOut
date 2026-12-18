using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;

namespace MazeOut
{
    /// <summary>
    /// View rất mỏng của 1 mũi tên: vẽ path, chuyển tap cho game, chạy animation.
    /// Không chứa luật chơi.
    /// Toạ độ local: ô (x, y) nằm tại (x, y) * cellSize so với board cha.
    /// </summary>
    public class ArrowView : MonoBehaviour
    {
        [SerializeField] LineRenderer body;
        [SerializeField] LineRenderer head;
        [SerializeField] EdgeCollider2D hitArea;

        [Header("Hình dạng (đơn vị: ô)")]
        [SerializeField] float bodyWidth = 0.22f;
        [SerializeField] float headWidth = 0.55f;
        [SerializeField] float headLength = 0.4f;
        [SerializeField] float tailStub = 0.3f;
        [SerializeField] float tapRadius = 0.4f;

        [Header("Animation")]
        [Tooltip("Tốc độ cuối khi lao ra, ô/giây")]
        [SerializeField] float exitSpeed = 20f;
        [SerializeField] float shakeDuration = 0.25f;
        [Tooltip("Biên độ rung, đơn vị ô")]
        [SerializeField] float shakeAmplitude = 0.08f;

        public ArrowData Data { get; private set; }
        public bool IsMoving { get; private set; }

        IArrowGame game;
        float cell;
        Vector2 dir;
        float length;
        Coroutine shake;

        // Polyline local: đầu đuôi ngắn, rồi tâm các ô then chốt của path (đuôi → đầu).
        readonly List<Vector2> points = new();
        readonly List<float> cumulative = new();

        public void Init(ArrowData data, IArrowGame game, float cellSize)
        {
            Data = data;
            this.game = game;
            cell = cellSize;
            dir = data.Direction;

            transform.localPosition = Vector3.zero;
            transform.localRotation = Quaternion.identity;

            var path = data.path;
            Vector2 firstDir = path.Count >= 2 ? ArrowData.Step(path[0], path[1]) : dir;

            points.Clear();
            points.Add(((Vector2)path[0] - firstDir * tailStub) * cell);
            foreach (var c in path) points.Add((Vector2)c * cell);

            cumulative.Clear();
            cumulative.Add(0f);
            for (int i = 1; i < points.Count; i++)
                cumulative.Add(cumulative[i - 1] + Vector2.Distance(points[i - 1], points[i]));
            length = cumulative[^1];

            body.widthMultiplier = bodyWidth * cell;
            head.widthMultiplier = headWidth * cell;
            // Phần tử thêm từ Inspector có thể có alpha = 0 → vô hình; mặc định trắng.
            var color = data.color.a > 0f ? data.color : Color.white;
            body.startColor = body.endColor = color;
            head.startColor = head.endColor = color;

            var hit = new List<Vector2>(points) { points[^1] + dir * (headLength * cell) };
            hitArea.SetPoints(hit);
            hitArea.edgeRadius = tapRadius * cell;
            hitArea.enabled = true;

            IsMoving = false;
            Draw(0f);
        }

        void OnMouseDown()
        {
            if (IsMoving) return;
            // OnMouseDown không tự biết UI đang che: bỏ qua tap rơi vào nút/bảng UI.
            if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject()) return;
            game?.TryMove(this);
        }

        /// <summary>
        /// Trượt theo path rồi lao thẳng ra ngoài. distanceCells: quãng đường đầu mũi tên
        /// phải đi (game tính, nên ≥ khoảng cách tới mép lưới + độ dài mũi tên).
        /// Xong thì gọi onComplete rồi tự huỷ.
        /// </summary>
        public void PlayExit(float distanceCells, Action onComplete = null)
        {
            if (IsMoving) return;
            IsMoving = true;
            hitArea.enabled = false;
            StopShake();
            StartCoroutine(ExitRoutine(distanceCells * cell, onComplete));
        }

        /// <summary>Bị chặn: rung nhẹ theo hướng mũi tên.</summary>
        public void PlayBlocked()
        {
            if (IsMoving) return;
            StopShake();
            shake = StartCoroutine(ShakeRoutine());
        }

        IEnumerator ExitRoutine(float distance, Action onComplete)
        {
            // ease(t) = 0.4t + 0.6t²  → khởi động có đà, tăng tốc dần, vận tốc cuối = 1.6 * d / T
            float duration = Mathf.Max(0.12f, 1.6f * distance / (exitSpeed * cell));
            for (float t = 0f; t < 1f; t += Time.deltaTime / duration)
            {
                float eased = t * (0.4f + 0.6f * t);
                Draw(Mathf.Lerp(0f, distance, eased));
                yield return null;
            }
            Draw(distance);
            onComplete?.Invoke();
            Destroy(gameObject);
        }

        IEnumerator ShakeRoutine()
        {
            for (float t = 0f; t < 1f; t += Time.deltaTime / shakeDuration)
            {
                float offset = Mathf.Sin(t * Mathf.PI * 6f) * (1f - t) * shakeAmplitude * cell;
                transform.localPosition = (Vector3)(dir * offset);
                yield return null;
            }
            transform.localPosition = Vector3.zero;
            shake = null;
        }

        void StopShake()
        {
            if (shake != null) StopCoroutine(shake);
            shake = null;
            transform.localPosition = Vector3.zero;
        }

        /// <summary>Vẽ mũi tên sau khi đã trượt quãng d dọc theo path (kiểu rắn).</summary>
        void Draw(float d)
        {
            float start = d, end = d + length;

            int n = 0;
            body.positionCount = points.Count + 2; // tối đa: điểm đầu + mọi đỉnh + điểm cuối
            body.SetPosition(n++, Sample(start));
            for (int i = 0; i < points.Count; i++)
                if (cumulative[i] > start && cumulative[i] < end)
                    body.SetPosition(n++, points[i]);
            Vector2 tip = Sample(end);
            body.SetPosition(n++, tip);
            body.positionCount = n;

            head.positionCount = 2;
            head.SetPosition(0, tip);
            head.SetPosition(1, tip + dir * (headLength * cell));
        }

        /// <summary>Điểm tại quãng s trên polyline; quá đầu thì kéo dài thẳng theo dir.</summary>
        Vector2 Sample(float s)
        {
            if (s <= 0f) return points[0];
            if (s >= length) return points[^1] + dir * (s - length);
            int i = 1;
            while (cumulative[i] < s) i++;
            float t = Mathf.InverseLerp(cumulative[i - 1], cumulative[i], s);
            return Vector2.Lerp(points[i - 1], points[i], t);
        }
    }
}
