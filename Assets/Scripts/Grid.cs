using UnityEngine;

public enum BaseTerrainType : int 
{
    Ground = 0,
    Water = 1,
    Road = 2,
    OutOfBounds = 3
}

public enum PollutionRole : int
{
    None = 0,
    Emitter = 1,
    Absorber = 2
}

public struct Cell
{
    public int x;
    public int y;
    public BaseTerrainType terrainType;
    public PollutionRole pollutionRole;
    public float pollutionRate;
    public bool isSelected;
}

public sealed class Grid
{
    public readonly int Width;
    public readonly int Height;

    private readonly Cell[] cells;

    public Grid(int width, int height)
    {
        Width = width;
        Height = height;
        cells = new Cell[width * height];

        for (int i = 0; i < cells.Length; i++)
        {
            int x = i % Width;
            int y = i / Width;
            cells[i].x = x;
            cells[i].y = y;
            cells[i].terrainType = BaseTerrainType.Ground;
            cells[i].pollutionRole = PollutionRole.None;
            cells[i].pollutionRate = 0f;
            cells[i].isSelected = false;
        }
    }

    public bool InBounds(int x, int y)
    {
        return (uint)x < Width && (uint)y < Height;
    }

    public ref Cell GetCell(int x, int y)
    {
        return ref cells[y * Width + x];
    }

    public void SetCell(int x, int y, Cell cell)
    {
        cells[y * Width + x] = cell;
    }

    public void WorldToGrid(Vector3 worldPos, out int x, out int y)
    {
        x = Mathf.FloorToInt(worldPos.x);
        y = Mathf.FloorToInt(worldPos.z);
    }

    public Vector3 GridToWorld(int x, int y, float yOffset = 0f)
    {
        return new Vector3(x + 0.5f, yOffset, y + 0.5f);
    }

    public string GetCellInfoText(int x, int y, PollutionGrid pollutionGrid = null)
    {
        if (!InBounds(x, y))
            return "No Cell Selected";

        ref Cell cell = ref GetCell(x, y);

        string pollutionInfo = "N/A";
        if (pollutionGrid != null)
        {
            float pX = (float)x / Width * pollutionGrid.Width;
            float pY = (float)y / Height * pollutionGrid.Height;
            pollutionInfo = $"{pollutionGrid.Sample(pX, pY):F3}";
        }

        string terrainColor = cell.terrainType switch
        {
            BaseTerrainType.Ground => "#8B4513",
            BaseTerrainType.Water => "#4169E1",
            BaseTerrainType.Road => "#808080",
            _ => "#FF00FF"
        };

        string roleInfo = cell.pollutionRole switch
        {
            PollutionRole.Emitter => $"<color=#FF4444>Emitter (+{cell.pollutionRate:F2})</color>",
            PollutionRole.Absorber => $"<color=#44FF44>Absorber ({cell.pollutionRate:F2})</color>",
            _ => "None"
        };

        return $"<b>Cell ({x}, {y})</b>\n" +
               $"Terrain: <color={terrainColor}>{cell.terrainType}</color>\n" +
               $"Role: {roleInfo}\n" +
               $"Pollution: {pollutionInfo}";
    }
}

