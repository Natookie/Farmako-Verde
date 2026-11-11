using UnityEngine;
using System.Collections.Generic;

public class CorridorBuilder
{
    // Tiles explicitly carved by corridors (not room bounds)
    public HashSet<Vector2Int> corridorTiles = new HashSet<Vector2Int>();

    public HashSet<Vector2Int> BuildCorridors(List<RoomInfo> rooms, FloorConfig config){
        int width = config.corridorWidth;
        HashSet<Vector2Int> floorTiles = new HashSet<Vector2Int>();
        corridorTiles.Clear();

        foreach(RoomInfo room in rooms)
            foreach(Vector2Int pos in room.bounds.allPositionsWithin)
                floorTiles.Add(pos);

        if(rooms.Count < 2) return floorTiles;

        List<Vector2Int> centers = new List<Vector2Int>();
        foreach(RoomInfo r in rooms)
            centers.Add(r.Center);

        List<(int, int)> edges = BuildMST(centers);

        foreach((int a, int b) in edges)
            CarveCorridor(floorTiles, centers[a], centers[b], width, true);

        int extra = config.extraCorridorEdges.Roll();
        for(int i = 0; i < extra; i++){
            int a = Random.Range(0, centers.Count);
            int b = Random.Range(0, centers.Count);
            if(a != b) CarveCorridor(floorTiles, centers[a], centers[b], width, true);
        }

        int deadEnds = config.deadEndCount.Roll();
        for(int i = 0; i < deadEnds; i++)
            CarveDeadEnd(floorTiles, centers[Random.Range(0, centers.Count)], width);

        int alcoves = config.alcoveCount.Roll();
        AddAlcoves(floorTiles, alcoves);

        HashSet<Vector2Int> protectedFloor = new HashSet<Vector2Int>();
        foreach(RoomInfo room in rooms){
            if(!room.IsSpecial) continue;
            foreach(Vector2Int pos in room.bounds.allPositionsWithin)
                protectedFloor.Add(pos);
        }

        HashSet<Vector2Int> shaped = ShapeCave(floorTiles, 2, protectedFloor);

        // After CA, remove protected tiles that were removed by CA... actually CA keeps protected
        // Now filter corridorTiles to only include tiles still in shaped
        corridorTiles.RemoveWhere(t => !shaped.Contains(t));

        shaped = KeepConnectedRegion(shaped, centers[0]);

        return shaped;
    }

    HashSet<Vector2Int> KeepConnectedRegion(HashSet<Vector2Int> floorTiles, Vector2Int start){
        if(!floorTiles.Contains(start)){
            Vector2Int nearest = start;
            float bestDist = float.MaxValue;
            foreach(Vector2Int t in floorTiles){
                float d = Vector2Int.Distance(t, start);
                if(d < bestDist){ bestDist = d; nearest = t; }
            }
            start = nearest;
        }

        HashSet<Vector2Int> reachable = new HashSet<Vector2Int> { start };
        Queue<Vector2Int> queue = new Queue<Vector2Int>();
        queue.Enqueue(start);

        Vector2Int[] dirs = { Vector2Int.up, Vector2Int.down, Vector2Int.left, Vector2Int.right };

        while(queue.Count > 0){
            Vector2Int curr = queue.Dequeue();
            foreach(Vector2Int d in dirs){
                Vector2Int next = curr + d;
                if(!floorTiles.Contains(next)) continue;
                if(reachable.Contains(next)) continue;
                reachable.Add(next);
                queue.Enqueue(next);
            }
        }

        return reachable;
    }

    #region CORRIDORS
    void CarveCorridor(HashSet<Vector2Int> floor, Vector2Int a, Vector2Int b, int width, bool funnel){
        Vector2Int current = a;
        float noiseOffset = Random.Range(0f, 1000f);

        int stepsFromStart = 0;
        int estimatedLength = Mathf.Abs(b.x - a.x) + Mathf.Abs(b.y - a.y);

        while(current != b){
            Vector2Int dir = Vector2Int.zero;

            if(current.x != b.x) dir.x = (int)Mathf.Sign(b.x - current.x);
            if(current.y != b.y) dir.y = (int)Mathf.Sign(b.y - current.y);

            float n = Mathf.PerlinNoise(
                current.x * 0.2f + noiseOffset, 
                current.y * 0.2f + noiseOffset);

            if(n > 0.7f){
                Vector2Int rnd = RandomDir();
                Vector2Int toTarget = b - current;
                if(rnd.x * toTarget.x + rnd.y * toTarget.y >= 0){
                    dir.x = rnd.x;
                    dir.y = rnd.y;
                }
            }

            current += dir;
            stepsFromStart++;

            float wNoise = Mathf.PerlinNoise(
                current.x * 0.1f + noiseOffset, 
                current.y * 0.1f + noiseOffset);

            int localWidth = Mathf.RoundToInt(Mathf.Lerp(Mathf.Max(1, width - 1), width + 1, wNoise));

            if(funnel){
                if(stepsFromStart < 3)
                    localWidth = Mathf.Max(localWidth, 2 + (3 - stepsFromStart));

                int stepsFromEnd = estimatedLength - stepsFromStart;
                if(stepsFromEnd >= 0 && stepsFromEnd < 3)
                    localWidth = Mathf.Max(localWidth, 2 + (3 - stepsFromEnd));
            }

            CarveArea(floor, current, Mathf.Max(1, localWidth));
        }
    }

