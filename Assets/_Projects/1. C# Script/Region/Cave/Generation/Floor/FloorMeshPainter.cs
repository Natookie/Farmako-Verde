using UnityEngine;
using System.Collections.Generic;

public class FloorMeshPainter
{
    private const int CHUNK_SIZE = 16;

    private float wallHeight = 1f;
    private GameObject wallPrefabForHeight;

    public float WallHeight => wallHeight;

    public void Paint(
        HashSet<Vector2Int> floorTiles,
        HashSet<Vector2Int> wallTiles,
        Dictionary<Vector2Int, BiomeData> tileBiomes,
        FloorConfig config,
        List<RoomInfo> rooms,
        HashSet<Vector2Int> corridorTiles,
        Transform parent,
        Vector3 worldOrigin){

        if(GameAssets.Instance == null || GameAssets.Instance.genericWallPrefab == null){
            Debug.LogWarning("Generic wall prefab not assigned in GameAssets!");
            return;
        }
        if(GameAssets.Instance.genericFloorPrefab == null){
            Debug.LogWarning("Generic floor prefab not assigned in GameAssets!");
            return;
        }

        if(wallPrefabForHeight != GameAssets.Instance.genericWallPrefab){
            wallPrefabForHeight = GameAssets.Instance.genericWallPrefab;
            Renderer r = wallPrefabForHeight.GetComponentInChildren<Renderer>();
            if(r != null) wallHeight = r.localBounds.size.y;
            else wallHeight = 1f;
        }

        float floorUvScale = config.floorTextureScale;
        float wallUvScale = config.wallTextureScale;

        Dictionary<Vector2Int, Material> floorMaterials = new Dictionary<Vector2Int, Material>();
        Dictionary<Vector2Int, Material> wallMaterials = new Dictionary<Vector2Int, Material>();

        foreach(Vector2Int tile in floorTiles){
            if(tileBiomes != null && tileBiomes.TryGetValue(tile, out BiomeData b) && b != null)
                floorMaterials[tile] = b.floorMaterial;
        }
        foreach(Vector2Int tile in wallTiles){
            if(tileBiomes != null && tileBiomes.TryGetValue(tile, out BiomeData b) && b != null)
                wallMaterials[tile] = b.wallMaterial;
        }

        foreach(RoomInfo room in rooms){
            if(!room.IsSpecial) continue;
            RoomData data = room.specialRoom;
            RectInt bnd = room.bounds;
            for(int x = 0; x < bnd.width; x++){
                for(int y = 0; y < bnd.height; y++){
                    Vector2Int tile = new Vector2Int(bnd.x + x, bnd.y + y);
                    bool isOutline = x == 0 || y == 0 || x == bnd.width - 1 || y == bnd.height - 1;
                    if(isOutline){
                        bool isOpening = corridorTiles != null && corridorTiles.Contains(tile);
                        if(isOpening){
                            if(data.doorwayMaterial != null) floorMaterials[tile] = data.doorwayMaterial;
                        }
                        else if(data.outlineMaterial != null){
                            wallMaterials[tile] = data.outlineMaterial;
                        }
                    }
                    else if(data.floorMaterial != null){
                        floorMaterials[tile] = data.floorMaterial;
                    }
                }
            }
        }

        int chunksX = Mathf.CeilToInt((float)config.floorSize.x / CHUNK_SIZE);
        int chunksY = Mathf.CeilToInt((float)config.floorSize.y / CHUNK_SIZE);

        for(int cx = 0; cx < chunksX; cx++){
            for(int cy = 0; cy < chunksY; cy++){
                BuildFloorChunk(cx, cy, floorTiles, wallTiles, floorMaterials, wallMaterials, worldOrigin, parent, floorUvScale, wallUvScale);
            }
        }
    }

