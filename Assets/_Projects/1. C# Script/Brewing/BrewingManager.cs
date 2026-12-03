using UnityEngine;
using NaughtyAttributes;

public class BrewingManager : MonoBehaviour
{
    public static BrewingManager Instance { get; private set; }

    [Header("SETTINGS")]
    [SerializeField, Range(0f, 1f)] private float minSpeedReductionPercent = 0.01f;
    [SerializeField, Range(0f, 1f)] private float maxSpeedReductionPercent = 0.05f;
    [SerializeField] private float minRemainingTime = 0.5f;

    [Header("QUICK DEBUG")]
    [ReadOnly] public bool isBrewing;
    [ReadOnly] public string currentRecipeName;
    [ReadOnly] public float remainingBrewingTime;
    [ReadOnly] public float baseBrewingDuration;
    [ReadOnly] public int successfulHits;
    [ReadOnly] public int missedHits;
    [ReadOnly] public float lastPurity;
    [ReadOnly] public float lastQuality;

    private ItemData currentRecipe;

    public float MinSpeedReductionPercent => minSpeedReductionPercent;
    public float MaxSpeedReductionPercent => maxSpeedReductionPercent;
    public float MinRemainingTime => minRemainingTime;
    public ItemData CurrentRecipe => currentRecipe;

    void Awake(){
        if(Instance == null) Instance = this;
        else{
            Destroy(gameObject);
            return;
        }
    }

    void Update(){
        if(!isBrewing) return;

        remainingBrewingTime -= Time.deltaTime;
        if(remainingBrewingTime <= 0f){
            remainingBrewingTime = 0f;
            CompleteBrewing();
        }
    }

    public bool CanBrew(ItemData recipe){
        if(recipe == null) return false;
        if(recipe.recipe == null || recipe.recipe.Count == 0) return false;
        if(isBrewing) return false;

        foreach(IngredientRequirement req in recipe.recipe){
            if(req.ingredient == null) return false;
            if(!InventoryManager.Instance.HasItem(req.ingredient.itemName, req.amount)) return false;
        }
        return true;
    }

    public bool StartBrewing(ItemData recipe){
        if(!CanBrew(recipe)) return false;

        foreach(IngredientRequirement req in recipe.recipe)
            InventoryManager.Instance.RemoveItem(req.ingredient.itemName, req.amount);

        currentRecipe = recipe;
        currentRecipeName = recipe.itemName;
        baseBrewingDuration = GetBaseDuration(recipe);
        remainingBrewingTime = baseBrewingDuration;
        successfulHits = 0;
        missedHits = 0;
        isBrewing = true;

        return true;
    }

    public void RegisterHit(){
        if(!isBrewing) return;

        successfulHits++;

        float percent = Random.Range(minSpeedReductionPercent, maxSpeedReductionPercent);
        float reduction = percent * remainingBrewingTime;
        remainingBrewingTime -= reduction;

        if(remainingBrewingTime < minRemainingTime)
            remainingBrewingTime = minRemainingTime;

        if(remainingBrewingTime <= 0f)
            CompleteBrewing();
    }

    public void RegisterMiss(){
        if(!isBrewing) return;
        missedHits++;
    }

    public float GetBaseDuration(ItemData recipe) => recipe != null ? recipe.brewingDuration : 30f;

    void CompleteBrewing(){
        isBrewing = false;

        lastPurity = 1f;
        lastQuality = CalculateQuality();

        if(currentRecipe != null) InventoryManager.Instance.AddItem(currentRecipe.itemName, 1);

        currentRecipe = null;
        currentRecipeName = "";
        remainingBrewingTime = 0f;
    }

    float CalculateQuality(){
        int total = successfulHits + missedHits;
        if(total == 0) return 0.5f;
        return (float)successfulHits / total;
    }

    public float GetProgress01(){
        if(baseBrewingDuration <= 0f) return 0f;
        return 1f - (remainingBrewingTime / baseBrewingDuration);
    }

    public void LoadFromSave(BrewingSaveData save){
        if(save == null || !save.isBrewing){
            isBrewing = false;
            return;
        }

        ItemData recipe = InventoryManager.Instance.GetItemData(save.recipeName);
        if(recipe == null){
            isBrewing = false;
            return;
        }

        currentRecipe = recipe;
        currentRecipeName = save.recipeName;
        remainingBrewingTime = save.remainingBrewingTime;
        baseBrewingDuration = save.baseBrewingDuration;
        successfulHits = save.successfulHits;
        missedHits = save.missedHits;
        isBrewing = true;
    }

    public BrewingSaveData GetSaveData(){
        BrewingSaveData s = new BrewingSaveData();
        s.isBrewing = isBrewing;
        s.recipeName = currentRecipeName;
        s.remainingBrewingTime = remainingBrewingTime;
        s.baseBrewingDuration = baseBrewingDuration;
        s.successfulHits = successfulHits;
        s.missedHits = missedHits;
        return s;
    }
}