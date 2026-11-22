using UnityEngine;
using System.Collections.Generic;

public class GridManager : MonoBehaviour
{
    public static GridManager Instance { get; private set; }

    private HashSet<Vector2Int> walkableTiles = new HashSet<Vector2Int>();
    private Vector2 worldOrigin;

    void Awake(){
        if(Instance == null) Instance = this;
        else{ Destroy(gameObject); return; }
    }

    public void SetWalkable(HashSet<Vector2Int> tiles, Vector2 worldOrigin){
        walkableTiles = new HashSet<Vector2Int>(tiles);
        this.worldOrigin = worldOrigin;
    }

    public bool IsWalkable(Vector2Int tile) => walkableTiles.Contains(tile);

    public Vector2Int WorldToTile(Vector2 worldPos){
        return new Vector2Int(
            Mathf.FloorToInt(worldPos.x - worldOrigin.x),
            Mathf.FloorToInt(worldPos.y - worldOrigin.y));
    }

    public Vector2 TileToWorld(Vector2Int tile){
        return new Vector2(
            tile.x + 0.5f + worldOrigin.x,
            tile.y + 0.5f + worldOrigin.y);
    }

    public HashSet<Vector2Int> GetWalkable() => walkableTiles;
}