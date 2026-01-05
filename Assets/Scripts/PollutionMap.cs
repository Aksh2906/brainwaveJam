using UnityEngine;

[RequireComponent(typeof(MeshRenderer))]
public sealed class PollutionMap : MonoBehaviour
{
    public Gradient pollutionGradient;
    public float maxPollution = 10f;

    [Header("Rendering Resolution")]
    [Tooltip("Texture width for rendering. Independent of simulation grid.")]
    public int textureWidth = 256;
    [Tooltip("Texture height for rendering. Independent of simulation grid.")]
    public int textureHeight = 256;

    public float transperancy  = 1f;

    Texture2D texture;
    PollutionGrid pollutionGrid;
    MeshRenderer meshRenderer;

    void Start()
    {
        meshRenderer = GetComponent<MeshRenderer>();
        pollutionGrid = GameManager.Instance.GetPollutionGrid();

        // Create texture with independent resolution
        texture = new Texture2D(
            textureWidth,
            textureHeight,
            TextureFormat.RGBA32,
            false
        );

        texture.filterMode = FilterMode.Bilinear;
        texture.wrapMode = TextureWrapMode.Clamp;

        meshRenderer.material.mainTexture = texture;

        UpdateTexture(); // initial draw

        float desiredWidth = 7f;
        float aspect = (float)textureHeight / textureWidth;

      
    }

    void Update()
    {
        // Rendering samples simulation data at its own frequency
        // This is independent of simulation tick rate
        UpdateTexture();
    }

    void UpdateTexture()
    {
        // Sample pollution grid at render resolution
        // This maps render pixels to simulation grid coordinates
        for (int y = 0; y < textureHeight; y++)
        {
            for (int x = 0; x < textureWidth; x++)
            {
                // Map texture coordinates to pollution grid coordinates
                float gridX = (float)x / textureWidth * pollutionGrid.Width;
                float gridY = (float)y / textureHeight * pollutionGrid.Height;

                // Sample pollution value with bilinear interpolation
                float p = pollutionGrid.Sample(gridX, gridY);

                float t = Mathf.Clamp01(p / maxPollution);
                Color c = pollutionGradient.Evaluate(t);
                c.a = transperancy;
                texture.SetPixel(x, y, c);

            }
        }

        texture.Apply(false);
    }
}
