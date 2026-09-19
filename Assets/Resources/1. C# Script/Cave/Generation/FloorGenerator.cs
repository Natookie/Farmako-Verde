using UnityEngine;
using UnityEngine.Tilemaps;
using System.Collections.Generic;

public class FloorGenerator : MonoBehaviour
{
    GameObject player;
    void Start() => player = GameObject.FindGameObjectWithTag("Player");

    public void Generate(FloorConfig config, GameObject player, Tilemap wallTilemap, TileBase wallTile, GameObject stairsPrefab, Vector2 worldOrigin){
        //1. Rooms
        RoomPlacer placer = new RoomPlacer();
        List<RectInt> rooms = placer.PlaceRooms(config);

        //2. Corridors
        CorridorBuilder builder = new CorridorBuilder();
        HashSet<Vector2Int> floorTiles = builder.BuildCorridors(rooms, config.corridorWidth);

        //2.5. Push walkable tiles to GridManager for pathfinding
        if(GridManager.Instance != null) GridManager.Instance.SetWalkable(floorTiles, worldOrigin);
        else Debug.LogWarning("GridManager not found! Enemies won't pathfind.");

        //3. Walls + paint
        TilemapPainter painter = new TilemapPainter();
        HashSet<Vector2Int> wallTiles = painter.ComputeWallTiles(floorTiles, config.floorSize);
        painter.Paint(wallTilemap, wallTile, floorTiles, config.floorSize);

        //4. Entrance + Stairs rooms
        int entranceIdx = 0;
        int stairsIdx = FindFarthestRoom(rooms, entranceIdx);
        Vector2Int entrancePos = GetRoomCenter(rooms[entranceIdx]);
        Vector2Int stairsPos = GetRoomCenter(rooms[stairsIdx]);

        //5. Player spawn (tile center + world origin)
        player.transform.position = new Vector3(
            entrancePos.x + 0.5f + worldOrigin.x, 
            entrancePos.y + 0.5f + worldOrigin.y, 
            0f);

        //6. Stairs
        if(stairsPrefab != null){
            Vector3 stairsWorld = new Vector3(
                stairsPos.x + 0.5f + worldOrigin.x, 
                stairsPos.y + 0.5f + worldOrigin.y, 
                0f);
            Instantiate(stairsPrefab, stairsWorld, Quaternion.identity, transform);
        }

        //7. Minerals
        Transform mineralParent = new GameObject("Minerals").transform;
        mineralParent.SetParent(transform);
        new MineralSpawner().Spawn(config, floorTiles, wallTiles, entrancePos, mineralParent, worldOrigin);

        //8. Enemies
        Transform enemyParent = new GameObject("Enemies").transform;
        enemyParent.SetParent(transform);
        new EnemySpawner().Spawn(config, rooms, entrancePos, enemyParent, worldOrigin, player);

        //9. Decor
        Transform decorParent = new GameObject("Decor").transform;
        decorParent.SetParent(transform);
        new DecorSpawner().Spawn(config, floorTiles, entrancePos, decorParent, worldOrigin);
    }

    int FindFarthestRoom(List<RectInt> rooms, int fromIdx){
        Vector2Int from = GetRoomCenter(rooms[fromIdx]);
        int best = 0;
        float bestDist = 0f;
        for(int i = 0; i < rooms.Count; i++){
            if(i == fromIdx) continue;
            float d = Vector2Int.Distance(from, GetRoomCenter(rooms[i]));
            if(d > bestDist){ bestDist = d; best = i; }
        }
        return best;
    }

    Vector2Int GetRoomCenter(RectInt room) => new Vector2Int(room.x + room.width / 2, room.y + room.height / 2);
}