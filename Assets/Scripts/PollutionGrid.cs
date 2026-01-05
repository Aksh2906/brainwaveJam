using UnityEngine;

public struct PollutionCell
{
    public float value;
    public float source;
}

public sealed class PollutionGrid
{
    public readonly int Width;
    public readonly int Height;

    private readonly PollutionCell[] cells;

    public PollutionGrid(int width, int height)
    {
        Width = width;
        Height = height;
        cells = new PollutionCell[width * height];

        for (int i = 0; i < cells.Length; i++)
        {
            cells[i].value = 0f;
            cells[i].source = 0f;
        }
    }

    public bool InBounds(int x, int y)
    {
        return (uint)x < Width && (uint)y < Height;
    }

    public ref PollutionCell GetCell(int x, int y)
    {
        return ref cells[y * Width + x];
    }

    public void SetCell(int x, int y, PollutionCell cell)
    {
        cells[y * Width + x] = cell;
    }

    public float Sample(float x, float y)
    {
        x = Mathf.Clamp(x, 0f, Width - 1f);
        y = Mathf.Clamp(y, 0f, Height - 1f);

        int x0 = Mathf.FloorToInt(x);
        int y0 = Mathf.FloorToInt(y);
        int x1 = Mathf.Min(x0 + 1, Width - 1);
        int y1 = Mathf.Min(y0 + 1, Height - 1);

        float fx = x - x0;
        float fy = y - y0;

        float p00 = cells[y0 * Width + x0].value;
        float p10 = cells[y0 * Width + x1].value;
        float p01 = cells[y1 * Width + x0].value;
        float p11 = cells[y1 * Width + x1].value;

        float p0 = Mathf.Lerp(p00, p10, fx);
        float p1 = Mathf.Lerp(p01, p11, fx);

        return Mathf.Lerp(p0, p1, fy);
    }
}
