using UnityEngine;
using System.Collections.Generic;

public class MineralSpawner
{
    public void Spawn(
        FloorConfig config, 
        HashSet<Vector2Int> floorTiles, 
        HashSet<Vector2Int> wallTiles, 
        List<RoomInfo> rooms,
        Vector2Int entrancePos, 
        Transform parent, 
        Vector2 worldOrigin,
        Dictionary<Vector2Int, BiomeData> tileBiomes){
        
        if(config.mineralTypes == null || config.mineralTypes.Count == 0){
            Debug.LogWarning("No mineral types configured!");
            return;
        }

        GameObject prefab = GameAssets.Instance != null ? GameAssets.Instance.mineralNodePrefab : null;
        if(prefab == null){
            Debug.LogWarning("No mineral node prefab assigned in GameAssets!");
            return;
        }

        // Blocked tiles: special rooms that block mineral spawns
        HashSet<Vector2Int> blockedTiles = new HashSet<Vector2Int>();
        if(rooms != null){
            foreach(RoomInfo room in rooms){
                if(!room.IsSpecial) continue;
                if(!room.specialRoom.blockMineralSpawns) continue;
                foreach(Vector2Int pos in room.bounds.allPositionsWithin)
                    blockedTiles.Add(pos);
            }
        }

        int veinCount = config.mineralVeinCount.Roll();

        List<Vector2Int> availableTiles = new List<Vector2Int>();
        foreach(Vector2Int t in floorTiles){
            if(Vector2Int.Distance(t, entrancePos) <= 5f) continue;
            if(blockedTiles.Contains(t)) continue;
            availableTiles.Add(t);
        }

        if(availableTiles.Count == 0) return;

        List<Vector2Int> hotspots = new List<Vector2Int>();
        int hotspotCount = Random.Range(2, 4);
        for(int i = 0; i < hotspotCount; i++){
            Vector2Int baseTile = availableTiles[Random.Range(0, availableTiles.Count)];
            Vector2Int offset = new Vector2Int(Random.Range(-5, 6), Random.Range(-5, 6));
            hotspots.Add(baseTile + offset);
        }

        int spawned = 0;
        int attempts = 0;
        while(spawned < veinCount && attempts < veinCount * 5){
            attempts++;

            Vector2Int start;
            bool isHotspotVein = Random.value < 0.8f;

            if(isHotspotVein){
                Vector2Int hotspot = hotspots[Random.Range(0, hotspots.Count)];
                List<Vector2Int> nearby = availableTiles.FindAll(t => Vector2Int.Distance(t, hotspot) < 8f);
                if(nearby.Count == 0) start = availableTiles[Random.Range(0, availableTiles.Count)];
                else start = nearby[Random.Range(0, nearby.Count)];
            }else start = availableTiles[Random.Range(0, availableTiles.Count)];

            MineralData mineral = PickMineralForTile(config, tileBiomes, start);
            if(mineral == null) continue;

            int veinSize = config.veinSize.Roll();
            HashSet<Vector2Int> vein = GrowVein(start, veinSize, floorTiles, blockedTiles);

            if(vein.Count == 0) continue;

            foreach(Vector2Int tile in vein){
                SpawnMineral(prefab, mineral, tile, parent, worldOrigin);
                availableTiles.Remove(tile);
            }
            spawned++;
        }
    }

    MineralData PickMineralForTile(FloorConfig config, Dictionary<Vector2Int, BiomeData> tileBiomes, Vector2Int tile){
        if(tileBiomes != null 
           && tileBiomes.TryGetValue(tile, out BiomeData biome) 
           && biome != null 
           && biome.overrideMinerals 
           && biome.mineralTypes != null 
           && biome.mineralTypes.Count > 0){
            return PickWeightedMineral(biome.mineralTypes);
        }
        return PickWeightedMineral(config.mineralTypes);
    }

    void SpawnMineral(GameObject prefab, MineralData mineral, Vector2Int tile, Transform parent, Vector2 worldOrigin){
        Vector2 offset = new Vector2(
            Random.Range(-0.3f, 0.3f),
            Random.Range(-0.3f, 0.3f));

        Vector3 worldPos = new Vector3(
            tile.x + 0.5f + worldOrigin.x, 
            tile.y + 0.5f + worldOrigin.y, 
            0f) + (Vector3)offset;

        GameObject mineralObj = Object.Instantiate(prefab, worldPos, Quaternion.identity, parent);
        MineralNode node = mineralObj.GetComponent<MineralNode>();
        if(node != null) node.Setup(mineral);
    }

    HashSet<Vector2Int> GrowVein(Vector2Int start, int size, HashSet<Vector2Int> floor, HashSet<Vector2Int> blocked){
        HashSet<Vector2Int> vein = new HashSet<Vector2Int>();
        if(blocked != null && blocked.Contains(start)) return vein;
        if(!floor.Contains(start)) return vein;

        vein.Add(start);
        List<Vector2Int> frontier = new List<Vector2Int> { start };

        Vector2Int[] dirs = { Vector2Int.up, Vector2Int.down, Vector2Int.left, Vector2Int.right };

        while(vein.Count < size && frontier.Count > 0){
            Vector2Int pick = frontier[Random.Range(0, frontier.Count)];
            frontier.Remove(pick);

            foreach(Vector2Int dir in dirs){
                Vector2Int next = pick + dir;
                if(vein.Contains(next)) continue;
                if(!floor.Contains(next)) continue;
                if(blocked != null && blocked.Contains(next)) continue;

                vein.Add(next);
                frontier.Add(next);
                if(vein.Count >= size) break;
            }
        }

        return vein;
    }

    MineralData PickWeightedMineral(List<WeightedMineral> list){
        int total = 0;
        foreach(WeightedMineral w in list) total += w.weight;
        if(total <= 0) return null;

        int roll = Random.Range(0, total);
        int cum = 0;
        foreach(WeightedMineral w in list){
            cum += w.weight;
            if(roll < cum) return w.mineral;
        }
        return list[list.Count - 1].mineral;
    }
}