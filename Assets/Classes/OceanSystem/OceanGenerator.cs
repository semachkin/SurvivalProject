using System.Collections;
using System.Collections.Generic;
using UnityEngine;

#nullable enable annotations

public class OceanGenerator : MonoBehaviour
{
    [System.Serializable]
    public class OceanConfiguration 
    {
        public int ChunkSize;
        public int LODs;
        public int LODRingSize;
        public float ResolutionFactor;
    }

    [System.Flags]
    public enum Seams
    {
        None = 0,
        Left = 1,
        Right = 2,
        Top = 4,
        Bottom = 8,
        All = Left | Right | Top | Bottom
    };

    public enum ChunkType
    {
        None = 0,
        Sand = 1,
        Lake = 2,
        Ocean = 3
    };

    public class Chunk
    {
        public GameObject obj;
        public ChunkType type;

        public Chunk(GameObject obj, ChunkType type)
        {
            this.obj = obj;
            this.type = type;
        }
    }

    public OceanConfiguration config;

    public bool updateMaterialProperties;

    public Chunk?[,] chunks;
    
    public Dictionary<Seams, Mesh>[] LODMeshes;

    public Material oceanMaterial, lakeMaterial;

    Material[] materials;

    public void Initialize(OceanShadersHandler handler) {     

        for (int i = 0; i < handler.cascades.Length; i++) {
            oceanMaterial.SetTexture($"_Displacement_c{i}", handler.cascades[i].Displacement);
            oceanMaterial.SetTexture($"_Derivatives_c{i}", handler.cascades[i].Derivatives);
            oceanMaterial.SetTexture($"_Turbulence_c{i}", handler.cascades[i].Turbulence);

            lakeMaterial.SetTexture($"_Displacement_c{i}", handler.cascades[i].Displacement);
            lakeMaterial.SetTexture($"_Derivatives_c{i}", handler.cascades[i].Derivatives);
            lakeMaterial.SetTexture($"_Turbulence_c{i}", handler.cascades[i].Turbulence);
        }

        oceanMaterial.SetTexture("_FoamTexture", handler.NoiseTexture);
        lakeMaterial.SetTexture("_FoamTexture", handler.NoiseTexture);

        materials = new Material[3];
        materials[0] = new Material(oceanMaterial);
        materials[0].EnableKeyword("CLOSE");

        materials[1] = new Material(oceanMaterial);
        materials[1].EnableKeyword("MID");
        materials[1].DisableKeyword("CLOSE");

        materials[2] = new Material(oceanMaterial);
        materials[2].DisableKeyword("MID");
        materials[2].DisableKeyword("CLOSE");
    }

    void UpdateMaterials()
    {
        for (int i = 0; i < 3; i++)
        {
            materials[i].CopyPropertiesFromMaterial(oceanMaterial);
        }
        materials[0].EnableKeyword("CLOSE");
        materials[1].EnableKeyword("MID");
        materials[1].DisableKeyword("CLOSE");
        materials[2].DisableKeyword("MID");
        materials[2].DisableKeyword("CLOSE");
    }

    Mesh CreatePlaneMesh(int width, int height, float scale, Seams seams = Seams.None)
    {
        Mesh mesh = new Mesh();

        if ((width + 1) * (height + 1) >= 0x10000)
            mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;

        Vector3[] vertices = new Vector3[(width + 1) * (height + 1)];

        int[] triangles = new int[width * height * 2 * 3];

        Vector3[] normals = new Vector3[(width + 1) * (height + 1)];

        for (int i = 0; i < height + 1; i++)
        {
            for (int j = 0; j < width + 1; j++)
            {
                int x = j;
                int z = i;

                if ((i == 0 && seams.HasFlag(Seams.Bottom)) || (i == height && seams.HasFlag(Seams.Top)))
                    x = x - (x % 2);
                if ((j == 0 && seams.HasFlag(Seams.Left)) || (j == width && seams.HasFlag(Seams.Right)))
                    z = z - (z % 2);

                vertices[j + i * (width + 1)] = new Vector3(x, 0, z) * scale;
                normals[j + i * (width + 1)] = Vector3.up;
            }
        }

        int tris = 0;
        for (int i = 0; i < height; i++)
        {
            for (int j = 0; j < width; j++)
            {
                int k = j + i * (width + 1);
                if ((i + j) % 2 == 0)
                {
                    triangles[tris++] = k;
                    triangles[tris++] = k + width + 1;
                    triangles[tris++] = k + width + 2;

                    triangles[tris++] = k;
                    triangles[tris++] = k + width + 2;
                    triangles[tris++] = k + 1;
                }
                else
                {
                    triangles[tris++] = k;
                    triangles[tris++] = k + width + 1;
                    triangles[tris++] = k + 1;

                    triangles[tris++] = k + 1;
                    triangles[tris++] = k + width + 1;
                    triangles[tris++] = k + width + 2;
                }
            }
        }

        mesh.vertices = vertices;
        mesh.triangles = triangles;
        mesh.normals = normals;
        return mesh;
    }

