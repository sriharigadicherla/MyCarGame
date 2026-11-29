using UnityEngine;
using System.Collections.Generic;

/// <summary>
/// Endless 4-Lane Road & Multi-Map Environment Manager.
/// Features 4 Distinct, Fully Playable Maps:
/// 1. SPEED HIGHWAY: 4-lane high-speed coastal expressway with autumn foliage, gantries, and streetlights.
/// 2. CITY STREET: Dense neon downtown avenue with towering skyscrapers, storefronts, neon billboards, sidewalks, and crosswalks.
/// 3. GHAT ROAD: Serpentine mountain hill pass with winding curves, towering rock cliffs, deep valley gorge, chevron warning signs, and red/white curbs.
/// 4. MOUNTAIN ROAD: High-altitude alpine pass with snow-covered terrain, snow-capped rocky peaks, snowy pines, timber log barriers, and avalanche rock-shed tunnels.
/// </summary>
public class HighwayManager : MonoBehaviour
{
    public enum MapType
    {
        SpeedHighway = 0,
        CityStreet = 1,
        GhatRoad = 2,
        MountainRoad = 3
    }

    public static HighwayManager Instance { get; private set; }

    [Header("Active Map Theme")]
    public MapType currentMapType = MapType.SpeedHighway;

    [Header("Highway Dimensions")]
    public int totalChunks = 8;
    public float chunkLength = 100f;
    public float roadWidth = 18f; // 4 lanes (3.8m each) + shoulders

    [Header("Player Tracking")]
    public Transform playerCar;

    [Header("Speed Highway Materials")]
    public Material asphaltMat;
    public Material yellowLineMat;
    public Material whiteLineMat;
    public Material barrierMat;
    public Material poleMat;
    public Material lampGlowMat;
    public Material grassMat;
    public Material treeTrunkMat;
    public Material treeLeafRedMat;
    public Material treeLeafOrangeMat;
    public Material treeLeafGreenMat;
    public Material gantrySignMat;

    [Header("City Street Materials")]
    public Material cityAsphaltMat;
    public Material sidewalkMat;
    public Material curbMat;
    public Material buildingMat1;
    public Material buildingMat2;
    public Material buildingGlassMat;
    public Material buildingBrickMat;
    public Material neonCyanMat;
    public Material neonPinkMat;
    public Material neonGoldMat;

    [Header("Ghat Road Materials")]
    public Material ghatRockMat;
    public Material curbRedMat;
    public Material curbWhiteMat;
    public Material chevronMat;
    public Material pineNeedleMat;

    [Header("Mountain Road Materials")]
    public Material snowTerrainMat;
    public Material snowRockMat;
    public Material snowPineMat;
    public Material timberMat;
    public Material tunnelMat;

    private List<GameObject> activeChunks = new List<GameObject>();
    private float highestChunkEnd = 0f;
    private int nextChunkId = 0;

    void Awake()
    {
        Instance = this;
    }

    void Start()
    {
        FindPlayerIfNull();
        ApplyMapLightingAndAtmosphere(currentMapType);
        ClearOldChunks();
        BuildInitialChunks();
    }

    public void SetMap(MapType mapType)
    {
        currentMapType = mapType;
        ApplyMapLightingAndAtmosphere(mapType);
        ResetHighway();

        // Notify traffic manager to respawn cars in lane
        var trafficMgr = Object.FindFirstObjectByType<HighwayTrafficManager>();
        if (trafficMgr != null && !trafficMgr.isTrafficActive)
        {
            trafficMgr.RespawnTrafficForMap();
        }
    }

    public void ResetHighway()
    {
        ClearOldChunks();
        BuildInitialChunks();
    }

    private void ClearOldChunks()
    {
        activeChunks.Clear();
        for (int i = transform.childCount - 1; i >= 0; i--)
        {
            var child = transform.GetChild(i);
            if (child != null && child.name.StartsWith("HighwayChunk"))
            {
                if (Application.isPlaying)
                    Destroy(child.gameObject);
                else
                    DestroyImmediate(child.gameObject);
            }
        }
    }

    private void FindPlayerIfNull()
    {
        if (playerCar == null)
        {
            var p = GameObject.Find("SportsSedan");
            if (p != null) playerCar = p.transform;
        }
    }

    private void BuildInitialChunks()
    {
        float startZ = -chunkLength;
        nextChunkId = 0;
        for (int i = 0; i < totalChunks; i++)
        {
            float chunkStartZ = startZ + i * chunkLength;
            GameObject chunk = GenerateHighwayChunk(nextChunkId++, chunkStartZ);
            activeChunks.Add(chunk);
            highestChunkEnd = chunkStartZ + chunkLength;
        }
    }

    void Update()
    {
        if (playerCar == null)
        {
            FindPlayerIfNull();
            return;
        }

        float playerZ = playerCar.position.z;

        // Check if the rear-most chunk has fallen behind the player
        if (activeChunks.Count > 0)
        {
            GameObject oldestChunk = activeChunks[0];
            if (oldestChunk != null)
            {
                float chunkPosZ = oldestChunk.transform.position.z;

                if (playerZ - chunkPosZ > chunkLength * 1.5f)
                {
                    activeChunks.RemoveAt(0);
                    Destroy(oldestChunk);

                    // Build fresh chunk at the front to maintain exact curve alignment
                    GameObject newChunk = GenerateHighwayChunk(nextChunkId++, highestChunkEnd);
                    activeChunks.Add(newChunk);
                    highestChunkEnd += chunkLength;
                }
            }
        }
    }

