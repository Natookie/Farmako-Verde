using UnityEngine;
using UnityEngine.Tilemaps;
using System.Collections.Generic;

public class FloorGenerator : MonoBehaviour
{
    public void Generate(
        FloorConfig config, 
        GameObject player, 
        Tilemap wallTilemap, 
        TileBase wallTile, 
        Tilemap floorTilemap, 
        TileBase floorTile,
        Vector2 worldOrigin){
        
        //1. Rooms
        RoomPlacer placer = new RoomPlacer();
        List<RoomInfo> rooms = placer.PlaceRooms(config);

        //2. Corridors
        CorridorBuilder builder = new CorridorBuilder();
        HashSet<Vector2Int> floorTiles = builder.BuildCorridors(rooms, config);
        HashSet<Vector2Int> corridorTiles = builder.corridorTiles;

        //3. Walls
        TilemapPainter painter = new TilemapPainter();
        HashSet<Vector2Int> wallTiles = painter.ComputeWallTiles(floorTiles, config.floorSize);

        //4. Biomes
        BiomeDistributor biomeDist = new BiomeDistributor();
        Dictionary<Vector2Int, BiomeData> tileBiomes = biomeDist.Distribute(floorTiles, wallTiles, config);

        //5. Paint floor + walls
        painter.Paint(wallTilemap, wallTile, floorTilemap, floorTile, floorTiles, tileBiomes, config.floorSize);

        //6. Special room outline pass
        PaintSpecialRooms(rooms, floorTilemap, wallTilemap, corridorTiles);

        //7. GridManager
        if(GridManager.Instance != null) 
            GridManager.Instance.SetWalkable(floorTiles, worldOrigin);
        else 
            Debug.LogWarning("GridManager not found!");

        //8. Player
        Vector2Int entrancePos = rooms[0].Center;
        player.transform.position = new Vector3(
            entrancePos.x + 0.5f + worldOrigin.x, 
            entrancePos.y + 0.5f + worldOrigin.y, 
            0f);

        //9. Minerals
        Transform mineralParent = new GameObject("Minerals").transform;
        mineralParent.SetParent(transform);
        new MineralSpawner().Spawn(config, floorTiles, wallTiles, rooms, entrancePos, mineralParent, worldOrigin, tileBiomes);

        //10. Enemies
        Transform enemyParent = new GameObject("Enemies").transform;
        enemyParent.SetParent(transform);
        new EnemySpawner().Spawn(config, rooms, floorTiles, entrancePos, enemyParent, worldOrigin, player);

        //11. Decor
        Transform decorParent = new GameObject("Decor").transform;
        decorParent.SetParent(transform);
        new DecorSpawner().Spawn(config, floorTiles, entrancePos, decorParent, worldOrigin, tileBiomes);

        //12. Populate special rooms
        Transform roomParent = new GameObject("SpecialRooms").transform;
        roomParent.SetParent(transform);
        PopulateSpecialRooms(rooms, roomParent, worldOrigin, enemyParent, player, floorTiles);
    }

    void PaintSpecialRooms(List<RoomInfo> rooms, Tilemap floorTilemap, Tilemap wallTilemap, HashSet<Vector2Int> corridorTiles){
        foreach(RoomInfo room in rooms){
            if(!room.IsSpecial) continue;

            RoomData data = room.specialRoom;
            RectInt b = room.bounds;

            for(int x = 0; x < b.width; x++){
                for(int y = 0; y < b.height; y++){
                    int tx = b.x + x;
                    int ty = b.y + y;
                    Vector3Int cell = new Vector3Int(tx, ty, 0);
                    Vector2Int tile = new Vector2Int(tx, ty);

                    bool isOutline = x == 0 || y == 0 || x == b.width - 1 || y == b.height - 1;

                    if(isOutline){
                        bool isOpening = corridorTiles != null && corridorTiles.Contains(tile);

                        if(isOpening){
                            if(data.doorwayTile != null){
                                floorTilemap.SetTile(cell, data.doorwayTile);
                                wallTilemap.SetTile(cell, null);
                            }
                            continue;
                        }

                        if(data.outlineTile != null){
                            wallTilemap.SetTile(cell, data.outlineTile);
                            floorTilemap.SetTile(cell, null);
                        }
                    }
                    else{
                        if(data.floorTile != null){
                            floorTilemap.SetTile(cell, data.floorTile);
                            wallTilemap.SetTile(cell, null);
                        }
                    }
                }
            }
        }
    }

    void PopulateSpecialRooms(
        List<RoomInfo> rooms, 
        Transform roomParent, 
        Vector2 worldOrigin,
        Transform enemyParent,
        GameObject player,
        HashSet<Vector2Int> floorTiles){
        
        foreach(RoomInfo room in rooms){
            if(!room.IsSpecial) continue;

            RoomData data = room.specialRoom;
            RectInt b = room.bounds;

            Transform container = new GameObject(data.roomName).transform;
            container.SetParent(roomParent);

            foreach(RoomObjectPlacement obj in data.interactables){
                if(obj.prefab == null) continue;
                if(obj.x < 0 || obj.x >= b.width) continue;
                if(obj.y < 0 || obj.y >= b.height) continue;

                int tx = b.x + obj.x;
                int ty = b.y + obj.y;

                if(!floorTiles.Contains(new Vector2Int(tx, ty))) continue;

                Vector3 worldPos = new Vector3(
                    tx + 0.5f + worldOrigin.x,
                    ty + 0.5f + worldOrigin.y,
                    0f);

                Instantiate(obj.prefab, worldPos, Quaternion.identity, container);
            }

            foreach(RoomEnemySpawn spawn in data.enemies){
                if(spawn.enemy == null) continue;

                for(int i = 0; i < spawn.count; i++){
                    int rx = Random.Range(1, b.width - 1);
                    int ry = Random.Range(1, b.height - 1);

                    int tx = b.x + rx;
                    int ty = b.y + ry;

                    if(!floorTiles.Contains(new Vector2Int(tx, ty))) continue;

                    Vector3 worldPos = new Vector3(
                        tx + 0.5f + worldOrigin.x,
                        ty + 0.5f + worldOrigin.y,
                        0f);

                    GameObject enemyObj = Instantiate(
                        GameAssets.Instance.enemyPrefab, worldPos, Quaternion.identity, enemyParent);
                    Enemy enemy = enemyObj.GetComponent<Enemy>();
                    if(enemy != null) enemy.Setup(spawn.enemy, 1f, player);
                }
            }
        }
    }
}