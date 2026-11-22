using UnityEngine;
using System.Collections.Generic;

public class EnemySpawner
{
    public void Spawn(
        FloorConfig config, 
        List<RoomInfo> rooms, 
        HashSet<Vector2Int> floorTiles,
        Vector2Int entrancePos, 
        Transform parent, 
        Vector2 worldOrigin, 
        GameObject player){
        
        if(config.enemyTypes == null || config.enemyTypes.Count == 0){
            Debug.LogWarning("No enemy types configured!");
            return;
        }

        int enemyCount = config.enemyCount.Roll();

        List<Vector2Int> validTiles = new List<Vector2Int>();
        foreach(RoomInfo room in rooms){
            if(room.IsSpecial && room.specialRoom.blockRandomEnemySpawns) continue;
            foreach(Vector2Int pos in room.bounds.allPositionsWithin){
                if(!floorTiles.Contains(pos)) continue;   // ← KEY: skip non-floor tiles
                if(Vector2Int.Distance(pos, entrancePos) > config.safeZoneRadius)
                    validTiles.Add(pos);
            }
        }

        if(validTiles.Count == 0) return;

        float maxDist = 1f;
        foreach(Vector2Int t in validTiles){
            float d = Vector2Int.Distance(t, entrancePos);
            if(d > maxDist) maxDist = d;
        }

        for(int i = 0; i < enemyCount; i++){
            if(validTiles.Count == 0) break;

            Vector2Int tile = validTiles[Random.Range(0, validTiles.Count)];
            float distFactor = Mathf.InverseLerp(0f, maxDist, Vector2Int.Distance(tile, entrancePos));

            EnemyData enemyData = PickWeightedEnemy(config.enemyTypes, distFactor);
            if(enemyData == null) continue;

            Vector3 worldPos = new Vector3(
                tile.x + 0.5f + worldOrigin.x, 
                tile.y + 0.5f + worldOrigin.y, 
                0f);
            
            GameObject enemyObj = Object.Instantiate(
                GameAssets.Instance.enemyPrefab, worldPos, Quaternion.identity, parent);

            Enemy enemy = enemyObj.GetComponent<Enemy>();
            if(enemy != null) enemy.Setup(enemyData, config.difficultyMultiplier, player);

            validTiles.RemoveAll(t => Vector2Int.Distance(t, tile) < 3f);
        }
    }

    EnemyData PickWeightedEnemy(List<WeightedEnemy> list, float depthFactor){
        int total = 0;
        int[] effectiveWeights = new int[list.Count];

        for(int i = 0; i < list.Count; i++){
            float bias = Mathf.Lerp(1f, 1f + (list.Count * 2f), depthFactor);
            float inv = 1f / Mathf.Max(0.1f, list[i].weight);
            effectiveWeights[i] = Mathf.Max(1, Mathf.RoundToInt(inv * bias * 10f));
            total += effectiveWeights[i];
        }

        if(total <= 0) return null;

        int roll = Random.Range(0, total);
        int cum = 0;
        for(int i = 0; i < list.Count; i++){
            cum += effectiveWeights[i];
            if(roll < cum) return list[i].enemy;
        }
        return list[list.Count - 1].enemy;
    }
}