    /// <summary>
    /// Computes the lateral road center curve X for any world Z coordinate.
    /// Provides sweeping serpentine curves on Ghat Road while remaining straight on Highway, City, and Mountain.
    /// </summary>
    public float GetRoadCenterX(float z)
    {
        if (currentMapType == MapType.GhatRoad)
        {
            // Smooth natural S-curves (wavelength ~280m, amplitude 6.0m)
            return Mathf.Sin(z * 0.022f) * 6.0f;
        }
        return 0f;
    }

    /// <summary>
    /// Master chunk generator branching into 4 map types.
    /// </summary>
    private GameObject GenerateHighwayChunk(int id, float zStart)
    {
        GameObject chunk = new GameObject($"HighwayChunk_{id}");
        chunk.transform.SetParent(transform, false);
        chunk.transform.position = new Vector3(0f, 0f, zStart);

        switch (currentMapType)
        {
            case MapType.CityStreet:
                GenerateCityStreetChunk(chunk, id, zStart);
                break;
            case MapType.GhatRoad:
                GenerateGhatRoadChunk(chunk, id, zStart);
                break;
            case MapType.MountainRoad:
                GenerateMountainRoadChunk(chunk, id, zStart);
                break;
            case MapType.SpeedHighway:
            default:
                GenerateSpeedHighwayChunk(chunk, id, zStart);
                break;
        }

        // Clean up collider components on lines and decorations
        foreach (var col in chunk.GetComponentsInChildren<Collider>())
        {
            if (col.gameObject.name.Contains("Line") || col.gameObject.name.Contains("Dash") ||
                col.gameObject.name.Contains("Stripe") || col.gameObject.name.Contains("Sign") ||
                col.gameObject.name.Contains("Neon") || col.gameObject.name.Contains("Crosswalk"))
            {
                if (Application.isPlaying) Destroy(col);
                else DestroyImmediate(col);
            }
        }

        return chunk;
    }

    #region 1. Speed Highway Generation
    private void GenerateSpeedHighwayChunk(GameObject chunk, int id, float zStart)
    {
        float midZ = chunkLength * 0.5f;

        // Ground shoulders
        CreateGroundPlane(chunk, "Ground_Left", new Vector3(-35f, -0.05f, midZ), new Vector3(6f, 1f, chunkLength * 0.1f), grassMat);
        CreateGroundPlane(chunk, "Ground_Right", new Vector3(35f, -0.05f, midZ), new Vector3(6f, 1f, chunkLength * 0.1f), grassMat);

        // Main 4-Lane Road Slab
        CreateBox(chunk, "RoadSlab", new Vector3(0f, -0.05f, midZ), new Vector3(roadWidth, 0.1f, chunkLength), asphaltMat);

        // Shoulder & Lane markings
        CreateRoadLine(chunk, "ShoulderLine_Left", new Vector3(-7.9f, 0.015f, midZ), new Vector3(0.26f, 0.015f, chunkLength), yellowLineMat);
        CreateRoadLine(chunk, "ShoulderLine_Right", new Vector3(7.9f, 0.015f, midZ), new Vector3(0.26f, 0.015f, chunkLength), yellowLineMat);

        CreateDashedLine(chunk, "LaneLine_Left", -3.8f, chunkLength, whiteLineMat, 3.2f, 4.0f, 0.20f, 0.015f);
        CreateDashedLine(chunk, "CenterLine_Middle", 0f, chunkLength, whiteLineMat, 3.5f, 2.5f, 0.32f, 0.018f);
        CreateDashedLine(chunk, "LaneLine_Right", 3.8f, chunkLength, whiteLineMat, 3.2f, 4.0f, 0.20f, 0.015f);

        // Steel Guardrails
        CreateGuardrail(chunk, "Guardrail_Left", -9.1f, chunkLength, barrierMat);
        CreateGuardrail(chunk, "Guardrail_Right", 9.1f, chunkLength, barrierMat);

        // Streetlights
        for (float z = 15f; z < chunkLength; z += 35f)
        {
            CreateHighwayLight(chunk, new Vector3(-9.6f, 0f, z), false);
            CreateHighwayLight(chunk, new Vector3(9.6f, 0f, z), true);
        }

        // Roadside Trees
        for (float z = 10f; z < chunkLength; z += 20f)
        {
            Material leafL = (id + z) % 3 == 0 ? treeLeafRedMat : ((id + z) % 3 == 1 ? treeLeafOrangeMat : treeLeafGreenMat);
            CreateRoadsideTree(chunk, new Vector3(-12.5f, 0f, z), leafL, treeTrunkMat);

            Material leafR = (id + z) % 3 == 1 ? treeLeafRedMat : ((id + z) % 3 == 2 ? treeLeafOrangeMat : treeLeafGreenMat);
            CreateRoadsideTree(chunk, new Vector3(12.5f, 0f, z + 10f), leafR, treeTrunkMat);
        }

        // Overhead Gantry on alternate chunks
        if (id % 2 == 1)
        {
            CreateHighwayGantry(chunk, new Vector3(0f, 0f, midZ));
        }
    }
    #endregion

