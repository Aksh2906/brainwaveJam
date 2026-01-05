using System.Collections.Generic;
using UnityEngine;
using TMPro;

public class GameManager : MonoBehaviour
{
    public static GameManager Instance { get; private set; }

    [Header("World Grid Configuration")]
    public int worldWidth = 512;
    public int worldHeight = 512;

    [Header("River Generation")]
    [SerializeField] int branchCount = 4;
    [SerializeField] float mainRiverWidth = 14f;
    [SerializeField] float branchWidth = 6f;
    [SerializeField] float meanderStrength = 30f;
    [SerializeField] int riverSeed = 42;

    [Header("Pond Generation")]
    [SerializeField] float pondNoiseScale = 0.08f;
    [SerializeField] float pondThreshold = 0.7f;
    [SerializeField] int pondSeed = 789;

    [Header("Pollution Grid Configuration")]
    public int pollutionWidth = 64;
    public int pollutionHeight = 64;

    [Header("Pollution Sources")]
    [SerializeField] int initialPollutionSources = 15;
    [SerializeField] float minPollutionRate = 1f;
    [SerializeField] float maxPollutionRate = 5f;
    [SerializeField] int pollutionSourceSeed = 123;

    [Header("Pollution Absorbers (Plants)")]
    [SerializeField] int absorberPatchCount = 20;
    [SerializeField] int absorbersPerPatch = 8;
    [SerializeField] float absorberPatchRadius = 4f;
    [SerializeField] float minAbsorptionRate = 0.05f;
    [SerializeField] float maxAbsorptionRate = 0.2f;
    [SerializeField] int absorberSeed = 456;

    [Header("Simulation Settings")]
    public float pollutionTickRate = 10f;
    public float worldTickRate = 1f;
    [SerializeField] float spreadRate = 0.15f;
    [SerializeField] float decayRate = 0.01f;
    [SerializeField] float driftSpeed = 0.5f;

    [Header("UI")]
    [SerializeField] TextMeshProUGUI totalPollutionText;

    Grid worldGrid;
    float worldAccumulator;
    float worldTickDt;

    PollutionGrid pollutionGridA;
    PollutionGrid pollutionGridB;
    PollutionGrid readPollutionGrid;
    PollutionGrid writePollutionGrid;

    PollutionSystem pollutionSystem;
    float pollutionAccumulator;
    float pollutionTickDt;

    List<RiverSegment> allRivers = new List<RiverSegment>();

    void Awake()
    {
        Instance = this;

        worldGrid = new Grid(worldWidth, worldHeight);
        GenerateTerrainTypes();
        worldTickDt = 1f / worldTickRate;

        pollutionGridA = new PollutionGrid(pollutionWidth, pollutionHeight);
        pollutionGridB = new PollutionGrid(pollutionWidth, pollutionHeight);

        readPollutionGrid = pollutionGridA;
        writePollutionGrid = pollutionGridB;

        pollutionSystem = new PollutionSystem(spreadRate, decayRate, driftSpeed);
        pollutionTickDt = 1f / pollutionTickRate;

        PlaceRandomPollutionSources(
            initialPollutionSources, 
            minPollutionRate, 
            maxPollutionRate, 
            pollutionSourceSeed
        );

        PlaceAbsorberPatches(
            absorberPatchCount,
            absorbersPerPatch,
            absorberPatchRadius,
            minAbsorptionRate,
            maxAbsorptionRate,
            absorberSeed
        );
    }

    void GenerateTerrainTypes()
    {
        Random.InitState(riverSeed);
        allRivers.Clear();

        int width = worldGrid.Width;
        int height = worldGrid.Height;

        for (int y = 0; y < height; y++)
        {
            for (int x = 0; x < width; x++)
            {
                ref Cell cell = ref worldGrid.GetCell(x, y);
                cell.terrainType = BaseTerrainType.Ground;
            }
        }

        Vector2 mainStart = new Vector2(width * 0.5f, 0);
        Vector2 mainEnd = new Vector2(width * 0.5f, height);
        
        RiverSegment mainRiver = CreateRiverSegment(mainStart, mainEnd, mainRiverWidth, Random.Range(0f, 1000f));
        allRivers.Add(mainRiver);

        float segmentHeight = height / (float)(branchCount + 1);
        
        for (int i = 0; i < branchCount; i++)
        {
            float branchY = segmentHeight * (i + 1);
            float branchT = branchY / height;
            Vector2 branchPoint = GetPointOnRiver(mainRiver, branchT);

            bool goLeft = (i % 2 == 0);
            float targetX = goLeft ? 0 : width;
            
            float targetY = branchY + Random.Range(-segmentHeight * 0.5f, segmentHeight * 0.8f);
            targetY = Mathf.Clamp(targetY, 0, height);

            Vector2 branchEnd = new Vector2(targetX, targetY);
            float width_var = branchWidth * (0.8f + Random.Range(0f, 0.4f));
            
            RiverSegment branch = CreateRiverSegment(branchPoint, branchEnd, width_var, Random.Range(0f, 1000f));
            allRivers.Add(branch);

            if (Random.value > 0.3f)
            {
                float subT = Random.Range(0.3f, 0.7f);
                Vector2 subPoint = GetPointOnRiver(branch, subT);
                
                float subTargetY = Random.value > 0.5f ? 0 : height;
                float subTargetX = Mathf.Lerp(branchPoint.x, targetX, Random.Range(0.5f, 1f));
                
                Vector2 subEnd = new Vector2(subTargetX, subTargetY);
                RiverSegment subBranch = CreateRiverSegment(subPoint, subEnd, width_var * 0.6f, Random.Range(0f, 1000f));
                allRivers.Add(subBranch);
            }
        }

        CarveRiversAndPonds();
    }

