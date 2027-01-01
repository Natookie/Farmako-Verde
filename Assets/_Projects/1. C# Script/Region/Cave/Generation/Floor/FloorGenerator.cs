using UnityEngine;
using System.Collections.Generic;

public class FloorGenerator : MonoBehaviour
{   
    public void Generate(FloorConfig config, GameObject player, Vector3 worldOrigin){

        //1. Rooms
        RoomPlacer placer = new RoomPlacer();
        List<RoomInfo> rooms = placer.PlaceRooms(config);

        if(CaveRunStats.Instance != null) CaveRunStats.Instance.SetRooms(rooms.Count);

        //2. Corridors
        CorridorBuilder builder = new CorridorBuilder();
        HashSet<Vector2Int> floorTiles = builder.BuildCorridors(rooms, config);
        HashSet<Vector2Int> corridorTiles = builder.corridorTiles;

        //3. Walls
        HashSet<Vector2Int> wallTiles = ComputeWallTiles(floorTiles, config.floorSize);

        //4. Biomes
        BiomeDistributor biomeDist = new BiomeDistributor();
        Dictionary<Vector2Int, BiomeData> tileBiomes = biomeDist.Distribute(floorTiles, wallTiles, config);

        //5. Paint floor + walls + special room overrides
        Transform tilesParent = new GameObject("Tiles").transform;
        tilesParent.SetParent(transform);
        FloorMeshPainter painter = new FloorMeshPainter();
        painter.Paint(floorTiles, wallTiles, tileBiomes, config, rooms, corridorTiles, tilesParent, worldOrigin);

        //6. Floor collider (one big box; floor prefabs are visual-only)
        CreateFloorCollider(config, worldOrigin);

        //7. GridManager
        if(GridManager.Instance != null) GridManager.Instance.SetWalkable(floorTiles, worldOrigin);
        else Debug.LogWarning("GridManager not found!");

        //8. Player
        SpawnPlayer(player, rooms[0].Center, config, worldOrigin);
        if(VfxManager.Instance != null) VfxManager.Instance.PlayFloorTransition(player.transform.position);

        //9. Minerals
        Transform mineralParent = new GameObject("Minerals").transform;
        mineralParent.SetParent(transform);
        new MineralSpawner().Spawn(config, floorTiles, wallTiles, rooms, rooms[0].Center, mineralParent, worldOrigin, tileBiomes);

        //10. Enemies
        Transform enemyParent = new GameObject("Enemies").transform;
        enemyParent.SetParent(transform);
        new EnemySpawner().Spawn(config, rooms, floorTiles, rooms[0].Center, enemyParent, worldOrigin, player);

        //11. Decor
        Transform decorParent = new GameObject("Decor").transform;
        decorParent.SetParent(transform);
        new DecorSpawner().Spawn(config, floorTiles, rooms[0].Center, decorParent, worldOrigin, tileBiomes);

        //12. Decals
        Transform decalParent = new GameObject("Decals").transform;
        decalParent.SetParent(transform);
        new DecalSpawner().Spawn(config, floorTiles, wallTiles, rooms[0].Center, decalParent, worldOrigin, tileBiomes, painter.WallHeight);

        //13. Populate special rooms
        Transform roomParent = new GameObject("SpecialRooms").transform;
        roomParent.SetParent(transform);
        PopulateSpecialRooms(rooms, roomParent, worldOrigin, enemyParent, player, floorTiles);
    }

    void CreateFloorCollider(FloorConfig config, Vector3 worldOrigin){
        GameObject floorCollider = new GameObject("FloorCollider");
        floorCollider.isStatic = true;
        floorCollider.transform.SetParent(transform, false);

        floorCollider.transform.position = worldOrigin + new Vector3(
            config.floorSize.x * 0.5f,
            0f,
            config.floorSize.y * 0.5f);

        BoxCollider box = floorCollider.AddComponent<BoxCollider>();
        box.size = new Vector3(config.floorSize.x, config.floorHeight, config.floorSize.y);
    }

    void SpawnPlayer(GameObject player, Vector2Int tile, FloorConfig config, Vector3 worldOrigin){
        float spawnY = worldOrigin.y;

        CapsuleCollider capsule = player.GetComponent<CapsuleCollider>();
        if(capsule != null) spawnY += capsule.height * 0.5f + 0.05f;
        else spawnY += 1.05f;

        Vector3 spawnPos = GridManager.Instance.TileToWorld(tile);
        spawnPos.y = spawnY;
        player.transform.position = spawnPos;
    }

    HashSet<Vector2Int> ComputeWallTiles(HashSet<Vector2Int> floorTiles, Vector2Int floorSize){
        HashSet<Vector2Int> walls = new HashSet<Vector2Int>();
        for(int x = 0; x < floorSize.x; x++)
            for(int y = 0; y < floorSize.y; y++){
                Vector2Int pos = new Vector2Int(x, y);
                if(!floorTiles.Contains(pos)) walls.Add(pos);
            }
        return walls;
    }

    void PopulateSpecialRooms(
        List<RoomInfo> rooms,
        Transform roomParent,
        Vector3 worldOrigin,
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

                Vector2Int tile = new Vector2Int(b.x + obj.x, b.y + obj.y);

                if(!floorTiles.Contains(tile)) continue;

                Instantiate(obj.prefab, GridManager.Instance.TileToWorld(tile), Quaternion.identity, container);
            }

            foreach(RoomEnemySpawn spawn in data.enemies){
                if(spawn.enemy == null) continue;

                for(int i = 0; i < spawn.count; i++){
                    int rx = Random.Range(1, b.width - 1);
                    int ry = Random.Range(1, b.height - 1);

                    Vector2Int tile = new Vector2Int(b.x + rx, b.y + ry);

                    if(!floorTiles.Contains(tile)) continue;

                    GameObject enemyObj = Instantiate(
                        GameAssets.Instance.enemyPrefab,
                        GridManager.Instance.TileToWorld(tile),
                        Quaternion.identity,
                        enemyParent);

                    Enemy enemy = enemyObj.GetComponent<Enemy>();
                    if(enemy != null) enemy.Setup(spawn.enemy, 1f, player);
                }
            }
        }
    }
}