    #region 2. City Street Generation
    private void GenerateCityStreetChunk(GameObject chunk, int id, float zStart)
    {
        float midZ = chunkLength * 0.5f;
        Material curCityAsphalt = cityAsphaltMat != null ? cityAsphaltMat : asphaltMat;
        Material curSidewalk = sidewalkMat != null ? sidewalkMat : barrierMat;

        // Base ground
        CreateGroundPlane(chunk, "Ground_Base", new Vector3(0f, -0.1f, midZ), new Vector3(10f, 1f, chunkLength * 0.1f), curSidewalk);

        // Dark Tarmac City Road Slab
        CreateBox(chunk, "RoadSlab_City", new Vector3(0f, -0.05f, midZ), new Vector3(roadWidth, 0.1f, chunkLength), curCityAsphalt);

        // Concrete Curbs & Sidewalks (Left and Right)
        CreateBox(chunk, "Sidewalk_Left", new Vector3(-11.2f, 0.08f, midZ), new Vector3(4.2f, 0.22f, chunkLength), curSidewalk);
        CreateBox(chunk, "Sidewalk_Right", new Vector3(11.2f, 0.08f, midZ), new Vector3(4.2f, 0.22f, chunkLength), curSidewalk);

        // Curb Trim Edges
        CreateRoadLine(chunk, "Curb_Left", new Vector3(-9.1f, 0.10f, midZ), new Vector3(0.25f, 0.24f, chunkLength), barrierMat);
        CreateRoadLine(chunk, "Curb_Right", new Vector3(9.1f, 0.10f, midZ), new Vector3(0.25f, 0.24f, chunkLength), barrierMat);

        // Lane Lines & Double Yellow Center Line
        CreateRoadLine(chunk, "CenterDouble_L", new Vector3(-0.15f, 0.015f, midZ), new Vector3(0.18f, 0.015f, chunkLength), yellowLineMat);
        CreateRoadLine(chunk, "CenterDouble_R", new Vector3(0.15f, 0.015f, midZ), new Vector3(0.18f, 0.015f, chunkLength), yellowLineMat);
        CreateDashedLine(chunk, "LaneLine_L", -4.5f, chunkLength, whiteLineMat, 3.5f, 4.0f, 0.20f, 0.015f);
        CreateDashedLine(chunk, "LaneLine_R", 4.5f, chunkLength, whiteLineMat, 3.5f, 4.0f, 0.20f, 0.015f);

        // Pedestrian Crosswalk Zebra Stripes at mid-chunk
        CreateCrosswalk(chunk, midZ);

        // Towering City Skyscrapers (Left & Right)
        float[] bldZ = new float[] { 14f, 42f, 70f, 94f };
        float[] bldHeightsL = new float[] { 32f, 46f, 26f, 40f };
        float[] bldHeightsR = new float[] { 44f, 28f, 52f, 34f };

        Material[] bldMats = new Material[] {
            buildingGlassMat != null ? buildingGlassMat : barrierMat,
            buildingMat1 != null ? buildingMat1 : asphaltMat,
            buildingBrickMat != null ? buildingBrickMat : barrierMat,
            buildingMat2 != null ? buildingMat2 : barrierMat
        };

        for (int b = 0; b < bldZ.Length; b++)
        {
            Material matL = bldMats[(id + b) % bldMats.Length];
            Material matR = bldMats[(id + b + 1) % bldMats.Length];

            CreateBuilding(chunk, $"Skyscraper_L_{b}", new Vector3(-24f, bldHeightsL[b] * 0.5f, bldZ[b]), new Vector3(20f, bldHeightsL[b], 24f), matL);
            CreateBuilding(chunk, $"Skyscraper_R_{b}", new Vector3(24f, bldHeightsR[b] * 0.5f, bldZ[b]), new Vector3(20f, bldHeightsR[b], 24f), matR);

            // Add Glowing Neon Sign on alternate buildings
            if (b % 2 == 0)
            {
                Material neonMat = (b == 0) ? (neonCyanMat != null ? neonCyanMat : lampGlowMat) : (neonPinkMat != null ? neonPinkMat : lampGlowMat);
                CreateNeonSign(chunk, new Vector3(-13.8f, 14f + b * 2f, bldZ[b]), new Vector3(0.3f, 4.5f, 12f), neonMat);

                Material neonMatR = (neonGoldMat != null ? neonGoldMat : lampGlowMat);
                CreateNeonSign(chunk, new Vector3(13.8f, 16f, bldZ[b]), new Vector3(0.3f, 4.5f, 12f), neonMatR);
            }
        }

        // City Streetlights along sidewalks
        for (float z = 18f; z < chunkLength; z += 30f)
        {
            CreateCityStreetlight(chunk, new Vector3(-9.5f, 0.15f, z), false);
            CreateCityStreetlight(chunk, new Vector3(9.5f, 0.15f, z), true);
        }

        // Overhead Traffic Signal Gantry at crosswalk
        CreateCityTrafficGantry(chunk, new Vector3(0f, 0f, midZ - 8f));
    }
    #endregion