    void BuildFloorChunk(
        int cx, int cy,
        HashSet<Vector2Int> floorTiles,
        HashSet<Vector2Int> wallTiles,
        Dictionary<Vector2Int, Material> floorMaterials,
        Dictionary<Vector2Int, Material> wallMaterials,
        Vector3 worldOrigin,
        Transform parent,
        float floorUvScale,
        float wallUvScale){

        int baseX = cx * CHUNK_SIZE;
        int baseY = cy * CHUNK_SIZE;

        Dictionary<Material, MeshBuffer> floorBuffers = new Dictionary<Material, MeshBuffer>();
        Dictionary<Material, MeshBuffer> wallBuffers = new Dictionary<Material, MeshBuffer>();

        for(int dx = 0; dx < CHUNK_SIZE; dx++){
            for(int dy = 0; dy < CHUNK_SIZE; dy++){
                Vector2Int tile = new Vector2Int(baseX + dx, baseY + dy);

                if(floorTiles.Contains(tile)){
                    Material mat = floorMaterials.TryGetValue(tile, out Material m) ? m : null;
                    MeshBuffer buf = GetOrCreateBuffer(floorBuffers, mat);
                    Vector3 worldPos = new Vector3(tile.x + 0.5f + worldOrigin.x, worldOrigin.y, tile.y + 0.5f + worldOrigin.z);
                    AddFloorTopFace(buf, worldPos, 0f, floorUvScale);
                }
                else if(wallTiles.Contains(tile)){
                    Material mat = wallMaterials.TryGetValue(tile, out Material m) ? m : null;
                    MeshBuffer buf = GetOrCreateBuffer(wallBuffers, mat);
                    Vector3 worldPos = new Vector3(tile.x + 0.5f + worldOrigin.x, worldOrigin.y, tile.y + 0.5f + worldOrigin.z);
                    AddWallFaces(buf, worldPos, wallHeight, wallUvScale);
                }
            }
        }

        if(floorBuffers.Count > 0){
            GameObject go = BuildMeshObject($"Floor_{cx}_{cy}", floorBuffers, parent);
        }
        if(wallBuffers.Count > 0){
            GameObject go = BuildMeshObject($"Wall_{cx}_{cy}", wallBuffers, parent);
            MeshCollider mc = go.AddComponent<MeshCollider>();
            mc.sharedMesh = go.GetComponent<MeshFilter>().sharedMesh;
            mc.convex = false;
            go.isStatic = true;
        }
    }

    static MeshBuffer GetOrCreateBuffer(Dictionary<Material, MeshBuffer> buffers, Material mat){
        if(!buffers.TryGetValue(mat, out MeshBuffer buf)){
            buf = new MeshBuffer();
            buffers[mat] = buf;
        }
        return buf;
    }

    static void AddFloorTopFace(MeshBuffer buf, Vector3 center, float yOffset, float uvScale){
        Vector3 c = center + new Vector3(0, yOffset, 0);
        Vector3 v0 = c + new Vector3(-0.5f, 0, -0.5f);
        Vector3 v1 = c + new Vector3( 0.5f, 0, -0.5f);
        Vector3 v2 = c + new Vector3( 0.5f, 0,  0.5f);
        Vector3 v3 = c + new Vector3(-0.5f, 0,  0.5f);

        int i = buf.verts.Count;
        buf.verts.Add(v0); buf.verts.Add(v1); buf.verts.Add(v2); buf.verts.Add(v3);
        buf.normals.Add(Vector3.up); buf.normals.Add(Vector3.up); buf.normals.Add(Vector3.up); buf.normals.Add(Vector3.up);

        buf.uvs.Add(new Vector2(v0.x, v0.z) * uvScale);
        buf.uvs.Add(new Vector2(v1.x, v1.z) * uvScale);
        buf.uvs.Add(new Vector2(v2.x, v2.z) * uvScale);
        buf.uvs.Add(new Vector2(v3.x, v3.z) * uvScale);

        buf.tris.Add(i + 0); buf.tris.Add(i + 2); buf.tris.Add(i + 1);
        buf.tris.Add(i + 0); buf.tris.Add(i + 3); buf.tris.Add(i + 2);
    }

    static void AddWallFaces(MeshBuffer buf, Vector3 center, float height, float uvScale){
        float topY = center.y + height;

        Vector3 t0 = new Vector3(center.x - 0.5f, topY, center.z - 0.5f);
        Vector3 t1 = new Vector3(center.x + 0.5f, topY, center.z - 0.5f);
        Vector3 t2 = new Vector3(center.x + 0.5f, topY, center.z + 0.5f);
        Vector3 t3 = new Vector3(center.x - 0.5f, topY, center.z + 0.5f);

        int i = buf.verts.Count;
        buf.verts.Add(t0); buf.verts.Add(t1); buf.verts.Add(t2); buf.verts.Add(t3);
        for(int k = 0; k < 4; k++) buf.normals.Add(Vector3.up);

        buf.uvs.Add(new Vector2(t0.x, t0.z) * uvScale);
        buf.uvs.Add(new Vector2(t1.x, t1.z) * uvScale);
        buf.uvs.Add(new Vector2(t2.x, t2.z) * uvScale);
        buf.uvs.Add(new Vector2(t3.x, t3.z) * uvScale);

        buf.tris.Add(i + 0); buf.tris.Add(i + 2); buf.tris.Add(i + 1);
        buf.tris.Add(i + 0); buf.tris.Add(i + 3); buf.tris.Add(i + 2);

        AddSideFace(buf, center, height, new Vector3( 1, 0, 0), new Vector3( 0.5f, 0, 0), uvScale);
        AddSideFace(buf, center, height, new Vector3(-1, 0, 0), new Vector3(-0.5f, 0, 0), uvScale);
        AddSideFace(buf, center, height, new Vector3( 0, 0, 1), new Vector3( 0, 0,  0.5f), uvScale);
        AddSideFace(buf, center, height, new Vector3( 0, 0,-1), new Vector3( 0, 0, -0.5f), uvScale);
    }

