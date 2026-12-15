using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

[Serializable]
public class CraftingIngredient
{
    public string itemId;
    [Min(1)] public int amount = 1;
}

[Serializable]
public class CraftingRecipe
{
    public string recipeId;
    public string displayName;
    public List<CraftingIngredient> ingredients = new List<CraftingIngredient>();
    public string outputItemId;
    [Min(1)] public int outputAmount = 1;
}

/// <summary>
/// Inspector-configured crafting. Call Craft(recipeIndex) from a UI button.
/// </summary>
public class CraftingSystem : MonoBehaviour
{
    [Serializable] public class CraftResultEvent : UnityEvent<string> { }

    [SerializeField] private InventorySystem inventory;
    [SerializeField] private List<CraftingRecipe> recipes = new List<CraftingRecipe>();
    [SerializeField] private CraftResultEvent onCrafted;
    [SerializeField] private CraftResultEvent onCraftFailed;

    public int RecipeCount => recipes.Count;

    public void ConfigureDefaultRecipes()
    {
        if (recipes.Count > 0) return;
        recipes.Add(new CraftingRecipe { recipeId="bandage", displayName="Бинт", ingredients=new List<CraftingIngredient>{ new CraftingIngredient{itemId="cloth",amount=2} }, outputItemId="bandage", outputAmount=1 });
        recipes.Add(new CraftingRecipe { recipeId="medkit", displayName="Аптечка", ingredients=new List<CraftingIngredient>{ new CraftingIngredient{itemId="bandage",amount=2}, new CraftingIngredient{itemId="alcohol",amount=1} }, outputItemId="medkit", outputAmount=1 });
        recipes.Add(new CraftingRecipe { recipeId="ammo", displayName="Патроны (6)", ingredients=new List<CraftingIngredient>{ new CraftingIngredient{itemId="scrap",amount=3}, new CraftingIngredient{itemId="metal",amount=1} }, outputItemId="ammo", outputAmount=6 });
        recipes.Add(new CraftingRecipe { recipeId="club", displayName="Деревянная дубинка", ingredients=new List<CraftingIngredient>{ new CraftingIngredient{itemId="wood",amount=3}, new CraftingIngredient{itemId="scrap",amount=1} }, outputItemId="wooden_club", outputAmount=1 });
    }


    private void Awake()
    {
        if (inventory == null)
            inventory = GetComponent<InventorySystem>();
        if (inventory == null)
            inventory = FindObjectOfType<InventorySystem>();
    }

    public bool CanCraft(int recipeIndex)
    {
        CraftingRecipe recipe = GetRecipe(recipeIndex);
        if (recipe == null || inventory == null || string.IsNullOrWhiteSpace(recipe.outputItemId))
            return false;

        foreach (CraftingIngredient ingredient in recipe.ingredients)
        {
            if (ingredient == null || string.IsNullOrWhiteSpace(ingredient.itemId) ||
                ingredient.amount <= 0 || !inventory.HasItem(ingredient.itemId, ingredient.amount))
                return false;
        }

        return true;
    }

    public bool Craft(int recipeIndex)
    {
        CraftingRecipe recipe = GetRecipe(recipeIndex);
        if (!CanCraft(recipeIndex))
        {
            onCraftFailed?.Invoke(recipe != null ? recipe.displayName : "Unknown recipe");
            return false;
        }

        // Validate output capacity before consuming ingredients by simulating available space.
        if (!CanFitOutput(recipe.outputItemId, recipe.outputAmount))
        {
            onCraftFailed?.Invoke("Inventory full");
            return false;
        }

        foreach (CraftingIngredient ingredient in recipe.ingredients)
            inventory.RemoveItem(ingredient.itemId, ingredient.amount);

        bool added = inventory.AddItem(recipe.outputItemId, recipe.outputAmount);
        if (!added)
        {
            Debug.LogError("Crafting: output could not be added after capacity check. Check item definitions.", this);
            onCraftFailed?.Invoke("Could not add crafted item");
            return false;
        }

        onCrafted?.Invoke(recipe.displayName);
        return true;
    }

    public string GetRecipeName(int recipeIndex)
    {
        CraftingRecipe recipe = GetRecipe(recipeIndex);
        return recipe != null ? recipe.displayName : string.Empty;
    }

    private CraftingRecipe GetRecipe(int index)
    {
        return index >= 0 && index < recipes.Count ? recipes[index] : null;
    }

    private bool CanFitOutput(string itemId, int amount)
    {
        if (inventory == null || amount <= 0) return false;

        int maxStack = inventory.GetItemMaxStack(itemId);
        int freeCapacity = 0;

        for (int i = 0; i < inventory.SlotCount; i++)
        {
            InventorySlot slot = inventory.GetSlot(i);
            if (slot == null) continue;

            if (slot.itemId == itemId)
                freeCapacity += Mathf.Max(0, maxStack - slot.amount);
            else if (string.IsNullOrEmpty(slot.itemId))
                freeCapacity += maxStack;
        }

        return freeCapacity >= amount;
    }
}
