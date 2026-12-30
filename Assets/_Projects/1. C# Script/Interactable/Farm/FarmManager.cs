using UnityEngine;
using System.Collections.Generic;

public class FarmManager : MonoBehaviour
{
    public static FarmManager Instance { get; private set; }

    [Header("REFERENCES")]
    [SerializeField] private ItemDatabase itemDatabase;

    private readonly Dictionary<string, FarmTile> tiles = new Dictionary<string, FarmTile>();

    public ItemDatabase ItemDatabase => itemDatabase;

    public event System.Action<FarmTile, CropData> OnPlanted;

    void Awake(){
        if(Instance == null) Instance = this;
        else{
            Destroy(gameObject);
            return;
        }
    }

    void OnEnable(){
        if(DaySystem.Instance != null) DaySystem.Instance.OnDayChanged += OnDayChanged;
    }
    void OnDisable(){
        if(DaySystem.Instance != null) DaySystem.Instance.OnDayChanged -= OnDayChanged;
    }
    void OnDayChanged(int day) => RevertTilledTiles();

    public void NotifyPlanted(FarmTile tile, CropData crop){
        if(tile == null || crop == null) return;
        OnPlanted?.Invoke(tile, crop);
    }

    public void Register(FarmTile tile){
        if(tile == null || string.IsNullOrEmpty(tile.TileId)) return;

        if(tiles.TryGetValue(tile.TileId, out FarmTile existing) && existing != tile)
            Debug.LogWarning($"FarmManager.Register: duplicate tileId '{tile.TileId}' — replacing '{existing.name}' with '{tile.name}'.");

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
        list.Sort((a, b) => string.CompareOrdinal(a.tileId, b.tileId));
        return list;
    }

    public void LoadSaveData(List<FarmTileSave> save){
        if(save == null){
            Debug.LogWarning("FarmManager.LoadSaveData: save is null.");
            return;
        }

        HashSet<string> savedIds = new HashSet<string>();

        foreach(FarmTileSave entry in save){
            if(entry == null) continue;
            if(string.IsNullOrEmpty(entry.tileId)) continue;

            savedIds.Add(entry.tileId);

            if(TryGetTile(entry.tileId, out FarmTile tile)) tile.FromSave(entry, itemDatabase);
        }

        int resetCount = 0;
        foreach(KeyValuePair<string, FarmTile> kvp in tiles){
            if(savedIds.Contains(kvp.Key)) continue;
            kvp.Value.FromSave(null, itemDatabase);
            resetCount++;
        }

        if(resetCount > 0) Debug.Log($"FarmManager.LoadSaveData: {resetCount} tiles not in save, reset to default.");
    }

    public void RevertTilledTiles(){
        foreach(FarmTile tile in tiles.Values){
            if(tile == null) continue;
            if(tile.state != FarmTileState.Tilled) continue;
            tile.ResetToDefault();
        }
    }
}