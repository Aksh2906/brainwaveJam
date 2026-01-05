using UnityEngine;

[RequireComponent(typeof(MeshRenderer))]
public class WorldRenderer : MonoBehaviour
{
    [Header("Rendering Settings")]
    [SerializeField] Color groundColor = new Color(0.55f, 0.4f, 0.2f); // Brown
    [SerializeField] Color waterColor = new Color(0.2f, 0.4f, 0.8f);   // Blue
    [SerializeField] Color emitterColor = new Color(1f, 0f, 0f);      // Red
    [SerializeField] Color absorberColor = new Color(0f, 0.8f, 0f);    // Green
    [SerializeField] float cellSize = 1f;

    [Header("Texture Resolution")]
    [Tooltip("Texture resolution. 0 = match grid resolution")]
    [SerializeField] int textureWidth = 0;
    [SerializeField] int textureHeight = 0;

    Texture2D texture;
    Grid worldGrid;
    MeshRenderer meshRenderer;

    void Start()
    {
        meshRenderer = GetComponent<MeshRenderer>();
        worldGrid = GameManager.Instance.GetWorldGrid();

        if (worldGrid == null)
        {
            Debug.LogError("[WorldRenderer] World grid not found!");
            return;
        }

        // Use grid resolution if texture size not specified
        int texWidth = textureWidth > 0 ? textureWidth : worldGrid.Width;
        int texHeight = textureHeight > 0 ? textureHeight : worldGrid.Height;

        // Create texture
        texture = new Texture2D(texWidth, texHeight, TextureFormat.RGB24, false);
        texture.filterMode = FilterMode.Point; // Crisp pixels for grid
        texture.wrapMode = TextureWrapMode.Clamp;

        meshRenderer.material.mainTexture = texture;

        // Render terrain
        RenderTerrain();

        // Scale quad to match world grid size
        float worldWidth = worldGrid.Width * cellSize;
        float worldHeight = worldGrid.Height * cellSize;
        transform.localScale = new Vector3(worldWidth, worldHeight, 1f);

        Debug.Log($"[WorldRenderer] Rendered {texWidth}x{texHeight} texture for {worldGrid.Width}x{worldGrid.Height} grid");
    }

    void RenderTerrain()
    {
        int texWidth = texture.width;
        int texHeight = texture.height;

        for (int y = 0; y < texHeight; y++)
        {
            for (int x = 0; x < texWidth; x++)
            {
                // Map texture coordinates to grid coordinates
                float gridX = (float)x / texWidth * worldGrid.Width;
                float gridY = (float)y / texHeight * worldGrid.Height;

                int gx = Mathf.FloorToInt(gridX);
                int gy = Mathf.FloorToInt(gridY);

                // Clamp to grid bounds
                gx = Mathf.Clamp(gx, 0, worldGrid.Width - 1);
                gy = Mathf.Clamp(gy, 0, worldGrid.Height - 1);

                // Get terrain type
                ref Cell cell = ref worldGrid.GetCell(gx, gy);

                Color color;

                if (cell.pollutionRole == PollutionRole.Emitter)
                {
                    color = emitterColor;
                }
                else if (cell.pollutionRole == PollutionRole.Absorber)
                {
                    color = absorberColor;
                }
                else
                {
                    color = cell.terrainType switch
                    {
                        BaseTerrainType.Ground => groundColor,
                        BaseTerrainType.Water => waterColor,
                        BaseTerrainType.Road => Color.gray,
                        _ => Color.magenta // Error color for unhandled types
                    };
                }

                texture.SetPixel(x, y, color);
            }
        }

        texture.Apply(false);
    }

    void Update()
    {
       
        // For now, terrain is static after generation
    }
}
