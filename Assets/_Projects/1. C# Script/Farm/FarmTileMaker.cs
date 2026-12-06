using UnityEngine;
using NaughtyAttributes;
using System.Collections.Generic;

public class FarmTileMaker : MonoBehaviour
{
    [Header("REFERENCES")]
    [SerializeField] private GameObject farmTilePrefab;
    [SerializeField] private Transform parentOverride;

    [Header("BOUNDS")]
    [SerializeField] private bool useExistingColliderBounds = false;
    [SerializeField] private BoxCollider boundsCollider;
    [HideIf("useExistingColliderBounds")] [SerializeField] private Vector3 boundingSize = new Vector3(10f, 0f, 10f);
    [HideIf("useExistingColliderBounds")] [SerializeField] private Vector3 boundingCenter = Vector3.zero;

    [Header("SETTINGS")]
    [SerializeField] private bool clearPrevious = true;

    [Header("SPACING")]
    [SerializeField] private bool overrideTileSize = false;
    [ShowIf("overrideTileSize")] [SerializeField] private float tileSizeOverride = 0f;
    [SerializeField] private float gapX = 0.1f;
    [SerializeField] private float gapZ = 0.1f;

    private Transform Parent => parentOverride != null ? parentOverride : transform;

    [Button]
    public void GenerateFarmTiles(){
        if(farmTilePrefab == null){
            Debug.LogWarning("FarmTileMaker: farmTilePrefab is not assigned.");
            return;
        }

        Vector3 size = boundingSize;
        Vector3 center = boundingCenter;

        if(useExistingColliderBounds){
            if(boundsCollider == null){
                Debug.LogWarning("FarmTileMaker: boundsCollider is not assigned.");
                return;
            }
            size = boundsCollider.size;
            center = boundsCollider.center;
        }

        float tileSize = overrideTileSize ? tileSizeOverride : GetPrefabTileSize();

        if(tileSize <= 0f){
            Debug.LogWarning("FarmTileMaker: could not determine tile size. Set tileSizeOverride manually.");
            return;
        }

        if(size.x <= 0f || size.z <= 0f){
            Debug.LogWarning("FarmTileMaker: bounding size X/Z must be greater than zero.");
            return;
        }

        int gridX = GetGridCount(size.x, tileSize, gapX);
        int gridZ = GetGridCount(size.z, tileSize, gapZ);

        if(gridX <= 0 || gridZ <= 0){
            Debug.LogWarning($"FarmTileMaker: gap too big — tiles would need to overlap. sizeX={size.x}, tileSize={tileSize}, gapX={gapX} → countX={gridX}; sizeZ={size.z}, tileSize={tileSize}, gapZ={gapZ} → countZ={gridZ}. Aborting.");
            return;
        }

        if(clearPrevious) ClearTiles();

        Transform parent = Parent;

        float stepX = gridX > 1 ? (size.x - tileSize) / (gridX - 1) : 0f;
        float stepZ = gridZ > 1 ? (size.z - tileSize) / (gridZ - 1) : 0f;

        float startX = center.x - (size.x * 0.5f) + (tileSize * 0.5f);
        float startZ = center.z - (size.z * 0.5f) + (tileSize * 0.5f);

        float baseY = center.y - (size.y * 0.5f);

        for(int x = 0; x < gridX; x++){
            for(int z = 0; z < gridZ; z++){
                Vector3 localPos = new Vector3(
                    startX + (x * stepX),
                    baseY,
                    startZ + (z * stepZ)
                );

                Vector3 worldPos = parent.position + parent.rotation * localPos;

                GameObject tile = Instantiate(farmTilePrefab, worldPos, parent.rotation, parent);
                tile.name = $"{farmTilePrefab.name}_{x}_{z}";

                FarmTile farmTile = tile.GetComponent<FarmTile>();
                if(farmTile == null) farmTile = tile.GetComponentInChildren<FarmTile>(true);
                if(farmTile != null) farmTile.SetTileId($"id_{x}_{z}");
            }
        }
    }

    [Button]
    public void ClearTiles(){
        Transform parent = Parent;
        List<GameObject> toDestroy = new List<GameObject>();

        for(int i = 0; i < parent.childCount; i++)
            toDestroy.Add(parent.GetChild(i).gameObject);

        foreach(GameObject go in toDestroy){
            if(go == null) continue;
            DestroyImmediate(go);
        }
    }

    int GetGridCount(float axisSize, float tileSize, float gap){
        if(axisSize < tileSize) return 0;

        float effectiveGap = Mathf.Max(0f, gap);
        return Mathf.FloorToInt((axisSize + effectiveGap) / (tileSize + effectiveGap));
    }

    float GetPrefabTileSize(){
        if(farmTilePrefab == null) return 0f;

        if(farmTilePrefab.TryGetComponent<BoxCollider>(out BoxCollider box))
            return Mathf.Max(box.size.x, box.size.z);

        BoxCollider childBox = farmTilePrefab.GetComponentInChildren<BoxCollider>(true);
        if(childBox != null)
            return Mathf.Max(childBox.size.x, childBox.size.z);

        if(farmTilePrefab.TryGetComponent<Renderer>(out Renderer rend))
            return Mathf.Max(rend.bounds.size.x, rend.bounds.size.z);

        Renderer childRend = farmTilePrefab.GetComponentInChildren<Renderer>(true);
        if(childRend != null)
            return Mathf.Max(childRend.bounds.size.x, childRend.bounds.size.z);

        return 0f;
    }

    void OnDrawGizmosSelected(){
        Vector3 size = boundingSize;
        Vector3 center = boundingCenter;

        if(useExistingColliderBounds && boundsCollider != null){
            size = boundsCollider.size;
            center = boundsCollider.center;
        }

        Vector3 worldCenter = transform.position + center;
        Vector3 bottomCenter = new Vector3(worldCenter.x, transform.position.y + center.y - (size.y * 0.5f), worldCenter.z);

        Gizmos.color = new Color(0f, 1f, 0f, 0.15f);
        Gizmos.DrawCube(worldCenter, size);

        Gizmos.color = Color.green;
        Gizmos.DrawWireCube(worldCenter, size);

        Gizmos.color = Color.yellow;
        Gizmos.DrawWireCube(bottomCenter, new Vector3(size.x, 0f, size.z));
    }
}