    #region 3. Ghat Road Generation (Winding Curves)
    private void GenerateGhatRoadChunk(GameObject chunk, int id, float zStart)
    {
        Material rockMat = ghatRockMat != null ? ghatRockMat : asphaltMat;
        Material curCurbRed = curbRedMat != null ? curbRedMat : yellowLineMat;
        Material curCurbWhite = curbWhiteMat != null ? curbWhiteMat : whiteLineMat;
        Material curPine = pineNeedleMat != null ? pineNeedleMat : treeLeafGreenMat;

        int segments = 5;
        float segLen = chunkLength / segments;

        for (int s = 0; s < segments; s++)
        {
            float segStartZ = s * segLen;
            float segEndZ = (s + 1) * segLen;
            float worldZ1 = zStart + segStartZ;
            float worldZ2 = zStart + segEndZ;

            float x1 = GetRoadCenterX(worldZ1);
            float x2 = GetRoadCenterX(worldZ2);
            float midX = (x1 + x2) * 0.5f;
            float midZ = (segStartZ + segEndZ) * 0.5f;

            float angleDeg = Mathf.Atan2(x2 - x1, segLen) * Mathf.Rad2Deg;
            Quaternion segRot = Quaternion.Euler(0f, angleDeg, 0f);

            // 1. Curving Road Segment Slab
            GameObject roadSeg = CreateRotatedBox(chunk, $"RoadSeg_{s}", new Vector3(midX, -0.05f, midZ), new Vector3(roadWidth, 0.1f, segLen + 0.5f), segRot, asphaltMat);

            // 2. Double Yellow Mountain Center Lines
            CreateRotatedBox(chunk, $"DoubleYellow_L_{s}", new Vector3(midX - 0.18f, 0.015f, midZ), new Vector3(0.20f, 0.015f, segLen + 0.5f), segRot, yellowLineMat);
            CreateRotatedBox(chunk, $"DoubleYellow_R_{s}", new Vector3(midX + 0.18f, 0.015f, midZ), new Vector3(0.20f, 0.015f, segLen + 0.5f), segRot, yellowLineMat);

            // 3. Alternating Red & White Ghat Curb Blocks
            Material curbMatChoice = (s % 2 == 0) ? curCurbRed : curCurbWhite;
            CreateRotatedBox(chunk, $"Curb_L_{s}", new Vector3(midX - 8.8f, 0.08f, midZ), new Vector3(0.5f, 0.22f, segLen + 0.5f), segRot, curbMatChoice);
            CreateRotatedBox(chunk, $"Curb_R_{s}", new Vector3(midX + 8.8f, 0.08f, midZ), new Vector3(0.5f, 0.22f, segLen + 0.5f), segRot, curbMatChoice);

            // 4. Heavy Corrugated Guardrails
            CreateRotatedBox(chunk, $"Guardrail_L_{s}", new Vector3(midX - 9.2f, 0.45f, midZ), new Vector3(0.35f, 0.70f, segLen + 0.5f), segRot, barrierMat);
            CreateRotatedBox(chunk, $"Guardrail_R_{s}", new Vector3(midX + 9.2f, 0.45f, midZ), new Vector3(0.35f, 0.70f, segLen + 0.5f), segRot, barrierMat);

            // 5. Inner Mountain Cliff (Left Side: Towering Jagged Rock Faces)
            float cliffHeight = 22f + Mathf.PingPong((id * 5 + s) * 4f, 8f);
            CreateRotatedBox(chunk, $"MountainCliff_{s}", new Vector3(midX - 22f, cliffHeight * 0.5f - 0.5f, midZ), new Vector3(22f, cliffHeight, segLen + 2f), segRot, rockMat);

            // Mountain Pine Trees along cliff base
            CreateRoadsideTree(chunk, new Vector3(midX - 11.8f, 0f, midZ), curPine, treeTrunkMat);

            // 6. Outer Valley Drop-off (Right Side: Deep Valley Gorge)
            CreateGroundPlane(chunk, $"ValleyGorge_{s}", new Vector3(midX + 40f, -14f, midZ), new Vector3(6f, 1f, segLen * 0.1f), grassMat);

            // 7. Chevron Sharp Curve Warning Sign (>>> or <<<)
            if (s == 2)
            {
                bool isTurningRight = (x2 > x1);
                float chevronX = isTurningRight ? (midX + 10.2f) : (midX - 10.2f);
                CreateChevronSign(chunk, new Vector3(chevronX, 0f, midZ), isTurningRight);
            }
        }
    }
    #endregion

    #region 4. Mountain Road Generation (Snow Peaks & Tunnels)
    private void GenerateMountainRoadChunk(GameObject chunk, int id, float zStart)
    {
        float midZ = chunkLength * 0.5f;
        Material snowMat = snowTerrainMat != null ? snowTerrainMat : grassMat;
        Material rockMat = snowRockMat != null ? snowRockMat : asphaltMat;
        Material curPine = snowPineMat != null ? snowPineMat : treeLeafGreenMat;
        Material logMat = timberMat != null ? timberMat : treeTrunkMat;

        // Snow-covered terrain shoulders
        CreateGroundPlane(chunk, "Snow_Left", new Vector3(-35f, -0.05f, midZ), new Vector3(6f, 1f, chunkLength * 0.1f), snowMat);
        CreateGroundPlane(chunk, "Snow_Right", new Vector3(35f, -0.05f, midZ), new Vector3(6f, 1f, chunkLength * 0.1f), snowMat);

        // Frosty Asphalt Road Slab
        CreateBox(chunk, "RoadSlab_Mountain", new Vector3(0f, -0.05f, midZ), new Vector3(roadWidth, 0.1f, chunkLength), asphaltMat);

        // Shoulder White Lines & Center Lines
        CreateRoadLine(chunk, "Shoulder_L", new Vector3(-7.9f, 0.015f, midZ), new Vector3(0.35f, 0.015f, chunkLength), whiteLineMat);
        CreateRoadLine(chunk, "Shoulder_R", new Vector3(7.9f, 0.015f, midZ), new Vector3(0.35f, 0.015f, chunkLength), whiteLineMat);
        CreateDashedLine(chunk, "CenterLine", 0f, chunkLength, yellowLineMat, 3.5f, 3.0f, 0.25f, 0.018f);

        // Rustic Heavy Timber Log Barriers
        CreateLogGuardrail(chunk, -9.1f, chunkLength, logMat);
        CreateLogGuardrail(chunk, 9.1f, chunkLength, logMat);

        // High Jagged Snowy Rock Peaks (Left & Right)
        float[] peakZ = new float[] { 18f, 52f, 84f };
        float[] peakHeights = new float[] { 34f, 45f, 30f };

        for (int p = 0; p < peakZ.Length; p++)
        {
            CreateSnowPeak(chunk, $"Peak_L_{p}", new Vector3(-26f, peakHeights[p] * 0.5f, peakZ[p]), new Vector3(24f, peakHeights[p], 28f), rockMat, snowMat);
            CreateSnowPeak(chunk, $"Peak_R_{p}", new Vector3(26f, peakHeights[(p + 1) % peakHeights.Length] * 0.5f, peakZ[p]), new Vector3(24f, peakHeights[(p + 1) % peakHeights.Length], 28f), rockMat, snowMat);

            // Alpine Snowy Pines
            CreateAlpinePine(chunk, new Vector3(-12.5f, 0f, peakZ[p] - 10f), curPine, logMat, snowMat);
            CreateAlpinePine(chunk, new Vector3(12.5f, 0f, peakZ[p] + 10f), curPine, logMat, snowMat);
        }

        // Avalanche Rock-Shed Mountain Tunnel on alternate chunks
        if (id % 2 == 1)
        {
            CreateMountainTunnel(chunk, new Vector3(0f, 0f, midZ), 45f);
        }
    }
    #endregion

