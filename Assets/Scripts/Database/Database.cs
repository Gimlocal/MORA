using System.Collections.Generic;
using Tool;
using UnityEngine;

namespace Database
{
    [System.Serializable]
    public class PlayerData
    {
        public List<ItemData> ownedItems = new();
        public List<ItemData> inventory = new();
        public List<ItemData> storedMushes = new();
        public List<ItemData> storedItems = new();
        public int storedGold;
        public ToolName selectedTool;
        public List<string> tools = new List<string> {"Pickaxe"};
        public int gold = 0;
        public int suitLevel = 0;
        public bool canGoHome;
        public bool hasLantern;
        
        public bool lanternOn;
        public float corruption;
        public float moveSpeed = 3;
        public float axeSpeed = 0.25f;
        public float maxCorruption = 100;
        public float power = 1;

        public string sceneName = "MORA-0";
        public Vector3 playerPosition = new Vector3(-19.7f, 3.42f, 0);
        public float lastMovementX = 1;
        public Vector2Int facing;
    }

    [System.Serializable]
    public class ItemData
    {
        public string itemId;
        public int amount;
    }
}
