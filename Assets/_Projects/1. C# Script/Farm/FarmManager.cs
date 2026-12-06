using UnityEngine;
using System.Collections.Generic;

public class FarmManager : MonoBehaviour
{
    public static FarmManager Instance { get; private set; }

    [Header("REFERENCES")]
    [SerializeField] private ItemDatabase itemDatabase;

    private readonly Dictionary<string, FarmTile> tiles = new Dictionary<string, FarmTile>();

    public ItemDatabase ItemDatabase => itemDatabase;

    void Awake(){
        if(Instance == null) Instance = this;
        else{
            Destroy(gameObject);
            return;
        }
    }

    public void Register(FarmTile tile){
        if(tile == null || string.IsNullOrEmpty(tile.TileId)) return;
        tiles[tile.TileId] = tile;
    }

    public void Unregister(FarmTile tile){
        if(tile == null || string.IsNullOrEmpty(tile.TileId)) return;
        if(tiles.TryGetValue(tile.TileId, out FarmTile existing) && existing == tile)
            tiles.Remove(tile.TileId);
    }

    public bool TryGetTile(string id, out FarmTile tile) => tiles.TryGetValue(id, out tile);

    public List<FarmTileSave> GetSaveData(){
        List<FarmTileSave> list = new List<FarmTileSave>(tiles.Count);
        foreach(FarmTile tile in tiles.Values) list.Add(tile.ToSave());
        return list;
    }

    public void LoadSaveData(List<FarmTileSave> save){
        if(save == null) return;
        foreach(FarmTileSave entry in save){
            if(entry == null) continue;
            if(TryGetTile(entry.tileId, out FarmTile tile))
                tile.FromSave(entry, itemDatabase);
        }
    }
}