    #region Environment Lighting & Atmosphere
    public void ApplyMapLightingAndAtmosphere(MapType mapType)
    {
        Light sun = RenderSettings.sun;
        if (sun == null)
        {
            var lights = Object.FindObjectsByType<Light>(FindObjectsSortMode.None);
            foreach (var l in lights)
            {
                if (l.type == LightType.Directional) { sun = l; break; }
            }
        }

        RenderSettings.fog = true;

        switch (mapType)
        {
            case MapType.CityStreet:
                // Twilight / Dusk Urban Glow
                if (sun != null)
                {
                    sun.transform.rotation = Quaternion.Euler(18f, -75f, 0f);
                    sun.color = new Color(1.0f, 0.65f, 0.38f);
                    sun.intensity = 1.15f;
                }
                RenderSettings.ambientSkyColor = new Color(0.38f, 0.30f, 0.55f);
                RenderSettings.ambientEquatorColor = new Color(0.28f, 0.24f, 0.38f);
                RenderSettings.ambientGroundColor = new Color(0.12f, 0.12f, 0.16f);
                RenderSettings.fogColor = new Color(0.24f, 0.20f, 0.35f);
                RenderSettings.fogDensity = 0.0045f;
                break;

            case MapType.GhatRoad:
                // Warm Mountain Golden Hour Sunset
                if (sun != null)
                {
                    sun.transform.rotation = Quaternion.Euler(24f, 115f, 0f);
                    sun.color = new Color(1.0f, 0.78f, 0.46f);
                    sun.intensity = 1.25f;
                }
                RenderSettings.ambientSkyColor = new Color(0.58f, 0.52f, 0.62f);
                RenderSettings.ambientEquatorColor = new Color(0.42f, 0.38f, 0.42f);
                RenderSettings.ambientGroundColor = new Color(0.24f, 0.20f, 0.16f);
                RenderSettings.fogColor = new Color(0.52f, 0.46f, 0.48f);
                RenderSettings.fogDensity = 0.0055f;
                break;

            case MapType.MountainRoad:
                // Crisp Cold Alpine Winter Sun
                if (sun != null)
                {
                    sun.transform.rotation = Quaternion.Euler(45f, -25f, 0f);
                    sun.color = new Color(0.92f, 0.95f, 1.0f);
                    sun.intensity = 1.45f;
                }
                RenderSettings.ambientSkyColor = new Color(0.72f, 0.82f, 0.98f);
                RenderSettings.ambientEquatorColor = new Color(0.55f, 0.65f, 0.80f);
                RenderSettings.ambientGroundColor = new Color(0.45f, 0.50f, 0.58f);
                RenderSettings.fogColor = new Color(0.72f, 0.80f, 0.90f);
                RenderSettings.fogDensity = 0.0038f;
                break;

            case MapType.SpeedHighway:
            default:
                // Bright Daylight Coastal Expressway
                if (sun != null)
                {
                    sun.transform.rotation = Quaternion.Euler(38f, -40f, 0f);
                    sun.color = new Color(1.0f, 0.96f, 0.88f);
                    sun.intensity = 1.35f;
                }
                RenderSettings.ambientSkyColor = new Color(0.60f, 0.72f, 0.90f);
                RenderSettings.ambientEquatorColor = new Color(0.45f, 0.52f, 0.60f);
                RenderSettings.ambientGroundColor = new Color(0.25f, 0.30f, 0.22f);
                RenderSettings.fogColor = new Color(0.70f, 0.82f, 0.92f);
                RenderSettings.fogDensity = 0.0035f;
                break;
        }
    }
    #endregion

    #region Procedural Helpers & Props
    private GameObject CreateBox(GameObject parent, string name, Vector3 pos, Vector3 size, Material mat)
    {
        GameObject box = GameObject.CreatePrimitive(PrimitiveType.Cube);
        box.name = name;
        box.transform.SetParent(parent.transform, false);
        box.transform.localPosition = pos;
        box.transform.localScale = size;
        if (mat != null) box.GetComponent<MeshRenderer>().sharedMaterial = mat;
        return box;
    }

    private GameObject CreateRotatedBox(GameObject parent, string name, Vector3 pos, Vector3 size, Quaternion rot, Material mat)
    {
        GameObject box = GameObject.CreatePrimitive(PrimitiveType.Cube);
        box.name = name;
        box.transform.SetParent(parent.transform, false);
        box.transform.localPosition = pos;
        box.transform.localRotation = rot;
        box.transform.localScale = size;
        if (mat != null) box.GetComponent<MeshRenderer>().sharedMaterial = mat;
        return box;
    }

    private void CreateGroundPlane(GameObject parent, string name, Vector3 pos, Vector3 scale, Material mat)
    {
        GameObject plane = GameObject.CreatePrimitive(PrimitiveType.Plane);
        plane.name = name;
        plane.transform.SetParent(parent.transform, false);
        plane.transform.localPosition = pos;
        plane.transform.localScale = scale;
        if (mat != null) plane.GetComponent<MeshRenderer>().sharedMaterial = mat;
    }

    private void CreateRoadLine(GameObject parent, string name, Vector3 pos, Vector3 size, Material mat)
    {
        GameObject line = CreateBox(parent, name, pos, size, mat);
        DestroyImmediate(line.GetComponent<BoxCollider>());
    }

