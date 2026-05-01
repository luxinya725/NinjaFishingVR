using System.Collections.Generic;
using UnityEngine;

public class Inventory : MonoBehaviour {
    
    public static Inventory storage;
    private Dictionary<string, int> fish = new ();
    private Dictionary<string, int> ingredients = new ();

    private void Awake() {
        if (storage != null && storage != this) {
            Destroy(gameObject);
        } 
        storage = this;
    }

    public void AddFish(string name) {
        if (!fish.ContainsKey(name))
        {
            fish[name] = 1;
        }
        else
        {
            fish[name]++;
        }
        Debug.Log($"[Inventory] {name} added to the inventory raw fish!");
        return;
    }

    public void RemoveFish(string name)
    {
        if (!fish.ContainsKey(name))
        {
            Debug.LogWarning($"[Inventory] No {name} has been caught yet. How could you slice it?");
        }
        else if (fish[name] == 0)
        {
            Debug.LogWarning($"[Inventory] You have zero {name} in the inventory (although registered prior). How could you slice it?");
        }
        else
        {
            fish[name]--;
        }
        Debug.Log($"[Inventory] {name} removed from the raw fish inventory!");

        return;
    }

    public void AddIngredient(string name)
    {
        if (!ingredients.ContainsKey(name))
        {
            ingredients[name] = 1;
        }
        else
        {
            ingredients[name]++;
        }
        Debug.Log($"[Inventory] {name} added to the inventory ingredients!");

        return;
    }

    public void RemoveIngredient(string name)
    {
        if (!ingredients.ContainsKey(name))
        {
            Debug.LogWarning($"[Inventory] No {name} has been caught yet. How could you slice it?");
        }
        else if (ingredients[name] == 0)
        {
            Debug.LogWarning($"[Inventory] You have zero {name} in the inventory (although registered prior). How could you slice it?");
        }
        else
        {
            ingredients[name]--;
        }
        Debug.Log($"[Inventory] {name} removed from the ingredients inventory!");

        return;
    }

    public int GetNumber(string name)
    {
        bool inFishDict = fish.ContainsKey(name);
        bool inIngredientsDict = ingredients.ContainsKey(name);

        if (!inFishDict && !inIngredientsDict)
        {
            Debug.LogWarning($"[Inventory] {name} has neither been caught nor sliced according to the inventory.");
            return 0;
        }
        else if (inFishDict)
        {
            return fish[name];
        } else
        {
            return ingredients[name];
        }
    }

}