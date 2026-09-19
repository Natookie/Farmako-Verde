using UnityEngine;
using UnityEditor;
using System.IO;
using System.Collections.Generic;

public class EnemySorter
{
    private const string ENEMY_FOLDER = "Assets/Resources/3. Game Data/Cave Data/Cave Asset/Cave Enemies";

    private const string ENEMY_TAG = "Enemy";
    private const string ENEMY_LAYER = "Enemy";
    private const float COLLIDER_RADIUS = 0.4f;
    private const int SPRITE_SORTING_ORDER = 1;

    [MenuItem("Tools/Fix Enemy Prefabs")]
    public static void FixEnemyPrefabs(){
        string[] guids = AssetDatabase.FindAssets("t:Prefab", new[] { ENEMY_FOLDER });
        int fixedCount = 0;
        int skippedCount = 0;

        foreach(string guid in guids){
            string path = AssetDatabase.GUIDToAssetPath(guid);
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);

            if(prefab == null){
                skippedCount++;
                continue;
            }

            if(FixPrefab(prefab)){
                EditorUtility.SetDirty(prefab);
                fixedCount++;
                Debug.Log($"[EnemySorter] Fixed: {prefab.name}");
            }
        }

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        Debug.Log($"[EnemySorter] Done. Fixed: {fixedCount}, Skipped: {skippedCount}, Total: {guids.Length}");
    }

    static bool FixPrefab(GameObject prefab){
        bool changed = false;

        //Tag
        if(!string.IsNullOrEmpty(ENEMY_TAG) && prefab.tag != ENEMY_TAG){
            if(TagExists(ENEMY_TAG)){
                prefab.tag = ENEMY_TAG;
                changed = true;
            }
            else{
                Debug.LogWarning($"[EnemySorter] Tag '{ENEMY_TAG}' does not exist. Create it in Project Settings → Tags and Layers.");
            }
        }

        //Layer
        int layerIndex = LayerMask.NameToLayer(ENEMY_LAYER);
        if(layerIndex != -1 && prefab.layer != layerIndex){
            prefab.layer = layerIndex;
            changed = true;
        }
        else if(layerIndex == -1){
            Debug.LogWarning($"[EnemySorter] Layer '{ENEMY_LAYER}' does not exist. Create it in Project Settings → Tags and Layers.");
        }

        //Sprite Renderer
        SpriteRenderer sr = prefab.GetComponent<SpriteRenderer>();
        if(sr == null){
            sr = prefab.AddComponent<SpriteRenderer>();
            changed = true;
        }
        if(sr.sortingOrder < SPRITE_SORTING_ORDER){
            sr.sortingOrder = SPRITE_SORTING_ORDER;
            changed = true;
        }

        //Rigidbody
        Rigidbody2D rb = prefab.GetComponent<Rigidbody2D>();
        if(rb == null){
            rb = prefab.AddComponent<Rigidbody2D>();
            changed = true;
        }
        if(rb.bodyType != RigidbodyType2D.Dynamic){ rb.bodyType = RigidbodyType2D.Dynamic; changed = true; }
        if(rb.gravityScale != 0f){ rb.gravityScale = 0f; changed = true; }
        if(rb.constraints != (RigidbodyConstraints2D.FreezeRotation)){ 
            rb.constraints = RigidbodyConstraints2D.FreezeRotation; 
            changed = true; 
        }
        if(rb.collisionDetectionMode != CollisionDetectionMode2D.Continuous){ 
            rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous; 
            changed = true; 
        }
        if(rb.interpolation != RigidbodyInterpolation2D.Interpolate){ 
            rb.interpolation = RigidbodyInterpolation2D.Interpolate; 
            changed = true; 
        }

        //Collider
        CircleCollider2D col = prefab.GetComponent<CircleCollider2D>();
        if(col == null){
            col = prefab.AddComponent<CircleCollider2D>();
            changed = true;
        }
        if(!Mathf.Approximately(col.radius, COLLIDER_RADIUS)){
            col.radius = COLLIDER_RADIUS;
            changed = true;
        }
        if(col.isTrigger){
            col.isTrigger = false;
            changed = true;
        }

        Enemy enemy = prefab.GetComponent<Enemy>();
        if(enemy == null){
            prefab.AddComponent<Enemy>();
            changed = true;
        }

        return changed;
    }

    static bool TagExists(string tag){
        try{
            GameObject.FindWithTag(tag);
            return true;
        }
        catch {return false;}
    }
}