    private void CreateDashedLine(GameObject parent, string name, float x, float length, Material mat, float dashLen, float gapLen, float width, float yPos)
    {
        GameObject container = new GameObject(name);
        container.transform.SetParent(parent.transform, false);
        float curZ = 0f;
        int idx = 0;
        while (curZ < length)
        {
            GameObject dash = CreateBox(container, $"Dash_{idx++}", new Vector3(x, yPos, curZ + dashLen * 0.5f), new Vector3(width, 0.015f, dashLen), mat);
            DestroyImmediate(dash.GetComponent<BoxCollider>());
            curZ += dashLen + gapLen;
        }
    }

    private void CreateGuardrail(GameObject parent, string name, float x, float length, Material mat)
    {
        CreateBox(parent, name, new Vector3(x, 0.45f, length * 0.5f), new Vector3(0.35f, 0.70f, length), mat);
    }

    private void CreateLogGuardrail(GameObject parent, float x, float length, Material logMat)
    {
        GameObject logRail = CreateBox(parent, $"LogRail_{x:F0}", new Vector3(x, 0.45f, length * 0.5f), new Vector3(0.45f, 0.45f, length), logMat);

        // Vertical Log Posts every 15m
        for (float z = 5f; z < length; z += 15f)
        {
            GameObject post = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            post.name = "LogPost";
            post.transform.SetParent(parent.transform, false);
            post.transform.localPosition = new Vector3(x, 0.45f, z);
            post.transform.localScale = new Vector3(0.40f, 0.45f, 0.40f);
            if (logMat != null) post.GetComponent<MeshRenderer>().sharedMaterial = logMat;
        }
    }

    private void CreateHighwayLight(GameObject parent, Vector3 pos, bool faceWest)
    {
        GameObject lightObj = new GameObject("HighwayLight");
        lightObj.transform.SetParent(parent.transform, false);
        lightObj.transform.localPosition = pos;

        GameObject pole = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        pole.name = "Pole";
        pole.transform.SetParent(lightObj.transform, false);
        pole.transform.localPosition = new Vector3(0f, 3.2f, 0f);
        pole.transform.localScale = new Vector3(0.20f, 3.2f, 0.20f);
        DestroyImmediate(pole.GetComponent<CapsuleCollider>());
        if (poleMat != null) pole.GetComponent<MeshRenderer>().sharedMaterial = poleMat;

        float dir = faceWest ? -1f : 1f;
        GameObject arm = CreateBox(lightObj, "Arm", new Vector3(dir * 0.9f, 6.4f, 0f), new Vector3(1.8f, 0.15f, 0.15f), poleMat);
        DestroyImmediate(arm.GetComponent<BoxCollider>());

        GameObject lantern = CreateBox(lightObj, "Lantern", new Vector3(dir * 1.6f, 6.25f, 0f), new Vector3(0.5f, 0.18f, 0.35f), lampGlowMat);
        DestroyImmediate(lantern.GetComponent<BoxCollider>());
    }

    private void CreateCityStreetlight(GameObject parent, Vector3 pos, bool faceWest)
    {
        GameObject lightObj = new GameObject("CityStreetlight");
        lightObj.transform.SetParent(parent.transform, false);
        lightObj.transform.localPosition = pos;

        GameObject pole = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        pole.name = "Pole";
        pole.transform.SetParent(lightObj.transform, false);
        pole.transform.localPosition = new Vector3(0f, 2.8f, 0f);
        pole.transform.localScale = new Vector3(0.18f, 2.8f, 0.18f);
        DestroyImmediate(pole.GetComponent<CapsuleCollider>());
        if (poleMat != null) pole.GetComponent<MeshRenderer>().sharedMaterial = poleMat;

        float dir = faceWest ? -1f : 1f;
        GameObject arm = CreateBox(lightObj, "Arm", new Vector3(dir * 0.75f, 5.6f, 0f), new Vector3(1.5f, 0.12f, 0.12f), poleMat);
        DestroyImmediate(arm.GetComponent<BoxCollider>());

        GameObject lamp = CreateBox(lightObj, "LampGlow", new Vector3(dir * 1.3f, 5.45f, 0f), new Vector3(0.6f, 0.16f, 0.4f), lampGlowMat);
        DestroyImmediate(lamp.GetComponent<BoxCollider>());
    }

    private void CreateCrosswalk(GameObject parent, float z)
    {
        GameObject cw = new GameObject("Crosswalk");
        cw.transform.SetParent(parent.transform, false);
        for (float x = -7.5f; x <= 7.5f; x += 1.8f)
        {
            GameObject bar = CreateBox(cw, "ZebraBar", new Vector3(x, 0.016f, z), new Vector3(0.9f, 0.015f, 4.5f), whiteLineMat);
            DestroyImmediate(bar.GetComponent<BoxCollider>());
        }
    }

    private void CreateBuilding(GameObject parent, string name, Vector3 pos, Vector3 size, Material mat)
    {
        GameObject bld = CreateBox(parent, name, pos, size, mat);
        // Roof trim
        GameObject roof = CreateBox(bld, "RoofTrim", new Vector3(0f, 0.5f, 0f), new Vector3(1.02f, 0.04f, 1.02f), barrierMat);
        DestroyImmediate(roof.GetComponent<BoxCollider>());
    }

    private void CreateNeonSign(GameObject parent, Vector3 pos, Vector3 size, Material neonMat)
    {
        GameObject sign = CreateBox(parent, "NeonSign", pos, size, neonMat);
        DestroyImmediate(sign.GetComponent<BoxCollider>());
    }