    Vector2 GetPointOnRiver(RiverSegment river, float t)
    {
        if (river.points.Count < 2) return river.points[0];

        float indexF = t * (river.points.Count - 1);
        int index = Mathf.FloorToInt(indexF);
        index = Mathf.Clamp(index, 0, river.points.Count - 2);
        
        float localT = indexF - index;
        return Vector2.Lerp(river.points[index], river.points[index + 1], localT);
    }

    RiverSegment CreateRiverSegment(Vector2 start, Vector2 end, float width, float noiseOffset)
    {
        List<Vector2> points = new List<Vector2>();
        List<float> widths = new List<float>();

        int smoothSteps = 3;
        Vector2 lastPoint = start;

        points.Add(start);
        widths.Add(width);

        for (int i = 0; i < smoothSteps; i++)
        {
            float t = (float)(i + 1) / (smoothSteps + 1);
            Vector2 pt = Vector2.Lerp(start, end, t);

            float deviation = Mathf.PerlinNoise(pt.x * 0.1f + noiseOffset, pt.y * 0.1f + noiseOffset) * meanderStrength;
            pt.x += deviation - meanderStrength * 0.5f;

            points.Add(pt);
            widths.Add(width);
            lastPoint = pt;
        }

        points.Add(end);
        widths.Add(width);

        RiverSegment riverSegment = new RiverSegment();
        riverSegment.points = points;
        riverSegment.widths = widths;

        return riverSegment;
    }

    void CarveRiversAndPonds()
    {
        int width = worldGrid.Width;
        int height = worldGrid.Height;

        Random.InitState(pondSeed);

        for (int y = 0; y < height; y++)
        {
            for (int x = 0; x < width; x++)
            {
                ref Cell cell = ref worldGrid.GetCell(x, y);

                float minDist = float.MaxValue;
                foreach (var river in allRivers)
                {
                    float dist = river.GetDistanceToRiver(x, y);
                    minDist = Mathf.Min(minDist, dist);
                }

                if (minDist <= 0f)
                {
                    cell.terrainType = BaseTerrainType.Water;
                }
                else if (cell.terrainType != BaseTerrainType.Water)
                {
                    float noiseValue = Mathf.PerlinNoise(x * pondNoiseScale, y * pondNoiseScale);
                    if (noiseValue > pondThreshold)
                    {
                        cell.terrainType = BaseTerrainType.Water;
                    }
                }
            }
        }
    }

    public void PlaceRandomPollutionSources(int count, float minRate = 1f, float maxRate = 5f, int seed = -1)
    {
        if (seed >= 0)
            Random.InitState(seed);

        int placed = 0;
        int attempts = 0;
        int maxAttempts = count * 100;

        int w = pollutionWidth;
        int h = pollutionHeight;
        float wRatio = (float)worldWidth / w;
        float hRatio = (float)worldHeight / h;

        while (placed < count && attempts < maxAttempts)
        {
            attempts++;

            int pollutionX = Random.Range(0, w);
            int pollutionY = Random.Range(0, h);

            int worldX = Mathf.FloorToInt(pollutionX * wRatio);
            int worldY = Mathf.FloorToInt(pollutionY * hRatio);

            if (worldGrid.InBounds(worldX, worldY))
            {
                ref Cell worldCell = ref worldGrid.GetCell(worldX, worldY);
                if (worldCell.terrainType == BaseTerrainType.Water)
                    continue;
            }

            ref PollutionCell pollutionCell = ref readPollutionGrid.GetCell(pollutionX, pollutionY);
            if (pollutionCell.source > 0f)
                continue;

            float rate = Random.Range(minRate, maxRate);
            PollutionSourceUtil.AddPointSource(readPollutionGrid, pollutionX, pollutionY, rate);
            PollutionSourceUtil.AddPointSource(writePollutionGrid, pollutionX, pollutionY, rate);

            if (worldGrid.InBounds(worldX, worldY))
            {
                ref Cell worldCell = ref worldGrid.GetCell(worldX, worldY);
                worldCell.pollutionRole = PollutionRole.Emitter;
                worldCell.pollutionRate = rate;
            }

            placed++;
        }
    }

