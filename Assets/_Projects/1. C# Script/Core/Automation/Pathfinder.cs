using UnityEngine;
using System.Collections.Generic;

public class Pathfinder
{
    public List<Vector2Int> FindPath(Vector2Int start, Vector2Int goal, HashSet<Vector2Int> walkable){
        if(!walkable.Contains(start) || !walkable.Contains(goal)) return null;
        if(start == goal) return new List<Vector2Int> { start };

        Dictionary<Vector2Int, Vector2Int> cameFrom = new Dictionary<Vector2Int, Vector2Int>();
        Dictionary<Vector2Int, float> gScore = new Dictionary<Vector2Int, float> { [start] = 0f };
        Dictionary<Vector2Int, float> fScore = new Dictionary<Vector2Int, float> { [start] = Heuristic(start, goal) };

        HashSet<Vector2Int> openSet = new HashSet<Vector2Int> { start };
        HashSet<Vector2Int> closedSet = new HashSet<Vector2Int>();

        while(openSet.Count > 0){
            Vector2Int current = default;
            float lowestF = float.MaxValue;
            foreach(Vector2Int node in openSet){
                if(fScore.TryGetValue(node, out float f) && f < lowestF){
                    lowestF = f;
                    current = node;
                }
            }

            if(current == goal) return ReconstructPath(cameFrom, current);

            openSet.Remove(current);
            closedSet.Add(current);

            foreach(Vector2Int neighbor in GetNeighbors(current, walkable)){
                if(closedSet.Contains(neighbor)) continue;

                float tentativeG = gScore[current] + Vector2Int.Distance(current, neighbor);

                if(!gScore.ContainsKey(neighbor) || tentativeG < gScore[neighbor]){
                    cameFrom[neighbor] = current;
                    gScore[neighbor] = tentativeG;
                    fScore[neighbor] = tentativeG + Heuristic(neighbor, goal);
                    openSet.Add(neighbor);
                }
            }
        }

        return null;
    }

    IEnumerable<Vector2Int> GetNeighbors(Vector2Int pos, HashSet<Vector2Int> walkable){
        Vector2Int[] dirs = { Vector2Int.up, Vector2Int.down, Vector2Int.left, Vector2Int.right };
        foreach(Vector2Int d in dirs){
            Vector2Int next = pos + d;
            if(walkable.Contains(next)) yield return next;
        }
    }

    float Heuristic(Vector2Int a, Vector2Int b) => Mathf.Abs(a.x - b.x) + Mathf.Abs(a.y - b.y);

    List<Vector2Int> ReconstructPath(Dictionary<Vector2Int, Vector2Int> cameFrom, Vector2Int current){
        List<Vector2Int> path = new List<Vector2Int> { current };
        while(cameFrom.ContainsKey(current)){
            current = cameFrom[current];
            path.Add(current);
        }
        path.Reverse();
        return path;
    }
}