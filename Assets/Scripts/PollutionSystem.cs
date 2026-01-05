using UnityEngine;

public static class PollutionSourceUtil
{
    public static void AddPointSource(PollutionGrid grid, int x, int y, float rate)
    {
        if (!grid.InBounds(x, y)) return;
        ref PollutionCell cell = ref grid.GetCell(x, y);
        cell.source += rate;
    }

    public static void RemovePointSource(PollutionGrid grid, int x, int y, float rate)
    {
        if (!grid.InBounds(x, y)) return;
        ref PollutionCell cell = ref grid.GetCell(x, y);
        cell.source -= rate;
    }
}

public class PollutionSystem
{
    readonly float spreadRate;
    readonly float decayRate;
    readonly float driftSpeed;

    float noiseTime;

    public float TotalPollution { get; private set; }

    public PollutionSystem(
        float spreadRate = 0.15f,
        float decayRate = 0.01f,
        float driftSpeed = 0.5f)
    {
        this.spreadRate = spreadRate;
        this.decayRate = decayRate;
        this.driftSpeed = driftSpeed;
        noiseTime = Random.value * 100f;
    }

    public void Step(PollutionGrid read, PollutionGrid write, float dt)
    {
        int w = read.Width;
        int h = read.Height;

        noiseTime += dt * driftSpeed;
        TotalPollution = 0f;

        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                ref PollutionCell wc = ref write.GetCell(x, y);
                wc.value = 0f;
                wc.source = read.GetCell(x, y).source;
            }

        for (int y = 0; y < h; y++)
        {
            for (int x = 0; x < w; x++)
            {
                ref readonly PollutionCell c = ref read.GetCell(x, y);
                float value = c.value;

                if (value <= 0.0001f && c.source <= 0f)
                    continue;

                // ---- 1. Add source (soft, not impulse)
                value += c.source * dt;

                // ---- 2. Decay
                value *= Mathf.Exp(-decayRate * dt);

                // ---- 3. Drift direction from smooth noise
                float nx = Mathf.PerlinNoise(x * 0.05f + noiseTime, y * 0.05f) - 0.5f;
                float ny = Mathf.PerlinNoise(x * 0.05f, y * 0.05f + noiseTime) - 0.5f;
                Vector2 drift = new Vector2(nx, ny).normalized;

                // ---- 4. Smear mass to neighbors
                float spread = value * spreadRate;

                Deposit(write, x, y, value - spread);

                Deposit(write, x + Sign(drift.x), y, spread * 0.4f);
                Deposit(write, x, y + Sign(drift.y), spread * 0.4f);
                Deposit(write, x + Sign(drift.x), y + Sign(drift.y), spread * 0.2f);
            }
        }

        // sum for debug / UI
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
                TotalPollution += write.GetCell(x, y).value;
    }

    static void Deposit(PollutionGrid grid, int x, int y, float amount)
    {
        if (amount <= 0f) return;
        if (!grid.InBounds(x, y)) return;
        grid.GetCell(x, y).value += amount;
    }

    static int Sign(float v)
    {
        if (v > 0f) return 1;
        if (v < 0f) return -1;
        return 0;
    }
}