    public void PlaceAbsorberPatches(int patchCount, int absorbersPerPatch, float patchRadius, 
                                      float minRate, float maxRate, int seed = -1)
    {
        if (seed >= 0)
            Random.InitState(seed);

        int totalPlaced = 0;
        int w = pollutionWidth;
        int h = pollutionHeight;
        float wRatio = (float)worldWidth / w;
        float hRatio = (float)worldHeight / h;

        for (int patch = 0; patch < patchCount; patch++)
        {
            int centerX = -1, centerY = -1;
            int attempts = 0;

            while (attempts < 100)
            {
                attempts++;
                int px = Random.Range(0, w);
                int py = Random.Range(0, h);

                int worldX = Mathf.FloorToInt(px * wRatio);
                int worldY = Mathf.FloorToInt(py * hRatio);

                if (worldGrid.InBounds(worldX, worldY))
                {
                    ref Cell cell = ref worldGrid.GetCell(worldX, worldY);
                    if (cell.terrainType != BaseTerrainType.Water)
                    {
                        centerX = px;
                        centerY = py;
                        break;
                    }
                }
            }

            if (centerX < 0) continue;

            for (int i = 0; i < absorbersPerPatch; i++)
            {
                float angle = Random.Range(0f, Mathf.PI * 2f);
                float dist = Random.Range(0f, patchRadius) * Random.Range(0.5f, 1f);
                
                int ax = centerX + Mathf.RoundToInt(Mathf.Cos(angle) * dist);
                int ay = centerY + Mathf.RoundToInt(Mathf.Sin(angle) * dist);

                if (!readPollutionGrid.InBounds(ax, ay))
                    continue;

                int worldX = Mathf.FloorToInt(ax * wRatio);
                int worldY = Mathf.FloorToInt(ay * hRatio);

                if (worldGrid.InBounds(worldX, worldY))
                {
                    ref Cell cell = ref worldGrid.GetCell(worldX, worldY);
                    if (cell.terrainType == BaseTerrainType.Water)
                        continue;
                }

                float rate = Random.Range(minRate, maxRate);
                float negativeRate = -rate;
                
                ref PollutionCell pollutionCell = ref readPollutionGrid.GetCell(ax, ay);
                pollutionCell.source += negativeRate;
                
                ref PollutionCell writeCell = ref writePollutionGrid.GetCell(ax, ay);
                writeCell.source += negativeRate;

                if (worldGrid.InBounds(worldX, worldY))
                {
                    ref Cell worldCell = ref worldGrid.GetCell(worldX, worldY);
                    worldCell.pollutionRole = PollutionRole.Absorber;
                    worldCell.pollutionRate += negativeRate;
                }

                totalPlaced++;
            }
        }

        Debug.Log($"[GameManager] Placed {totalPlaced} absorbers in {patchCount} patches");
    }

    void Update()
    {
        pollutionAccumulator += Time.deltaTime;
        while (pollutionAccumulator >= pollutionTickDt)
        {
            pollutionAccumulator -= pollutionTickDt;
            PollutionSimStep();
        }

        worldAccumulator += Time.deltaTime;
        while (worldAccumulator >= worldTickDt)
        {
            worldAccumulator -= worldTickDt;
            WorldSimStep();
        }

        if (totalPollutionText != null)
        {
            totalPollutionText.text = $"Total Pollution: {pollutionSystem.TotalPollution:F1}";
        }

        if (Input.GetKeyDown(KeyCode.P))
        {
            PlaceRandomPollutionSources(10, minPollutionRate, maxPollutionRate);
        }
    }

    void PollutionSimStep()
    {
        pollutionSystem.Step(readPollutionGrid, writePollutionGrid, pollutionTickDt);
        SwapPollutionBuffers();
    }

    void WorldSimStep() { }

    void SwapPollutionBuffers()
    {
        var tmp = readPollutionGrid;
        readPollutionGrid = writePollutionGrid;
        writePollutionGrid = tmp;
    }

    public Grid GetWorldGrid() => worldGrid;
    public PollutionGrid GetPollutionGrid() => readPollutionGrid;
    public float GetTotalPollution() => pollutionSystem.TotalPollution;
}

class RiverSegment
{
    public List<Vector2> points;
    public List<float> widths;

    public float GetDistanceToRiver(float x, float y)
    {
        if (points == null || points.Count < 2)
            return float.MaxValue;

        float minDist = float.MaxValue;

        for (int i = 0; i < points.Count - 1; i++)
        {
            Vector2 p = new Vector2(x, y);
            Vector2 a = points[i];
            Vector2 b = points[i + 1];

            Vector2 ab = b - a;
            float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / Vector2.Dot(ab, ab));
            Vector2 closest = a + ab * t;

            float dist = Vector2.Distance(p, closest);
            float widthAtPoint = Mathf.Lerp(widths[i], widths[i + 1], t);

            float signedDist = dist - widthAtPoint;
            minDist = Mathf.Min(minDist, signedDist);
        }

        return minDist;
    }
}