    private void CreateChevronSign(GameObject parent, Vector3 pos, bool pointsRight)
    {
        GameObject signObj = new GameObject("ChevronWarning");
        signObj.transform.SetParent(parent.transform, false);
        signObj.transform.localPosition = pos;

        // Post
        GameObject post = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        post.transform.SetParent(signObj.transform, false);
        post.transform.localPosition = new Vector3(0f, 1.2f, 0f);
        post.transform.localScale = new Vector3(0.12f, 1.2f, 0.12f);
        DestroyImmediate(post.GetComponent<CapsuleCollider>());
        if (poleMat != null) post.GetComponent<MeshRenderer>().sharedMaterial = poleMat;

        // Chevron Board (Yellow with black chevron)
        Material curChev = chevronMat != null ? chevronMat : yellowLineMat;
        GameObject board = CreateBox(signObj, "ChevronBoard", new Vector3(0f, 2.2f, 0f), new Vector3(1.4f, 1.0f, 0.08f), curChev);
        DestroyImmediate(board.GetComponent<BoxCollider>());

        // Arrow Arrow Marker on board
        Material arrowMat = asphaltMat;
        GameObject arrow1 = CreateBox(board, "Arrow1", new Vector3(pointsRight ? 0.2f : -0.2f, 0f, 0.05f), new Vector3(0.18f, 0.6f, 0.02f), arrowMat);
        arrow1.transform.localRotation = Quaternion.Euler(0f, 0f, pointsRight ? -45f : 45f);
        DestroyImmediate(arrow1.GetComponent<BoxCollider>());

        GameObject arrow2 = CreateBox(board, "Arrow2", new Vector3(pointsRight ? 0.2f : -0.2f, 0f, 0.05f), new Vector3(0.18f, 0.6f, 0.02f), arrowMat);
        arrow2.transform.localRotation = Quaternion.Euler(0f, 0f, pointsRight ? 45f : -45f);
        DestroyImmediate(arrow2.GetComponent<BoxCollider>());
    }

    private void CreateSnowPeak(GameObject parent, string name, Vector3 pos, Vector3 size, Material rockMat, Material snowMat)
    {
        GameObject peak = CreateBox(parent, name, pos, size, rockMat);
        // Snowy Cap on top
        GameObject cap = CreateBox(peak, "SnowCap", new Vector3(0f, 0.5f, 0f), new Vector3(1.05f, 0.15f, 1.05f), snowMat);
        DestroyImmediate(cap.GetComponent<BoxCollider>());
    }

    private void CreateAlpinePine(GameObject parent, Vector3 pos, Material needleMat, Material trunkMat, Material snowMat)
    {
        GameObject pine = new GameObject("AlpinePine");
        pine.transform.SetParent(parent.transform, false);
        pine.transform.localPosition = pos;

        GameObject trunk = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        trunk.name = "Trunk";
        trunk.transform.SetParent(pine.transform, false);
        trunk.transform.localPosition = new Vector3(0f, 1.8f, 0f);
        trunk.transform.localScale = new Vector3(0.4f, 1.8f, 0.4f);
        DestroyImmediate(trunk.GetComponent<CapsuleCollider>());
        if (trunkMat != null) trunk.GetComponent<MeshRenderer>().sharedMaterial = trunkMat;

        // 3 Tier Cones
        float[] yTiers = new float[] { 3.2f, 4.8f, 6.2f };
        float[] scales = new float[] { 3.2f, 2.4f, 1.5f };

        for (int t = 0; t < yTiers.Length; t++)
        {
            GameObject cone = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            cone.name = $"Cone_{t}";
            cone.transform.SetParent(pine.transform, false);
            cone.transform.localPosition = new Vector3(0f, yTiers[t], 0f);
            cone.transform.localScale = new Vector3(scales[t], 0.8f, scales[t]);
            DestroyImmediate(cone.GetComponent<CapsuleCollider>());
            if (needleMat != null) cone.GetComponent<MeshRenderer>().sharedMaterial = needleMat;

            // Snow dusting on cone
            GameObject snowLayer = CreateBox(cone, "SnowLayer", new Vector3(0f, 0.5f, 0f), new Vector3(1.05f, 0.15f, 1.05f), snowMat);
            DestroyImmediate(snowLayer.GetComponent<BoxCollider>());
        }
    }

    private void CreateMountainTunnel(GameObject parent, Vector3 pos, float tunnelLength)
    {
        GameObject tunnel = new GameObject("AvalancheRockShed");
        tunnel.transform.SetParent(parent.transform, false);
        tunnel.transform.localPosition = pos;
        Material curTunnelMat = tunnelMat != null ? tunnelMat : barrierMat;

        // Left concrete wall
        CreateBox(tunnel, "Wall_L", new Vector3(-9.6f, 3.8f, 0f), new Vector3(1.2f, 7.6f, tunnelLength), curTunnelMat);
        // Right concrete wall
        CreateBox(tunnel, "Wall_R", new Vector3(9.6f, 3.8f, 0f), new Vector3(1.2f, 7.6f, tunnelLength), curTunnelMat);
        // Overhead reinforced concrete roof
        CreateBox(tunnel, "Roof", new Vector3(0f, 7.8f, 0f), new Vector3(20.4f, 0.8f, tunnelLength), curTunnelMat);

        // Glowing tunnel ceiling lamps
        for (float z = -tunnelLength * 0.4f; z <= tunnelLength * 0.4f; z += 12f)
        {
            GameObject lamp = CreateBox(tunnel, "CeilingLamp", new Vector3(0f, 7.3f, z), new Vector3(1.5f, 0.2f, 0.5f), lampGlowMat);
            DestroyImmediate(lamp.GetComponent<BoxCollider>());
        }
    }

