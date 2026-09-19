using UnityEngine;
using UnityEngine.Tilemaps;
using System.Collections.Generic;

public class TilemapPainter
{
    public void Paint(Tilemap wallTilemap, TileBase wallTile, 
                      HashSet<Vector2Int> floorTiles, Vector2Int floorSize){
        
        wallTilemap.ClearAllTiles();

        for(int x = 0; x < floorSize.x; x++){
            for(int y = 0; y < floorSize.y; y++){
                Vector2Int pos = new Vector2Int(x, y);
                if(!floorTiles.Contains(pos))
                    wallTilemap.SetTile(new Vector3Int(x, y, 0), wallTile);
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