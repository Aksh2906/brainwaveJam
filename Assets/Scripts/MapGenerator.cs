using UnityEngine;
using System.Collections.Generic;

public class MapGenerator : MonoBehaviour
{
    enum TileType
    {
        Empty,
        Ground,
        Water,
        Edge
    }

    [Header("Input")]
    [SerializeField] Texture2D mapTexture;
    [SerializeField] float tileSize = 1f;

    [Header("Water")]
    [Range(0f, 1f)]
    [SerializeField] float waterCoverage = 0.25f;
    [SerializeField] float waterNoiseScale = 0.02f;

    [Header("Rendering")]
    [SerializeField] Shader shader;
    [SerializeField] Texture2D terrainAtlas; // 2x2 atlas (ground / water / edge)

    int width;
    int height;
    Color32[] pixels;
    TileType[,] grid;

    void Start()
    {
        GenerateGrid();
        BuildMesh();
    }

    // ---------------- GRID ----------------

    void GenerateGrid()
    {
        width = mapTexture.width;
        height = mapTexture.height;
        pixels = mapTexture.GetPixels32();

        grid = new TileType[width, height];

        for (int y = 0; y < height; y++)
            for (int x = 0; x < width; x++)
                grid[x, y] = GetTileType(x, y);
    }

    bool IsLand(Color32 c)
    {
        return c.r < 240 || c.g < 240 || c.b < 240;
    }

    bool IsEdge(int x, int y)
    {
        for (int oy = -1; oy <= 1; oy++)
            for (int ox = -1; ox <= 1; ox++)
            {
                int nx = x + ox;
                int ny = y + oy;

                if (nx < 0 || ny < 0 || nx >= width || ny >= height)
                    return true;

                if (!IsLand(pixels[nx + ny * width]))
                    return true;
            }
        return false;
    }

    bool IsWater(int x, int y)
    {
        float n = Mathf.PerlinNoise(
            x * waterNoiseScale,
            y * waterNoiseScale
        );

        return n < waterCoverage;
    }

    TileType GetTileType(int x, int y)
    {
        if (!IsLand(pixels[x + y * width]))
            return TileType.Empty;

        if (IsEdge(x, y))
            return TileType.Edge;

        if (IsWater(x, y))
            return TileType.Water;

        return TileType.Ground;
    }

    // ---------------- MESH ----------------

    void BuildMesh()
    {
        List<Vector3> vertices = new();
        List<int> triangles = new();
        List<Vector2> uvs = new();

        int vertIndex = 0;

        for (int y = 0; y < height; y++)
            for (int x = 0; x < width; x++)
            {
                TileType type = grid[x, y];
                if (type == TileType.Empty)
                    continue;

                Vector3 basePos = new Vector3(x * tileSize, 0f, y * tileSize);

                vertices.Add(basePos);
                vertices.Add(basePos + new Vector3(tileSize, 0, 0));
                vertices.Add(basePos + new Vector3(tileSize, 0, tileSize));
                vertices.Add(basePos + new Vector3(0, 0, tileSize));

                triangles.Add(vertIndex + 0);
                triangles.Add(vertIndex + 2);
                triangles.Add(vertIndex + 1);

                triangles.Add(vertIndex + 0);
                triangles.Add(vertIndex + 3);
                triangles.Add(vertIndex + 2);

                uvs.AddRange(GetUVs(type));

                vertIndex += 4;
            }

        Mesh mesh = new Mesh();
        mesh.indexFormat = vertices.Count > 65535
            ? UnityEngine.Rendering.IndexFormat.UInt32
            : UnityEngine.Rendering.IndexFormat.UInt16;

        mesh.SetVertices(vertices);
        mesh.SetTriangles(triangles, 0);
        mesh.SetUVs(0, uvs);
        mesh.RecalculateNormals();

        var mf = gameObject.AddComponent<MeshFilter>();
        var mr = gameObject.AddComponent<MeshRenderer>();

        mf.sharedMesh = mesh;

        Material mat = new Material(shader);
        mat.mainTexture = terrainAtlas;
        mr.sharedMaterial = mat;
    }

    // ---------------- UVS ----------------

    Vector2[] GetUVs(TileType type)
    {
        // Atlas layout:
        // [ Ground | Edge ]
        // [ Water  | unused ]

        Vector2 uv00;
        Vector2 uv11;

        switch (type)
        {
            case TileType.Ground: uv00 = new(0f, 0.5f); uv11 = new(0.5f, 1f); break;
            case TileType.Edge: uv00 = new(0.5f, 0.5f); uv11 = new(1f, 1f); break;
            case TileType.Water: uv00 = new(0f, 0f); uv11 = new(0.5f, 0.5f); break;
            default: return null;
        }

        return new[]
        {
            uv00,
            new Vector2(uv11.x, uv00.y),
            uv11,
            new Vector2(uv00.x, uv11.y)
        };
    }
}
