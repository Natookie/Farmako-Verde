using UnityEngine;
using System.Collections.Generic;

public class BiomeDistributor
{
    public Dictionary<Vector2Int, BiomeData> Distribute(
        HashSet<Vector2Int> floorTiles,
        HashSet<Vector2Int> wallTiles,
        FloorConfig config){
        
        Dictionary<Vector2Int, BiomeData> tileBiomes = new Dictionary<Vector2Int, BiomeData>();
        if(config.biomes == null || config.biomes.Count == 0) return tileBiomes;

        List<Vector2Int> floorList = new List<Vector2Int>(floorTiles);
        if(floorList.Count == 0) return tileBiomes;

        List<(Vector2Int pos, BiomeData biome)> seeds = new List<(Vector2Int, BiomeData)>();

        // 1. Guarantee each bi   ome gets at least one seed
        foreach(WeightedBiome wb in config.biomes){
            if(wb.biome == null) continue;
            Vector2Int pos = floorList[Random.Range(0, floorList.Count)];
            seeds.Add((pos, wb.biome));
        }

        if(seeds.Count == 0) return tileBiomes;

        // 2. Add extra seeds by weight
        int totalSeedCount = config.biomeSeedCount.Roll();
        int extraSeeds = totalSeedCount - seeds.Count;
        if(extraSeeds < 0) extraSeeds = 0;

        for(int i = 0; i < extraSeeds; i++){
            Vector2Int pos = floorList[Random.Range(0, floorList.Count)];
            BiomeData biome = PickWeightedBiome(config.biomes);
            if(biome != null) seeds.Add((pos, biome));
        }

        // 3. Assign each tile to nearest seed (with Perlin boundary jitter)
        float noiseOffsetX = Random.Range(0f, 1000f);
        float noiseOffsetY = Random.Range(0f, 1000f);
        const float noiseScale = 0.08f;
        const float boundaryJitter = 10f;

        HashSet<Vector2Int> all = new HashSet<Vector2Int>(floorTiles);
        all.UnionWith(wallTiles);

        foreach(Vector2Int tile in all){
            float noise = Mathf.PerlinNoise(
                tile.x * noiseScale + noiseOffsetX,
                tile.y * noiseScale + noiseOffsetY) - 0.5f;

            float bestDist = float.MaxValue;
            BiomeData best = null;

            foreach(var seed in seeds){
                float dist = Vector2Int.Distance(tile, seed.pos) + noise * boundaryJitter;
                if(dist < bestDist){ bestDist = dist; best = seed.biome; }
            }

            if(best != null) tileBiomes[tile] = best;
        }

        return tileBiomes;
    }

    BiomeData PickWeightedBiome(List<WeightedBiome> list){
        int total = 0;
        foreach(WeightedBiome b in list) total += b.weight;
        if(total <= 0) return null;

        int roll = Random.Range(0, total);
        int cum = 0;
        foreach(WeightedBiome b in list){
            cum += b.weight;
            if(roll < cum) return b.biome;
        }
        return list[list.Count - 1].biome;
    }
}