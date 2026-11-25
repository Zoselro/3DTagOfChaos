using System.Collections.Generic;
using UnityEngine;

// Request1009Plan.md §106 W2 — 맵마다 위에서 내려다본 지도 그림과 그 그림이 덮는 세계 사각형(북 = 위). MinimapBaker가 굽고 MonsterWarpMapView가 쓴다.
// 진저브레드처럼 지하가 있는 맵은 층을 여러 개 가진다(층마다 그림 + 이 층에 속하는 높이 범위).
[CreateAssetMenu(menuName = "TagOfChaos/Escape/Minimap Catalog")]
public class MinimapCatalogSO : ScriptableObject
{
    public const string ResourcePath = "Escape/MinimapCatalog";

    [System.Serializable]
    public class Layer
    {
        [SerializeField] private string label;
        [SerializeField] private Texture2D image;
        [SerializeField] private float minY = float.NegativeInfinity, maxY = float.PositiveInfinity;
        public string Label => label;
        public Texture2D Image => image;
        public bool Contains(float y) => y >= minY && y < maxY;
        public Layer(string label, Texture2D image, float minY, float maxY) { this.label = label; this.image = image; this.minY = minY; this.maxY = maxY; }
    }

    [System.Serializable]
    public class Entry
    {
        [SerializeField] private string map;
        [SerializeField] private Vector2 worldMin;   // 그림 왼쪽 아래 = (x, z)
        [SerializeField] private float worldSize;    // 정사각형 한 변(m)
        [SerializeField] private List<Layer> layers = new List<Layer>();
        public string Map => map;
        public Vector2 WorldMin => worldMin;
        public float WorldSize => worldSize;
        public IReadOnlyList<Layer> Layers => layers;
        public Entry(string map, Vector2 worldMin, float worldSize, List<Layer> layers) { this.map = map; this.worldMin = worldMin; this.worldSize = worldSize; this.layers = layers; }

        // 이 높이가 속하는 층(없으면 0번).
        public int LayerOf(float y)
        {
            for (int i = 0; i < layers.Count; i++) if (layers[i].Contains(y)) return i;
            return 0;
        }
    }

    [SerializeField] private List<Entry> entries = new List<Entry>();

    private static MinimapCatalogSO cached;
    public static MinimapCatalogSO Current
    {
        get
        {
            if (cached == null) cached = Resources.Load<MinimapCatalogSO>(ResourcePath);
            return cached;
        }
    }

    public IReadOnlyList<Entry> Entries => entries;

    public Entry For(string map)
    {
        foreach (Entry e in entries) if (e != null && e.Map == map && e.Layers.Count > 0 && e.Layers[0].Image != null) return e;
        return null;
    }

#if UNITY_EDITOR
    public void EditorSet(Entry entry)
    {
        entries.RemoveAll(e => e == null || e.Map == entry.Map);
        entries.Add(entry);
    }
#endif
}