    static void AddSideFace(MeshBuffer buf, Vector3 center, float height, Vector3 normal, Vector3 offset, float uvScale){
        Vector3 right = new Vector3(normal.z, 0, -normal.x).normalized;
        Vector3 faceCenter = center + offset;

        Vector3 bottomLeft  = faceCenter - right * 0.5f;
        Vector3 bottomRight = faceCenter + right * 0.5f;
        Vector3 topRight    = faceCenter + right * 0.5f + Vector3.up * height;
        Vector3 topLeft     = faceCenter - right * 0.5f + Vector3.up * height;

        int i = buf.verts.Count;
        buf.verts.Add(bottomLeft);
        buf.verts.Add(bottomRight);
        buf.verts.Add(topRight);
        buf.verts.Add(topLeft);
        buf.normals.Add(normal); buf.normals.Add(normal); buf.normals.Add(normal); buf.normals.Add(normal);

        float uLeft = Vector3.Dot(bottomLeft, right) * uvScale;
        float uRight = Vector3.Dot(bottomRight, right) * uvScale;
        float vBottom = bottomLeft.y * uvScale;
        float vTop = topLeft.y * uvScale;

        buf.uvs.Add(new Vector2(uLeft, vBottom));
        buf.uvs.Add(new Vector2(uRight, vBottom));
        buf.uvs.Add(new Vector2(uRight, vTop));
        buf.uvs.Add(new Vector2(uLeft, vTop));

        buf.tris.Add(i + 0); buf.tris.Add(i + 1); buf.tris.Add(i + 2);
        buf.tris.Add(i + 0); buf.tris.Add(i + 2); buf.tris.Add(i + 3);
    }

    static GameObject BuildMeshObject(string name, Dictionary<Material, MeshBuffer> buffers, Transform parent){
        Mesh mesh = new Mesh();
        mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;

        List<Vector3> verts = new List<Vector3>();
        List<Vector3> normals = new List<Vector3>();
        List<Vector2> uvs = new List<Vector2>();
        List<Material> materials = new List<Material>();
        List<List<int>> submeshTris = new List<List<int>>();
        int vertOffset = 0;

        foreach(var kvp in buffers){
            MeshBuffer buf = kvp.Value;
            if(buf.verts.Count == 0) continue;

            materials.Add(kvp.Key);
            List<int> tris = new List<int>(buf.tris.Count);
            foreach(int t in buf.tris) tris.Add(t + vertOffset);

            verts.AddRange(buf.verts);
            normals.AddRange(buf.normals);
            uvs.AddRange(buf.uvs);
            submeshTris.Add(tris);

            vertOffset += buf.verts.Count;
        }

        if(materials.Count == 0) return null;

        mesh.SetVertices(verts);
        mesh.SetNormals(normals);
        mesh.SetUVs(0, uvs);
        mesh.subMeshCount = submeshTris.Count;
        for(int i = 0; i < submeshTris.Count; i++) mesh.SetTriangles(submeshTris[i], i);
        mesh.RecalculateBounds();

        GameObject go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.AddComponent<MeshFilter>().sharedMesh = mesh;
        MeshRenderer mr = go.AddComponent<MeshRenderer>();
        mr.sharedMaterials = materials.ToArray();
        mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        mr.renderingLayerMask = 2;

        return go;
    }

    class MeshBuffer {
        public List<Vector3> verts = new List<Vector3>();
        public List<Vector3> normals = new List<Vector3>();
        public List<Vector2> uvs = new List<Vector2>();
        public List<int> tris = new List<int>();
    }
}