    public void InstantiateObjects(MapGenerator.WorldMap world) 
    {
        int chunksX = world.config.width/config.ChunkSize;
        int chunksY = world.config.height/config.ChunkSize;

        chunks = new Chunk[chunksX, chunksY];

        for (int y = 0; y < chunksY; y++)
        {
            for (int x = 0; x < chunksX; x++)
            {
                int startX = x * config.ChunkSize;
                int startY = y * config.ChunkSize;

                ChunkType chunkType = ChunkType.None;

                for (int ys = startY; ys < startY + config.ChunkSize; ys++)
                {
                    for (int xs = startX; xs < startX + config.ChunkSize; xs++)
                    {
                        int alphaX = Mathf.FloorToInt((float)xs/world.config.width * world.alphamapWidth);
                        int alphaY = Mathf.FloorToInt((float)ys/world.config.height * world.alphamapHeight);

                        ChunkType cellType = world.GetMapCell(alphaX, alphaY) switch
                        {
                            MapGenerator.Cell.Ocean => ChunkType.Ocean,
                            MapGenerator.Cell.Sand => ChunkType.Sand,
                            MapGenerator.Cell.Lake => ChunkType.Lake,
                            _ => ChunkType.None
                        };

                        if ((int)cellType > (int)chunkType)
                            chunkType = cellType;
                    }
                }

                if (chunkType == ChunkType.None) continue;

                GameObject gameObj = new GameObject();

                gameObj.name = $"Chunk{y}:{x}";
                gameObj.transform.SetParent(transform);
                gameObj.transform.localPosition = new Vector3(x, 0, y) * config.ChunkSize * world.config.terrainScale;
                gameObj.layer = gameObject.layer;

                gameObj.AddComponent<MeshFilter>();

                MeshRenderer meshRenderer = gameObj.AddComponent<MeshRenderer>();

                meshRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                meshRenderer.receiveShadows = true;
                meshRenderer.motionVectorGenerationMode = MotionVectorGenerationMode.Camera;
                meshRenderer.allowOcclusionWhenDynamic = false;

                Chunk chunk = new Chunk(gameObj, chunkType);

                chunks[x, y] = chunk;
            }
        }
    }

    public void CreateMeshes(float terrainScale)
    {
        LODMeshes = new Dictionary<Seams, Mesh>[config.LODs];

        for (int i = 0; i < config.LODs; i++)
        {
            float k = (float)(1 << i) * config.ResolutionFactor * terrainScale;
            int meshSize = Mathf.CeilToInt((config.ChunkSize/k) * terrainScale);

            Dictionary<Seams, Mesh> lod = new Dictionary<Seams, Mesh> 
            {
                { Seams.None, CreatePlaneMesh(meshSize, meshSize, k) },
                { Seams.Left, CreatePlaneMesh(meshSize, meshSize, k, Seams.Left) },
                { Seams.Right, CreatePlaneMesh(meshSize, meshSize, k, Seams.Right) },
                { Seams.Top, CreatePlaneMesh(meshSize, meshSize, k, Seams.Top) },
                { Seams.Bottom, CreatePlaneMesh(meshSize, meshSize, k, Seams.Bottom) },
                { Seams.Left | Seams.Top, CreatePlaneMesh(meshSize, meshSize, k, Seams.Left | Seams.Top) },
                { Seams.Left | Seams.Bottom, CreatePlaneMesh(meshSize, meshSize, k, Seams.Left | Seams.Bottom) },
                { Seams.Right | Seams.Top, CreatePlaneMesh(meshSize, meshSize, k, Seams.Right | Seams.Top) },
                { Seams.Right | Seams.Bottom, CreatePlaneMesh(meshSize, meshSize, k, Seams.Right | Seams.Bottom) },
                { Seams.All, CreatePlaneMesh(meshSize, meshSize, k, Seams.All) }
            };

            LODMeshes[i] = lod;
        }
    }

