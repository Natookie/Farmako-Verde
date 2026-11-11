using UnityEngine;
using UnityEngine.Tilemaps;
using System.Collections.Generic;

public class TilemapPainter
{
    public void Paint(
        Tilemap wallTilemap, TileBase fallbackWallTile,
        Tilemap floorTilemap, TileBase fallbackFloorTile,
        HashSet<Vector2Int> floorTiles,
        Dictionary<Vector2Int, BiomeData> tileBiomes,
        Vector2Int floorSize){
        
        wallTilemap.ClearAllTiles();
        floorTilemap.ClearAllTiles();

        for(int x = 0; x < floorSize.x; x++){
            for(int y = 0; y < floorSize.y; y++){
                Vector2Int pos = new Vector2Int(x, y);
                Vector3Int cell = new Vector3Int(x, y, 0);

                BiomeData biome = null;
                if(tileBiomes != null) tileBiomes.TryGetValue(pos, out biome);

                if(floorTiles.Contains(pos)){
                    TileBase tile = (biome != null && biome.floorTile != null) 
                        ? biome.floorTile : fallbackFloorTile;
                    floorTilemap.SetTile(cell, tile);
                }
                else{
                    TileBase tile = (biome != null && biome.wallTile != null) 
                        ? biome.wallTile : fallbackWallTile;
                    wallTilemap.SetTile(cell, tile);
                }
            }
        }
    }

    public HashSet<Vector2Int> ComputeWallTiles(HashSet<Vector2Int> floorTiles, Vector2Int floorSize){
        HashSet<Vector2Int> walls = new HashSet<Vector2Int>();
        for(int x = 0; x < floorSize.x; x++)
            for(int y = 0; y < floorSize.y; y++){
                Vector2Int pos = new Vector2Int(x, y);
                if(!floorTiles.Contains(pos)) walls.Add(pos);
            }
        return walls;
    }
}