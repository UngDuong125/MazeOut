using System.IO;
using UnityEditor;
using UnityEngine;

namespace MazeOut.EditorTools
{
    /// <summary>
    /// Dựng prefab Assets/Prefabs/Arrow.prefab. Tự chạy một lần nếu prefab chưa có;
    /// có thể dựng lại qua menu Tools/MazeOut/Rebuild Arrow Prefab.
    /// </summary>
    [InitializeOnLoad]
    static class ArrowPrefabBuilder
    {
        const string PrefabPath = "Assets/Prefabs/Arrow.prefab";
        const string SpriteMaterialPath =
            "Packages/com.unity.render-pipelines.universal/Runtime/Materials/Sprite-Unlit-Default.mat";

        static ArrowPrefabBuilder()
        {
            EditorApplication.delayCall += () =>
            {
                if (!File.Exists(PrefabPath)) Build();
            };
        }

        [MenuItem("Tools/MazeOut/Rebuild Arrow Prefab")]
        static void Build()
        {
            var material = AssetDatabase.LoadAssetAtPath<Material>(SpriteMaterialPath);
            if (material == null)
            {
                Debug.LogError($"Không tìm thấy material {SpriteMaterialPath}");
                return;
            }

            var root = new GameObject("Arrow");
            var view = root.AddComponent<ArrowView>();
            var hitArea = root.AddComponent<EdgeCollider2D>();
            hitArea.edgeRadius = 0.4f;

            var body = CreateLine(root.transform, "Body", material, sortingOrder: 0);
            body.numCornerVertices = 4;
            body.numCapVertices = 4;
            body.widthCurve = AnimationCurve.Constant(0f, 1f, 1f);
            body.widthMultiplier = 0.22f;

            var head = CreateLine(root.transform, "Head", material, sortingOrder: 1);
            head.widthCurve = AnimationCurve.Linear(0f, 1f, 1f, 0f); // đáy rộng → mũi nhọn = tam giác
            head.widthMultiplier = 0.55f;

            // Hình xem trước trong prefab: mũi tên 2 ô hướng sang phải.
            body.positionCount = 2;
            body.SetPositions(new[] { new Vector3(-1.3f, 0f), Vector3.zero });
            head.positionCount = 2;
            head.SetPositions(new[] { Vector3.zero, new Vector3(0.4f, 0f) });
            hitArea.SetPoints(new System.Collections.Generic.List<Vector2>
                { new(-1.3f, 0f), Vector2.zero, new(0.4f, 0f) });

            var so = new SerializedObject(view);
            so.FindProperty("body").objectReferenceValue = body;
            so.FindProperty("head").objectReferenceValue = head;
            so.FindProperty("hitArea").objectReferenceValue = hitArea;
            so.ApplyModifiedPropertiesWithoutUndo();

            Directory.CreateDirectory(Path.GetDirectoryName(PrefabPath));
            PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
            Object.DestroyImmediate(root);
            Debug.Log($"Đã tạo {PrefabPath}");
        }

        static LineRenderer CreateLine(Transform parent, string name, Material material, int sortingOrder)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var lr = go.AddComponent<LineRenderer>();
            lr.useWorldSpace = false;
            lr.sharedMaterial = material;
            lr.alignment = LineAlignment.TransformZ;
            lr.textureMode = LineTextureMode.Stretch;
            lr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            lr.receiveShadows = false;
            lr.sortingOrder = sortingOrder;
            lr.startColor = lr.endColor = Color.white;
            return lr;
        }
    }
}
