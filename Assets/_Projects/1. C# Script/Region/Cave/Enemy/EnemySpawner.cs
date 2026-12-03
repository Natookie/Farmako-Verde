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
        Vector3 worldOrigin,
        GameObject player){

        if(config.enemyTypes == null || config.enemyTypes.Count == 0){
            Debug.LogWarning("No enemy types configured!");
            return;
        }

        if(GameAssets.Instance == null || GameAssets.Instance.enemyPrefab == null){
            Debug.LogWarning("Enemy prefab is not assigned in GameAssets!");
            return;
        }

        int enemyCount = config.enemyCount.Roll();

        List<Vector2Int> validTiles = new List<Vector2Int>();
        foreach(RoomInfo room in rooms){
            if(room.IsSpecial && room.specialRoom.blockRandomEnemySpawns) continue;
            foreach(Vector2Int pos in room.bounds.allPositionsWithin){
                if(!floorTiles.Contains(pos)) continue;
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
            if(enemyData == null){
                Debug.LogWarning("PickWeightedEnemy returned null; check weights.");
                continue;
            }

            Vector3 worldPos;
            if(GridManager.Instance != null)
                worldPos = GridManager.Instance.TileToWorld(tile);
            else
                worldPos = new Vector3(tile.x + 0.5f + worldOrigin.x, worldOrigin.y, tile.y + 0.5f + worldOrigin.z);

            GameObject enemyObj = Object.Instantiate(GameAssets.Instance.enemyPrefab, worldPos, Quaternion.identity, parent);

            Enemy enemy = enemyObj.GetComponent<Enemy>();
            if(enemy != null) enemy.Setup(enemyData, config.difficultyMultiplier, player);

            validTiles.RemoveAll(t => Vector2Int.Distance(t, tile) < 3f);
        }
    }

    EnemyData PickWeightedEnemy(List<WeightedEnemy> list, float depthFactor){
        int total = 0;
        int[] effectiveWeights = new int[list.Count];

        for(int i = 0; i < list.Count; i++){
            float depthBias = Mathf.Lerp(0.25f, 1f + list.Count, depthFactor);
            effectiveWeights[i] = Mathf.Max(1, Mathf.RoundToInt(Mathf.Max(0.01f, list[i].weight) * depthBias * 10f));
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