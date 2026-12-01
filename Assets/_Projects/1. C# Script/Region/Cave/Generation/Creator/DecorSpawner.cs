using UnityEngine;
using System.Collections.Generic;

public class DecorSpawner
{
    public void Spawn(
        FloorConfig config,
        HashSet<Vector2Int> floorTiles,
        Vector2Int entrancePos,
        Transform parent,
        Vector3 worldOrigin,
        Dictionary<Vector2Int, BiomeData> tileBiomes){

        int decorCount = config.decorCount.Roll();

        List<Vector2Int> availableTiles = new List<Vector2Int>();
        foreach(Vector2Int t in floorTiles)
            if(Vector2Int.Distance(t, entrancePos) > 3f) availableTiles.Add(t);

        for(int i = 0; i < decorCount; i++){
            if(availableTiles.Count == 0) break;

            Vector2Int tile = availableTiles[Random.Range(0, availableTiles.Count)];
            GameObject prefab = PickDecorForTile(config, tileBiomes, tile);
            if(prefab == null) continue;

            Vector3 offset = new Vector3(
                Random.Range(-0.4f, 0.4f),
                0f,
                Random.Range(-0.4f, 0.4f));

            Vector3 worldPos = new Vector3(
                tile.x + 0.5f + worldOrigin.x,
                worldOrigin.y,
                tile.y + 0.5f + worldOrigin.z) + offset;

            Object.Instantiate(prefab, worldPos, Quaternion.identity, parent);
            availableTiles.Remove(tile);
        }
    }

    GameObject PickDecorForTile(FloorConfig config, Dictionary<Vector2Int, BiomeData> tileBiomes, Vector2Int tile){
        if(tileBiomes != null
           && tileBiomes.TryGetValue(tile, out BiomeData biome)
           && biome != null
           && biome.decorPrefabs != null
           && biome.decorPrefabs.Count > 0){
            return biome.decorPrefabs[Random.Range(0, biome.decorPrefabs.Count)];
        }

        if(config.decorPrefabs == null || config.decorPrefabs.Count == 0) return null;
        return config.decorPrefabs[Random.Range(0, config.decorPrefabs.Count)];
    }
}