    void CarveDeadEnd(HashSet<Vector2Int> floor, Vector2Int start, int width){
        Vector2Int current = start;
        Vector2Int dir = RandomDir();
        int length = Random.Range(4, 10);

        for(int i = 0; i < length; i++){
            current += dir;
            if(Random.value < 0.25f) dir = RandomDir();
            CarveArea(floor, current, Mathf.Max(1, width - 1));
        }

        CarveArea(floor, current, 2);
    }

    void CarveArea(HashSet<Vector2Int> floor, Vector2Int center, int width){
        int half = width / 2;
        for(int x = -half; x <= half; x++)
            for(int y = -half; y <= half; y++){
                Vector2Int tile = new Vector2Int(center.x + x, center.y + y);
                floor.Add(tile);
                corridorTiles.Add(tile);   // ← track carved tiles
            }
    }

    Vector2Int RandomDir(){
        int r = Random.Range(0, 8);
        switch(r){
            case 0: return new Vector2Int(1, 0);
            case 1: return new Vector2Int(-1, 0);
            case 2: return new Vector2Int(0, 1);
            case 3: return new Vector2Int(0, -1);
            case 4: return new Vector2Int(1, 1);
            case 5: return new Vector2Int(1, -1);
            case 6: return new Vector2Int(-1, 1);
            default: return new Vector2Int(-1, -1);
        }
    }
    #endregion

    #region ALCOVES
    void AddAlcoves(HashSet<Vector2Int> floor, int count){
        List<Vector2Int> floorList = new List<Vector2Int>(floor);

        for(int i = 0; i < count; i++){
            if(floorList.Count == 0) break;
            Vector2Int pick = floorList[Random.Range(0, floorList.Count)];
            Vector2Int dir = RandomDir();
            Vector2Int alcoveCenter = pick + dir * 2;
            CarveArea(floor, alcoveCenter, 2);
        }
    }
    #endregion

    #region CAVE SHAPING
    HashSet<Vector2Int> ShapeCave(HashSet<Vector2Int> floorTiles, int iterations, HashSet<Vector2Int> protectedFloor){
        HashSet<Vector2Int> current = new HashSet<Vector2Int>(floorTiles);
        for(int i = 0; i < iterations; i++)
            current = ApplyCAPass(current, protectedFloor);
        return current;
    }

    HashSet<Vector2Int> ApplyCAPass(HashSet<Vector2Int> floorTiles, HashSet<Vector2Int> protectedFloor){
        int minX = int.MaxValue, minY = int.MaxValue;
        int maxX = int.MinValue, maxY = int.MinValue;

        foreach(Vector2Int t in floorTiles){
            if(t.x < minX) minX = t.x;
            if(t.y < minY) minY = t.y;
            if(t.x > maxX) maxX = t.x;
            if(t.y > maxY) maxY = t.y;
        }

        HashSet<Vector2Int> next = new HashSet<Vector2Int>();

        for(int x = minX - 1; x <= maxX + 1; x++){
            for(int y = minY - 1; y <= maxY + 1; y++){
                Vector2Int pos = new Vector2Int(x, y);

                if(protectedFloor != null && protectedFloor.Contains(pos)){
                    next.Add(pos);
                    continue;
                }

                int neighbors = CountFloorNeighbors(pos, floorTiles);
                bool isFloor = floorTiles.Contains(pos);

                if(isFloor){
                    if(neighbors >= 4) next.Add(pos);
                }
                else{
                    if(neighbors >= 5) next.Add(pos);
                }
            }
        }

        return next;
    }

    int CountFloorNeighbors(Vector2Int pos, HashSet<Vector2Int> floorTiles){
        int count = 0;
        for(int dx = -1; dx <= 1; dx++)
            for(int dy = -1; dy <= 1; dy++){
                if(dx == 0 && dy == 0) continue;
                if(floorTiles.Contains(new Vector2Int(pos.x + dx, pos.y + dy))) count++;
            }
        return count;
    }
    #endregion

    #region MST
    List<(int, int)> BuildMST(List<Vector2Int> points){
        List<(int, int)> edges = new List<(int, int)>();
        HashSet<int> inTree = new HashSet<int> { 0 };

        while(inTree.Count < points.Count){
            float bestDist = float.MaxValue;
            (int from, int to) bestEdge = (-1, -1);

            foreach(int i in inTree){
                for(int j = 0; j < points.Count; j++){
                    if(inTree.Contains(j)) continue;
                    float dist = Vector2Int.Distance(points[i], points[j]);
                    if(dist < bestDist){
                        bestDist = dist;
                        bestEdge = (i, j);
                    }
                }
            }

            if(bestEdge.from == -1) break;
            edges.Add(bestEdge);
            inTree.Add(bestEdge.to);
        }

        return edges;
    }
    #endregion
}