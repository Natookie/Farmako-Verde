using UnityEngine;
using System.Collections.Generic;

public class DecalSpawner
{
    public void Spawn(
        FloorConfig config,
        HashSet<Vector2Int> floorTiles,
        HashSet<Vector2Int> wallTiles,
        Vector2Int entrancePos,
        Transform parent,
        Vector3 worldOrigin,
        Dictionary<Vector2Int, BiomeData> tileBiomes,
        float wallHeight){

        SpawnFloorDecals(config, floorTiles, entrancePos, parent, worldOrigin, tileBiomes);
        SpawnWallTopDecals(config, wallTiles, entrancePos, parent, worldOrigin, tileBiomes, wallHeight);
    }

    void SpawnFloorDecals(
        FloorConfig config,
        HashSet<Vector2Int> floorTiles,
        Vector2Int entrancePos,
        Transform parent,
        Vector3 worldOrigin,
        Dictionary<Vector2Int, BiomeData> tileBiomes){

        if(config == null || floorTiles == null || floorTiles.Count == 0) return;

        int targetCount = Mathf.Max(config.minFloorDecals, floorTiles.Count / Mathf.Max(1, config.tilesPerDecal));
        if(targetCount <= 0) return;

        Dictionary<Vector2Int, List<Vector2Int>> cells = BucketIntoCells(floorTiles, config.cellSize, entrancePos);

        List<Vector2Int> cellKeys = new List<Vector2Int>(cells.Keys);

        for(int i = 0; i < targetCount; i++){
            if(cellKeys.Count == 0) break;

            int keyIndex = Random.Range(0, cellKeys.Count);
            Vector2Int cellKey = cellKeys[keyIndex];
            cellKeys.RemoveAt(keyIndex);

            List<Vector2Int> cellTiles = cells[cellKey];
            if(cellTiles == null || cellTiles.Count == 0) continue;

            Vector2Int tile = cellTiles[Random.Range(0, cellTiles.Count)];
            GameObject prefab = PickDecalForTile(config, tileBiomes, tile, false);
            if(prefab == null) continue;

            Vector3 worldPos = new Vector3(
                tile.x + 0.5f + worldOrigin.x,
                worldOrigin.y,
                tile.y + 0.5f + worldOrigin.z);

            SpawnAt(prefab, worldPos, parent);
        }
    }

    void SpawnWallTopDecals(
        FloorConfig config,
        HashSet<Vector2Int> wallTiles,
        Vector2Int entrancePos,
        Transform parent,
        Vector3 worldOrigin,
        Dictionary<Vector2Int, BiomeData> tileBiomes,
        float wallHeight){

        if(config == null || wallTiles == null || wallTiles.Count == 0) return;
        if(config.wallTopDecalPrefabs == null || config.wallTopDecalPrefabs.Count == 0) return;

        int targetCount = Mathf.Max(config.minWallTopDecals, wallTiles.Count / Mathf.Max(1, config.wallTilesPerDecal));
        if(targetCount <= 0) return;

        Dictionary<Vector2Int, List<Vector2Int>> cells = BucketIntoCells(wallTiles, config.cellSize, entrancePos);

        List<Vector2Int> cellKeys = new List<Vector2Int>(cells.Keys);

        for(int i = 0; i < targetCount; i++){
            if(cellKeys.Count == 0) break;

            int keyIndex = Random.Range(0, cellKeys.Count);
            Vector2Int cellKey = cellKeys[keyIndex];
            cellKeys.RemoveAt(keyIndex);

            List<Vector2Int> cellTiles = cells[cellKey];
            if(cellTiles == null || cellTiles.Count == 0) continue;

            Vector2Int tile = cellTiles[Random.Range(0, cellTiles.Count)];
            GameObject prefab = PickDecalForTile(config, tileBiomes, tile, true);
            if(prefab == null) continue;

            Vector3 worldPos = new Vector3(
                tile.x + 0.5f + worldOrigin.x,
                worldOrigin.y + wallHeight,
                tile.y + 0.5f + worldOrigin.z);

            SpawnAt(prefab, worldPos, parent);
        }
    }

    Dictionary<Vector2Int, List<Vector2Int>> BucketIntoCells(
        HashSet<Vector2Int> tiles,
        int cellSize,
        Vector2Int entrancePos){

        int cs = Mathf.Max(1, cellSize);
        Dictionary<Vector2Int, List<Vector2Int>> cells = new Dictionary<Vector2Int, List<Vector2Int>>();

        foreach(Vector2Int t in tiles){
            if(Vector2Int.Distance(t, entrancePos) <= 3f) continue;

            Vector2Int key = new Vector2Int(
                Mathf.FloorToInt((float)t.x / cs),
                Mathf.FloorToInt((float)t.y / cs));

            if(!cells.TryGetValue(key, out List<Vector2Int> list)){
                list = new List<Vector2Int>();
                cells[key] = list;
            }
            list.Add(t);
        }

        return cells;
    }

    void SpawnAt(GameObject prefab, Vector3 worldPos, Transform parent){
        GameObject obj = Object.Instantiate(prefab, worldPos, prefab.transform.rotation, parent);
        obj.transform.Rotate(0f, Random.Range(0f, 360f), 0f, Space.World);

        float scale = Random.Range(0.8f, 1.2f);
        obj.transform.localScale = Vector3.one * scale;
    }

    GameObject PickDecalForTile(FloorConfig config, Dictionary<Vector2Int, BiomeData> tileBiomes, Vector2Int tile, bool wallTop){
        if(tileBiomes != null
           && tileBiomes.TryGetValue(tile, out BiomeData biome)
           && biome != null){
            List<GameObject> biomeList = wallTop ? biome.wallTopDecalPrefabs : biome.decalPrefabs;
            if(biomeList != null && biomeList.Count > 0)
                return biomeList[Random.Range(0, biomeList.Count)];
        }

        List<GameObject> configList = wallTop ? config.wallTopDecalPrefabs : config.decalPrefabs;
        if(configList == null || configList.Count == 0) return null;
        return configList[Random.Range(0, configList.Count)];
    }
}