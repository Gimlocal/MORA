using System.Collections.Generic;
using Database;
using Tool;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace System
{
    public static class DataManager
    {
        private const string SaveKey = "PlayerData";
        public const string BaseScene = "MORA-0";

        public static void SaveData()
        {
            Player.Player player = Player.Player.Instance;
            Player.PlayerItem items = player.playerItem;
            Player.PlayerStat stat = player.playerStat;
            PlayerData data = new PlayerData
            {
                tools = new List<string>(),
                selectedTool = player.playerMining.toolName,
                gold = items.goldFragments,
                suitLevel = items.suitLevel,
                hasLantern = items.hasLantern,
                canGoHome = items.canGoHome,
                moveSpeed = stat.moveSpeed,
                axeSpeed = stat.axeSpeed,
                maxCorruption = stat.maxCorruption,
                power = stat.power,
                facing = player.playerMovement.Facing,
                lastMovementX = player.playerMovement.Facing.x < 0 ? -1f : 1f
            };

            if (SceneManager.GetActiveScene().name == BaseScene)
            {
                data.playerPosition = player.transform.position;
            }

            foreach (var item in items.OwnedMushes)
            {
                data.ownedItems.Add(new ItemData { itemId = item.Key.ToString(), amount = item.Value });
            }

            foreach (var item in items.OwnedItems)
            {
                data.inventory.Add(new ItemData { itemId = item.Key.ToString(), amount = item.Value });
            }

            foreach (Tools tool in player.playerMining.tools)
            {
                if (tool != null)
                {
                    data.tools.Add(tool.toolName.ToString());
                }
            }

            PlayerPrefs.SetString(SaveKey, JsonUtility.ToJson(data));
            PlayerPrefs.Save();
        }

        public static PlayerData LoadData()
        {
            PlayerData defaults = new PlayerData();
            PlayerData data;
            try
            {
                data = JsonUtility.FromJson<PlayerData>(PlayerPrefs.GetString(SaveKey));
            }
            catch (ArgumentException)
            {
                return defaults;
            }

            if (data == null)
            {
                return defaults;
            }

            if (data.sceneName != BaseScene)
            {
                data.sceneName = BaseScene;
                data.playerPosition = defaults.playerPosition;
            }

            return data;
        }

        public static void SetData(PlayerData data)
        {
            Player.Player player = Player.Player.Instance;
            Player.PlayerItem items = player.playerItem;
            Player.PlayerMining mining = player.playerMining;
            Player.PlayerStat stat = player.playerStat;

            RestoreInventory(data.ownedItems, items.OwnedMushes);
            RestoreInventory(data.inventory, items.OwnedItems);
            items.EnsureStarterItems();

            mining.StopMining();
            mining.tools.Clear();
            foreach (string toolName in data.tools ?? new List<string>())
            {
                Transform toolObject = player.transform.Find(toolName);
                if (toolObject != null && toolObject.TryGetComponent(out Tools tool) && !mining.tools.Contains(tool))
                {
                    mining.tools.Add(tool);
                }
            }

            if (!mining.tools.Exists(tool => tool.toolName == ToolName.Pickaxe))
            {
                mining.tools.Insert(0, player.transform.Find(nameof(ToolName.Pickaxe)).GetComponent<Tools>());
            }

            mining.toolName = mining.tools.Exists(tool => tool.toolName == data.selectedTool)
                ? data.selectedTool
                : ToolName.Pickaxe;

            items.goldFragments = data.gold;
            items.suitLevel = data.suitLevel;
            items.hasLantern = data.hasLantern;
            items.canGoHome = data.canGoHome;
            stat.moveSpeed = data.moveSpeed;
            stat.axeSpeed = data.axeSpeed;
            stat.maxCorruption = data.maxCorruption;
            stat.power = data.power;
            stat.Cleanse();

            Vector2Int facing = data.facing;
            if (Mathf.Abs(facing.x) + Mathf.Abs(facing.y) != 1)
            {
                facing = data.lastMovementX < 0 ? Vector2Int.left : Vector2Int.right;
            }

            player.transform.position = data.playerPosition;
            player.playerMovement.SetFacing(facing);
            items.NotifyInventoryChanged();
            mining.NotifyToolsChanged();
        }

        private static void RestoreInventory<T>(List<ItemData> savedItems, Dictionary<T, int> inventory)
            where T : struct, Enum
        {
            inventory.Clear();
            if (savedItems == null)
            {
                return;
            }

            foreach (ItemData item in savedItems)
            {
                if (item != null && item.amount > 0 && Enum.TryParse(item.itemId, out T id)
                    && Enum.IsDefined(typeof(T), id))
                {
                    inventory[id] = item.amount;
                }
            }
        }
    }
}