    Material GetMaterial(int lod, ChunkType chunkType)
    {
        if (chunkType == ChunkType.Ocean || chunkType == ChunkType.Sand)
        {
            if (lod == config.LODs)
                return materials[2];
            if (lod > (config.LODs - 1)/2)
                return materials[1];
        
            return materials[0];
        }
        else
        {
            return lakeMaterial;
        }
    }

    void UpdateMeshes(int chunkX, int chunkZ)
    {
        if (chunks == null) return;
        
        for (int z = 0; z < chunks.GetLength(1); z++)
        {
            for (int x = 0; x < chunks.GetLength(0); x++)
            {
                Chunk chunk = chunks[x, z];

                if (chunk is null) continue;

                int offsetX = x - chunkX;
                int offsetZ = z - chunkZ;

                int distance = (int)Mathf.Max(Mathf.Abs(offsetX), Mathf.Abs(offsetZ));

                int lod = (int)Mathf.Min(distance/config.LODRingSize, config.LODs - 1);

                Dictionary<Seams, Mesh> meshes = LODMeshes[lod];

                int maxDistance = ++lod * config.LODRingSize - 1;

                MeshFilter filter = chunk.obj.GetComponent<MeshFilter>();
                MeshRenderer renderer = chunk.obj.GetComponent<MeshRenderer>();

                renderer.material = GetMaterial(lod, chunk.type);

                if (lod == 1 && config.LODRingSize == 1)
                {
                    filter.mesh = meshes[Seams.All];
                }
                else if (distance == maxDistance && lod != config.LODs)
                {
                    if (offsetZ == distance)
                    {
                        if (offsetX == distance)
                           filter.mesh = meshes[Seams.Top | Seams.Right]; 
                        else if (offsetX == -distance)
                           filter.mesh = meshes[Seams.Top | Seams.Left]; 
                        else
                            filter.mesh = meshes[Seams.Top]; 
                    }
                    else if (offsetZ == -distance)
                    {
                        if (offsetX == distance)
                           filter.mesh = meshes[Seams.Bottom | Seams.Right]; 
                        else if (offsetX == -distance)
                           filter.mesh = meshes[Seams.Bottom | Seams.Left]; 
                        else
                            filter.mesh = meshes[Seams.Bottom]; 
                    }
                    else if (offsetX == distance)
                        filter.mesh = meshes[Seams.Right]; 
                    else if (offsetX == -distance)
                        filter.mesh = meshes[Seams.Left]; 
                }
                else
                    filter.mesh = meshes[Seams.None];
            }
        }
    }

    int lastChunkX, lastChunkZ = -1;

    void FixedUpdate()
    {
        Vector3 pos = Camera.main.transform.position;

        int curChunkX = (int)pos.x/config.ChunkSize;
        int curChunkZ = (int)pos.z/config.ChunkSize;

        if (curChunkX != lastChunkX || curChunkZ != lastChunkZ)
        {
            UpdateMeshes(curChunkX, curChunkZ);

            lastChunkX = curChunkX;
            lastChunkZ = curChunkZ;
        }

        if (updateMaterialProperties)
        {
            UpdateMaterials();
        }
    }

    public void CreateOcean(MapGenerator.WorldMap worldMap)
    {
        CreateMeshes(worldMap.config.terrainScale);
        InstantiateObjects(worldMap);
    }
}
