using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class MapGenerator : MonoBehaviour
{
    [System.Serializable]
    public class NoiseConfig 
    {  
        public int octaves;
        public float maxAmplitude;
        public float minFrequency;
        public float maxSeed;
    }
    [System.Serializable]
    public class WorldMapConfiguration 
    {
        public int width;
        public int height;

        public int islandsCount;
        public int islandMinSize, islandMaxSize;

        [Range(0, 1)]
        public float minIF, maxIF;
        [Range(0, 1)]
        public float minFBMF, maxFBMF;

        public float minHeight, maxHeight;
        
        [Range(0, 2)]
        public float terrainScale;

        [Header("Detail resolution = width/detailResolutionDivider")]
        public int detailResolutionDivider;
        public int detailResolutionPatch;

        public float sandIntervalSize;

        public NoiseConfig noise;
    }
    [System.Serializable]
    public class IslandConfiguration
    {
        public Vector2 center;
        public int size;
        public float islandFactor;
        public float fbmFactor;
        public Biome biome;

        public IslandConfiguration(Vector2 center, int size, float islandf, float fbmf, Biome biome) 
        {
            this.center = center;
            this.size = size;
            this.islandFactor = islandf;
            this.fbmFactor = fbmf;
            this.biome = biome;
        }
    }

    [System.Serializable]
    public class WorldObject
    {
        public Vector3 position;
        public Quaternion rotation;

        public WorldObject(Vector3 pos, Quaternion rot)
        {
            this.position = pos;
            this.rotation = rot;
        }
    }
    [System.Serializable]
    public class WorldPrefab
    {
        public string directory;

        [System.NonSerialized]
        public GameObject gameObj;

        public List<WorldObject> objects;

        public void GetPrefab() => gameObj = Resources.Load<GameObject>(directory);

        public WorldPrefab(string dir)
        {
            this.directory = dir;
            this.objects = new List<WorldObject>();

            GetPrefab();
        }
    }
    [System.Serializable]
    public class WorldObjects
    {
        public List<WorldPrefab> prefabs;
        public List<string> prefabsDir;

        public bool initialized = false;

        public WorldPrefab GetPrefab(string dir)
        {
            int idx = prefabsDir.IndexOf(dir);
            if (idx != -1)
            {
                WorldPrefab prefab = prefabs[idx];

                return prefab;
            }
            else
            {
                WorldPrefab prefab = new WorldPrefab(dir);

                prefabsDir.Add(dir);
                prefabs.Add(prefab);

                return prefab;
            }
        }

        public WorldObjects()
        {
            this.prefabs = new List<WorldPrefab>();
            this.prefabsDir = new List<string>();
        }
    }

    [System.Serializable]
    public class WorldMap 
    {
        MapGenerator generator;
        public WorldMapConfiguration config;

        [System.NonSerialized]
        public Texture2D mapPreview;

        public float[] noiseMap, heightMap;

        public IslandConfiguration[] islands;

        public WorldObjects worldObjects;

        public Cell[] mapCells;
        public Biome[] biomes;

        public int alphamapWidth, alphamapHeight;

        public Vector3 playerSpawn;

        [System.NonSerialized]
        public TerrainData terrain;
        [System.NonSerialized]
        public GameObject terrainObject;

        public float seaLevel;

        public Cell GetMapCell(int x, int y) => mapCells[x + y * alphamapWidth];
        public void SetMapCell(int x, int y, Cell cell) => mapCells[x + y * alphamapWidth] = cell;

        public Cell WorldCoords2Cell(Vector3 coords)
        {
            Vector3 terrainPos = terrainObject.transform.position;
            Vector2 offset = new Vector2(coords.x - terrainPos.x, coords.z - terrainPos.z);

            Vector2 uv = new Vector2(offset.x/(float)config.width, offset.y/(float)config.height);

            if (uv.x >= 0 && uv.x <= 1 && uv.y >= 0 && uv.y <= 1)
                return GetMapCell(Mathf.FloorToInt(uv.x * alphamapWidth), Mathf.FloorToInt(uv.y * alphamapHeight));
            else
                return Cell.Undefined;
        }

        public void DrawMapPreview() 
        {
            Gradient CreateGradient(Color groundColor)
            {
                Gradient gradient = new Gradient();
                GradientColorKey[] colors = new GradientColorKey[6];
                colors[0] = new GradientColorKey(generator.peviewMapColors.deepWater, 0);
                colors[1] = new GradientColorKey(generator.peviewMapColors.highWater, seaLevel);
                colors[2] = new GradientColorKey(generator.peviewMapColors.sand, seaLevel + 0.001f);
                colors[3] = new GradientColorKey(generator.peviewMapColors.sand, seaLevel + config.sandIntervalSize);
                colors[4] = new GradientColorKey(groundColor, seaLevel + config.sandIntervalSize + 0.001f);
                colors[5] = new GradientColorKey(groundColor, 1);
                GradientAlphaKey[] alphas = new GradientAlphaKey[2];
                alphas[0] = new GradientAlphaKey(1, 0);
                alphas[1] = new GradientAlphaKey(1, 1);
                gradient.SetKeys(colors, alphas);
                return gradient;
            }

            Gradient normalGradient = CreateGradient(generator.peviewMapColors.grass);
            Gradient tropicGradient = CreateGradient(generator.peviewMapColors.tropicGrass);

            Color[] pixels = new Color[config.width * config.height];
            for (int y = 0; y < config.height; y++)
            {
                for (int x = 0; x < config.width; x++)
                {
                    Gradient gradient = biomes[x + y * config.width] switch 
                    {
                        MapGenerator.Biome.Tropic => tropicGradient,
                        _ => normalGradient
                    };
                    pixels[x + y * config.width] = gradient.Evaluate(heightMap[x + y * config.width]);
                }
            }

            mapPreview.SetPixels(pixels);
            mapPreview.Apply();
        }

        public void FractalBrownianMotion(Vector2 seed) 
        {
            NoiseConfig noiseConfig = config.noise;

            for (int y = 0; y < config.height; y++) 
            {
                for (int x = 0; x < config.width; x++)
                {
                    float value = 0;
                    float amplitude = noiseConfig.maxAmplitude;
                    float frequency = noiseConfig.minFrequency;

                    float xCoord = seed.x + (float)x / (float)config.width;
                    float yCoord = seed.y + (float)y / (float)config.height;

                    for (int i = 0; i < noiseConfig.octaves; i++) 
                    {
                        value += amplitude * Mathf.PerlinNoise(xCoord * frequency, yCoord * frequency);

                        amplitude *= 0.5f;
                        frequency *= 2;
                    }

                    noiseMap[x + y * config.width] = value;
                }
            }
        }

        public void GenerateIsland(IslandConfiguration islandConfig, int index) 
        {
            for (int y = 0; y < config.height; y++)
            {
                for (int x = 0; x < config.width; x++)
                {
                    Vector2 offset = islandConfig.center - new Vector2(x, y);

                    float factor = islandConfig.islandFactor * (0.75f - 2 * Mathf.Pow(Mathf.Clamp01(offset.magnitude/(islandConfig.size * 0.5f)), 2));
                    
                    float fbm = noiseMap[x + y * config.width] * islandConfig.fbmFactor;
                    
                    float e = (fbm + factor)/2;

                    heightMap[x + y * config.width] = Mathf.Max(heightMap[x + y * config.width], e);

                    if (e > seaLevel)
                        biomes[x + y * config.width] = (Biome)(Mathf.Max((int)biomes[x + y * config.width], (int)islandConfig.biome));
                }
            }

            islands[index] = islandConfig;
        }

        public WorldMap(MapGenerator generator, WorldMapConfiguration config) 
        {
            this.generator = generator;
            this.config = config;

            islands = new IslandConfiguration[config.islandsCount];

            seaLevel = -config.minHeight/(config.maxHeight - config.minHeight);

            noiseMap = new float[config.width * config.height];
            heightMap = new float[config.width * config.height];
            biomes = new MapGenerator.Biome[config.width * config.height];

            worldObjects = new WorldObjects();

            mapPreview = MapGenerator.CreateTexture2D(config.width, config.height, TextureFormat.ARGB32, false, 0);
        }
    }

    [System.Serializable]
    public class WorldMapSerialized
    {
        public WorldMapConfiguration config;
        public IslandConfiguration[] islands;

    }

    [System.Serializable]
    public class PreviewColors
    {
        public Color deepWater;
        public Color highWater;
        public Color sand;
        public Color grass;
        public Color tropicGrass;
    }

    [System.Serializable]
    public enum Cell
    {
        Undefined = 0,
        Ocean = 1,
        Sand = 2,
        Grass = 3,
        Lake = 4
    };

    [System.Serializable]
    public enum Biome
    {
        None,
        Normal,
        Tropic
    };

    [System.Serializable]
    public class TerrainCell 
    {
        public Biome biome;
        public Cell key;
        public TerrainLayer layer;
    }

    [System.Serializable]
    public class TerrainCells
    {
        public TerrainCell[] cells;

        public TerrainLayer[] ToLayers() 
        {
            TerrainLayer[] layers = new TerrainLayer[cells.Length];
            int i = 0;
            Array.ForEach(cells, cell => layers[i++] = cell.layer);
            return layers;
        }
    }

    [System.Serializable]
    public class Detail
    {
        public Cell[] cells;
        public Biome[] biomes;
        public int cellPadding;
        public int detailsPerCell;
        public bool terrainDetails;
        public float chance;
        public int minDistance;
        public string prototypeDir;

        // DetailPrototype fields
        public float density;
        public Color dryColor;
        public Color healthyColor;
        public Texture2D prototypeTexture;
        public DetailRenderMode renderMode;
        public float maxHeight;
        public float maxWidth;
        public float minHeight;
        public float minWidth;
        public float alignToGround;

        public static explicit operator DetailPrototype(Detail d)
        {
            if (d is null)
                throw new ArgumentNullException(nameof(d));
            
            return new DetailPrototype
            {
                density = d.density,
                dryColor = d.dryColor,
                healthyColor = d.healthyColor,
                prototypeTexture = d.prototypeTexture,
                renderMode = d.renderMode,
                maxHeight = d.maxHeight,
                maxWidth = d.maxWidth,
                minHeight = d.minHeight,
                minWidth = d.minWidth,
                alignToGround = d.alignToGround,
            };
        }
    }

    public RawImage[] debugImages;

    public WorldMapConfiguration startConfig;

    public PreviewColors peviewMapColors;

    public TerrainCells terrainLayers;

    public OceanGenerator oceanGenerator;
    public OceanShadersHandler shadersHandler;

    public Detail[] details;

    public static WorldMap currentMap;

    public static Texture2D ReadPixelsFromRenderTexture(RenderTexture rt, TextureFormat format)
    {
        Texture2D result = CreateTexture2D(rt.width, rt.height, format);
    
        RenderTexture currentRT = RenderTexture.active;
        RenderTexture.active = rt;
    
        result.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0);
        result.Apply();
    
        RenderTexture.active = currentRT;
    
        return result;
    }

    public static Texture2D CreateTexture2D(
        int sizex, int sizey,
        TextureFormat format = TextureFormat.ARGB32,
        bool linear = true,
        int mipCount = 0
    ) {
        Texture2D t = new Texture2D(sizex, sizey, format, mipCount, linear);
        t.wrapMode = TextureWrapMode.Clamp;
        return t;
    }

    public WorldMap GenerateWorldMap(WorldMapConfiguration config) 
    {
        WorldMap worldMap = new WorldMap(this, config);

        Vector2 seed = new Vector2(UnityEngine.Random.Range(0, config.noise.maxSeed), UnityEngine.Random.Range(0, config.noise.maxSeed));
        worldMap.FractalBrownianMotion(seed);

        print($"map seed = {seed.x}+{seed.y}");

        for (int i = 0; i < config.islandsCount; i++)
        {
            int size = (int)UnityEngine.Random.Range(config.islandMinSize, config.islandMaxSize);

            Vector2 center = new Vector2(config.width * 0.5f, config.height * 0.5f);

            if (config.islandsCount > 1)
            {
                int hsize = Mathf.CeilToInt(size/2);
                center = new Vector2(UnityEngine.Random.Range(hsize, config.width - hsize), UnityEngine.Random.Range(hsize, config.height - hsize));
            }

            Biome biome = (Biome)(UnityEngine.Random.Range(1, Enum.GetNames(typeof(Biome)).Length));

            float islandFactor = UnityEngine.Random.Range(config.minIF, config.maxIF);
            float fbmFactor = UnityEngine.Random.Range(config.minFBMF, config.maxFBMF);
            IslandConfiguration islandConfig = new IslandConfiguration(center, size, islandFactor, fbmFactor, biome);

            worldMap.GenerateIsland(islandConfig, i);
        }

        worldMap.DrawMapPreview();

        return worldMap;
    }

    void FillTextureMap(Cell[] map, int startX, int startY, int width, int height, Cell fillValue)
    {
        Stack<(int, int)> stack = new Stack<(int, int)>();
        stack.Push((startX, startY));
        
        while (stack.Count > 0)
        {
            var (x, y) = stack.Pop();
            
            if (x < 0 || x >= width || y < 0 || y >= height)
            {
                continue;
            }
            
            if (map[x + y * width] != Cell.Undefined)
            {
                continue;
            }
            
            map[x + y * width] = fillValue;
            
            stack.Push((x + 1, y));
            stack.Push((x - 1, y));
            stack.Push((x, y + 1));
            stack.Push((x, y - 1));
        }
    }

    void FillBoolMapCircle(bool[,] map, int cx, int cy, int r)
    {
        if (r <= 0) return;

        for (int y = cy - r; y <= cy + r; y++)
        {
            for (int x = cx - r; x <= cx + r; x++)
            {
                float dist = new Vector2(cx - x, cy - y).magnitude;

                if (dist <= r)
                    map[x, y] = true;
            }
        }
    }

    void FillAlphaMaps(TerrainData terrainData, WorldMap worldMap)
    {
        int width = terrainData.alphamapWidth;
        int height = terrainData.alphamapHeight;

        worldMap.alphamapWidth = width;
        worldMap.alphamapHeight = height;

        float[,,] alphaMaps = terrainData.GetAlphamaps(0, 0, width, height);

        float grassHeight = worldMap.seaLevel + worldMap.config.sandIntervalSize;

        float GetMapHeight(int x, int y) 
        {
            return terrainData.GetHeight(
                    Mathf.RoundToInt((float)x / width * terrainData.heightmapResolution),
                    Mathf.RoundToInt((float)y / height * terrainData.heightmapResolution)
                ) / terrainData.size.y;
        }

        worldMap.mapCells = new Cell[width * height];

        for (int y = 0; y < height; y++)
        {
            for (int x = 0; x < width; x++)
            {
                float alphaHeight = GetMapHeight(x, y);

                worldMap.SetMapCell(x, y, Cell.Undefined);

                if (alphaHeight >= grassHeight)
                    worldMap.SetMapCell(x, y, Cell.Grass);
            }
        }

        bool filled = false;

        for (int y = 0; y < height; y++)
        {
            if (filled) break;

            for (int x = 0; x < width; x++)
            {
                if ((x == 0 || y == 0 || x == width - 1 || y == height - 1) && worldMap.GetMapCell(x, y) == Cell.Undefined)
                {
                    FillTextureMap(worldMap.mapCells, x, y, width, height, Cell.Ocean);
                    filled = true;
                    break;
                }
            }
        }

        for (int y = 0; y < height; y++)
        {
            for (int x = 0; x < width; x++)
            {
                float alphaHeight = GetMapHeight(x, y);

                if (worldMap.GetMapCell(x, y) == Cell.Undefined)
                {
                    if (alphaHeight > worldMap.seaLevel)
                    {
                        worldMap.SetMapCell(x, y, Cell.Grass);
                    }
                    else 
                    {
                       worldMap.SetMapCell(x, y, Cell.Lake);
                    }
                }
                else if (worldMap.GetMapCell(x, y) == Cell.Ocean)
                {
                    if (alphaHeight > worldMap.seaLevel)
                    {
                        worldMap.SetMapCell(x, y, Cell.Sand);
                    }
                }

                Cell texture = worldMap.GetMapCell(x, y);

                Biome biome = worldMap.biomes[
                    Mathf.RoundToInt((float)x/width * worldMap.config.width) +
                    Mathf.RoundToInt((float)y/height * worldMap.config.height) * worldMap.config.width
                ];

                for (int i = 0; i < terrainLayers.cells.Length; i++)
                {
                    TerrainCell cell = terrainLayers.cells[i];
                    alphaMaps[y, x, i] = (cell.key == texture && (cell.biome == biome || cell.biome == Biome.None)) ? 1 : 0;
                }
            }
        }

        terrainData.SetAlphamaps(0, 0, alphaMaps);
    }

    void FillDetailMaps(TerrainData terrainData, WorldMap worldMap)
    {
        DetailPrototype[] prototypes = new DetailPrototype[details.Length];

        for (int i = 0; i < details.Length; i++)
        {
            prototypes[i] = (DetailPrototype)(details[i]);
        }

        terrainData.detailPrototypes = prototypes;

        int detailRes = terrainData.detailResolution;

        Cell GetCell(int x, int y) => worldMap.mapCells[
                Mathf.FloorToInt((float)x/detailRes * terrainData.alphamapWidth) + 
                Mathf.FloorToInt((float)y/detailRes * terrainData.alphamapHeight) * terrainData.alphamapWidth
            ];

        bool PaddingCheck(int x, int y, Cell cell, int i, int maxIterations)
        {
            if (i > maxIterations) 
                return true;

            bool padding = GetCell(x+1, y) == cell && GetCell(x, y+1) == cell && GetCell(x-1, y) == cell && GetCell(x, y-1) == cell;

            if (i == maxIterations)
                return padding;
            else if (padding)
            {
                bool right = PaddingCheck(x+1, y, cell, ++i, maxIterations);
                bool left = PaddingCheck(x-1, y, cell, i, maxIterations);
                bool up = PaddingCheck(x, y+1, cell, i, maxIterations);
                bool bottom = PaddingCheck(x, y-1, cell, i, maxIterations);

                return right && left && up && bottom;
            }

            return false;
        }

        void TerrainDetail(Detail detail, int index)
        {
            int[,] detailsMap = new int[detailRes, detailRes];

            for (int y = 0; y < detailRes; y++)
            {
                for (int x = 0; x < detailRes; x++)
                {
                    Cell cell = GetCell(x, y);
                    Biome biome = worldMap.biomes[
                        Mathf.FloorToInt((float)x/detailRes * worldMap.config.width) + 
                        Mathf.FloorToInt((float)y/detailRes * worldMap.config.height) * worldMap.config.width
                    ];

                    if (Array.IndexOf(detail.cells, cell) != -1 && Array.IndexOf(detail.biomes, biome) != -1 && 
                        PaddingCheck(x, y, cell, 1, detail.cellPadding))
                    {
                        detailsMap[y, x] = detail.detailsPerCell;
                    }
                    else
                        detailsMap[y, x] = 0;
                }
            }

            terrainData.SetDetailLayer(0, 0, index, detailsMap);
        }
        
        void GameObjectDetail(Detail detail)
        {
            int alphaWidth = worldMap.alphamapWidth;
            int alphaHeight = worldMap.alphamapHeight;

            bool[,] freeCells = detail.minDistance > 0 ? new bool[alphaWidth, alphaHeight] : null;

            for (int y = 0; y < alphaHeight; y++)
            {
                for (int x = 0; x < alphaWidth; x++)
                {
                    WorldMapConfiguration worldConfig = worldMap.config;

                    if (detail.minDistance > 0 && freeCells[x, y]) continue;

                    int detailX = Mathf.FloorToInt((float)x/alphaWidth * detailRes);
                    int detailY = Mathf.FloorToInt((float)y/alphaHeight * detailRes);

                    Cell cell = worldMap.GetMapCell(x, y);
                    Biome biome = worldMap.biomes[
                        Mathf.FloorToInt((float)x/alphaWidth * worldMap.config.width) + 
                        Mathf.FloorToInt((float)y/alphaHeight * worldMap.config.height) * worldMap.config.width
                    ];

                    if (Array.IndexOf(detail.cells, cell) != -1 && Array.IndexOf(detail.biomes, biome) != -1 &&
                        PaddingCheck(detailX, detailY, cell, 1, detail.cellPadding) && UnityEngine.Random.value < detail.chance)
                    {
                        int heights = worldConfig.width/alphaWidth;

                        int tx = x * heights + UnityEngine.Random.Range(0, heights);
                        int ty = y * heights + UnityEngine.Random.Range(0, heights);

                        float height = worldConfig.minHeight + terrainData.GetHeight(tx, ty);
                        Vector3 position = new Vector3(tx * worldConfig.terrainScale, height, ty * worldConfig.terrainScale);

                        WorldPrefab prefab = worldMap.worldObjects.GetPrefab(detail.prototypeDir);

                        Vector2 circle = UnityEngine.Random.insideUnitCircle;
                        Quaternion rotation = Quaternion.LookRotation(new Vector3(circle.x, 0, circle.y), Vector3.up);

                        GameObject cloned = Instantiate(prefab.gameObj, position, rotation);

                        prefab.objects.Add(new WorldObject(position, rotation));

                        FillBoolMapCircle(freeCells, x, y, detail.minDistance);
                    }
                }
            }
        }

        void WorldObjectDetail(Detail detail)
        {
            WorldPrefab prefab = worldMap.worldObjects.GetPrefab(detail.prototypeDir);

            foreach (WorldObject obj in prefab.objects)
            {
                GameObject cloned = Instantiate(prefab.gameObj, obj.position, obj.rotation);
            }
        }

        for (int i = 0; i < details.Length; i++)
        {
            Detail detail = details[i];

            if (detail.terrainDetails)
            {
                TerrainDetail(detail, i);
            }
            else 
            {
                if (worldMap.worldObjects.initialized)
                    WorldObjectDetail(detail);
                else
                    GameObjectDetail(detail);
            }
        }

        worldMap.worldObjects.initialized = true;
    }

    public Vector3 GeneratePlayerSpawn(TerrainData terrainData, WorldMap worldMap)
    {
        List<Vector3> spawns = new List<Vector3>();

        bool IsBorderCell(int x, int y, Cell group)
        {
            bool c000 = worldMap.GetMapCell(x - 1, y + 1) == group;
            bool c001 = worldMap.GetMapCell(x, y + 1) == group;
            bool c010 = worldMap.GetMapCell(x + 1, y + 1) == group;
            bool c011 = worldMap.GetMapCell(x - 1, y) == group;
            bool c100 = worldMap.GetMapCell(x + 1, y) == group;
            bool c101 = worldMap.GetMapCell(x - 1, y - 1) == group;
            bool c110 = worldMap.GetMapCell(x, y - 1) == group;
            bool c111 = worldMap.GetMapCell(x + 1, y - 1) == group;

            return c000 || c001 || c010 || c011 || c100 || c101 || c110 || c111;
        }

        int alphaWidth = terrainData.alphamapWidth;
        int alphaHeight = terrainData.alphamapHeight;

        for (int x = 1; x < alphaWidth - 1; x++)
        {
            for (int y = 1; y < alphaHeight - 1; y++)
            {
                Cell cell = worldMap.GetMapCell(x, y);

                if (cell == Cell.Sand && IsBorderCell(x, y, Cell.Grass))
                {
                    int heights = worldMap.config.width/alphaWidth;

                    float height = worldMap.config.minHeight + terrainData.GetHeight(
                        Mathf.RoundToInt((float)x / alphaWidth * terrainData.heightmapResolution) + heights/2,
                        Mathf.RoundToInt((float)y / alphaHeight * terrainData.heightmapResolution) + heights/2
                    );

                    spawns.Add(new Vector3(x * heights + heights/2, height + 2, y * heights + heights/2));
                }
            }
        }
    
        return spawns[UnityEngine.Random.Range(0, spawns.Count)];
    }

    public void CreateTerrain(WorldMap worldMap) 
    {
        TerrainData terrainData = new TerrainData();

        int width = worldMap.config.width;
        int height = worldMap.config.height;

        int resolution = width + 1;
        float heightScale = worldMap.config.maxHeight - worldMap.config.minHeight;
        
        terrainData.heightmapResolution = resolution;

        terrainData.size = new Vector3(width * worldMap.config.terrainScale, heightScale, height * worldMap.config.terrainScale);
        
        float[,] heights = new float[width, height];

        for (int y = 0; y < height; y++)
        {
            for (int x = 0; x < width; x++)
            {
                heights[y, x] = worldMap.heightMap[x + y * worldMap.config.width];
            }
        }

        terrainData.SetHeights(0, 0, heights);

        terrainData.SetDetailResolution(width/worldMap.config.detailResolutionDivider, worldMap.config.detailResolutionPatch);

        terrainData.terrainLayers = terrainLayers.ToLayers();

        FillAlphaMaps(terrainData, worldMap);
        FillDetailMaps(terrainData, worldMap);

        GameObject terrainObject = Terrain.CreateTerrainGameObject(terrainData);

        terrainObject.transform.position = Vector3.up * worldMap.config.minHeight;

        worldMap.terrainObject = terrainObject;
        worldMap.terrain = terrainData;
        worldMap.playerSpawn = GeneratePlayerSpawn(terrainData, worldMap);
    }

    public WorldMap CreateWorld(WorldMapConfiguration config)
    {
        WorldMap world = GenerateWorldMap(startConfig);

        CreateTerrain(world);

        oceanGenerator.CreateOcean(world);
        
        return world;
    }

    void Start() 
    {
        if (!ResourcesManager.Instance.globalConfig.TestMode)
        {
            WorldMap world = CreateWorld(startConfig);

            MapGenerator.currentMap = world;

            PlayerCamera.TeleportToSpawn();

            //debugImages[0].texture = world.mapPreview;
        }
    }
}
