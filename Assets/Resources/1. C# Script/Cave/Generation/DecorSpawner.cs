using UnityEngine;
using System.Collections.Generic;

public class DecorSpawner
{
    public void Spawn(FloorConfig config, HashSet<Vector2Int> floorTiles, Vector2Int entrancePos, Transform parent, Vector2 worldOrigin){
        if(config.decorPrefabs == null || config.decorPrefabs.Count == 0) return;

        int decorCount = Random.Range(config.decorCountMin, config.decorCountMax);

        List<Vector2Int> availableTiles = new List<Vector2Int>();
        foreach(Vector2Int t in floorTiles)
            if(Vector2Int.Distance(t, entrancePos) > 3f) availableTiles.Add(t);

        for(int i = 0; i < decorCount; i++){
            if(availableTiles.Count == 0) break;

            Vector2Int tile = availableTiles[Random.Range(0, availableTiles.Count)];
            GameObject prefab = config.decorPrefabs[Random.Range(0, config.decorPrefabs.Count)];
            if(prefab == null) continue;

            Vector2 offset = new Vector2(Random.Range(-0.4f, 0.4f), Random.Range(-0.4f, 0.4f));
            Vector3 worldPos = new Vector3(
                tile.x + 0.5f + worldOrigin.x, 
                tile.y + 0.5f + worldOrigin.y, 
                0f) + (Vector3)offset;

            Object.Instantiate(prefab, worldPos, Quaternion.identity, parent);
            availableTiles.Remove(tile);
        }
    }
}