    private void CreateRoadsideTree(GameObject parent, Vector3 pos, Material leafMat, Material trunkMat)
    {
        GameObject tree = new GameObject("Tree");
        tree.transform.SetParent(parent.transform, false);
        tree.transform.localPosition = pos;

        GameObject trunk = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        trunk.name = "Trunk";
        trunk.transform.SetParent(tree.transform, false);
        trunk.transform.localPosition = new Vector3(0f, 2.0f, 0f);
        trunk.transform.localScale = new Vector3(0.5f, 2.0f, 0.5f);
        DestroyImmediate(trunk.GetComponent<CapsuleCollider>());
        if (trunkMat != null) trunk.GetComponent<MeshRenderer>().sharedMaterial = trunkMat;

        GameObject c1 = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        c1.name = "Crown_Low";
        c1.transform.SetParent(tree.transform, false);
        c1.transform.localPosition = new Vector3(0f, 4.2f, 0f);
        c1.transform.localScale = new Vector3(3.8f, 2.8f, 3.8f);
        DestroyImmediate(c1.GetComponent<SphereCollider>());
        if (leafMat != null) c1.GetComponent<MeshRenderer>().sharedMaterial = leafMat;

        GameObject c2 = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        c2.name = "Crown_High";
        c2.transform.SetParent(tree.transform, false);
        c2.transform.localPosition = new Vector3(0f, 5.8f, 0f);
        c2.transform.localScale = new Vector3(2.6f, 2.2f, 2.6f);
        DestroyImmediate(c2.GetComponent<SphereCollider>());
        if (leafMat != null) c2.GetComponent<MeshRenderer>().sharedMaterial = leafMat;
    }

    private void CreateHighwayGantry(GameObject parent, Vector3 pos)
    {
        GameObject gantry = new GameObject("HighwayGantry");
        gantry.transform.SetParent(parent.transform, false);
        gantry.transform.localPosition = pos;

        GameObject leftPillar = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        leftPillar.name = "Pillar_Left";
        leftPillar.transform.SetParent(gantry.transform, false);
        leftPillar.transform.localPosition = new Vector3(-9.4f, 3.8f, 0f);
        leftPillar.transform.localScale = new Vector3(0.40f, 3.8f, 0.40f);
        DestroyImmediate(leftPillar.GetComponent<CapsuleCollider>());
        if (barrierMat != null) leftPillar.GetComponent<MeshRenderer>().sharedMaterial = barrierMat;

        GameObject rightPillar = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        rightPillar.name = "Pillar_Right";
        rightPillar.transform.SetParent(gantry.transform, false);
        rightPillar.transform.localPosition = new Vector3(9.4f, 3.8f, 0f);
        rightPillar.transform.localScale = new Vector3(0.40f, 3.8f, 0.40f);
        DestroyImmediate(rightPillar.GetComponent<CapsuleCollider>());
        if (barrierMat != null) rightPillar.GetComponent<MeshRenderer>().sharedMaterial = barrierMat;

        GameObject beam = CreateBox(gantry, "CrossBeam", new Vector3(0f, 7.4f, 0f), new Vector3(19.2f, 0.50f, 0.60f), barrierMat);
        DestroyImmediate(beam.GetComponent<BoxCollider>());

        GameObject sign1 = CreateBox(gantry, "Sign_Lanes", new Vector3(-3.2f, 6.4f, 0f), new Vector3(5.5f, 1.6f, 0.12f), gantrySignMat);
        DestroyImmediate(sign1.GetComponent<BoxCollider>());

        GameObject sign2 = CreateBox(gantry, "Sign_Express", new Vector3(3.2f, 6.4f, 0f), new Vector3(5.5f, 1.6f, 0.12f), gantrySignMat);
        DestroyImmediate(sign2.GetComponent<BoxCollider>());
    }

    private void CreateCityTrafficGantry(GameObject parent, Vector3 pos)
    {
        GameObject gantry = new GameObject("CityTrafficGantry");
        gantry.transform.SetParent(parent.transform, false);
        gantry.transform.localPosition = pos;

        // Slim pillars
        GameObject pL = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        pL.transform.SetParent(gantry.transform, false);
        pL.transform.localPosition = new Vector3(-9.5f, 3.6f, 0f);
        pL.transform.localScale = new Vector3(0.25f, 3.6f, 0.25f);
        DestroyImmediate(pL.GetComponent<CapsuleCollider>());
        if (poleMat != null) pL.GetComponent<MeshRenderer>().sharedMaterial = poleMat;

        GameObject pR = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        pR.transform.SetParent(gantry.transform, false);
        pR.transform.localPosition = new Vector3(9.5f, 3.6f, 0f);
        pR.transform.localScale = new Vector3(0.25f, 3.6f, 0.25f);
        DestroyImmediate(pR.GetComponent<CapsuleCollider>());
        if (poleMat != null) pR.GetComponent<MeshRenderer>().sharedMaterial = poleMat;

        // Cross Beam
        GameObject beam = CreateBox(gantry, "SignalBeam", new Vector3(0f, 6.8f, 0f), new Vector3(19.5f, 0.35f, 0.35f), poleMat);
        DestroyImmediate(beam.GetComponent<BoxCollider>());

        // 4 Overhead Traffic Signal Lights (One over each lane)
        float[] laneX = new float[] { -5.7f, -1.9f, 1.9f, 5.7f };
        for (int i = 0; i < laneX.Length; i++)
        {
            GameObject box = CreateBox(gantry, $"SignalHead_{i}", new Vector3(laneX[i], 6.0f, 0f), new Vector3(0.6f, 1.2f, 0.4f), poleMat);
            DestroyImmediate(box.GetComponent<BoxCollider>());
            // Glowing light bulb
            GameObject bulb = CreateBox(box, "Bulb", new Vector3(0f, 0f, -0.22f), new Vector3(0.35f, 0.35f, 0.08f), lampGlowMat);
            DestroyImmediate(bulb.GetComponent<BoxCollider>());
        }
    }
    #endregion
}
