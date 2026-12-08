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
        private static PlayerData _expeditionStart;
        public const string BaseScene = "MORA-0";

        private static void SaveData(PlayerData data)
        {
            PlayerPrefs.SetString(SaveKey, JsonUtility.ToJson(data));
            PlayerPrefs.Save();
        }

        public static void BeginExpedition()
        {
            _expeditionStart = CaptureData();
            var player = Player.Player.Instance;
            _expeditionStart.corruption = player.playerStat.corruption;
            _expeditionStart.lanternOn = player.playerItem.IsLanternOn;
            SaveData(_expeditionStart);
        }

        public static void CompleteExpedition()
        {
            if (_expeditionStart == null)
            {
                return;
            }

            SaveData(CaptureData());
            EndExpedition();
        }

        public static void EndExpedition()
        {
            _expeditionStart = null;
        }

        public static bool TryGetExpeditionStart(out PlayerData data)
        {
            data = _expeditionStart;
            return data != null;
        }

        private static PlayerData CaptureData()
        {
            Player.Player player = Player.Player.Instance;
            Player.PlayerItem items = player.playerItem;
            Player.PlayerStat stat = player.playerStat;
            PlayerData data = new PlayerData
            {
                tools = new List<string>(),
                selectedTool = player.playerMining.toolName,
                gold = items.goldFragments,
                storedGold = items.StoredGoldFragments,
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

            CaptureInventory(items.OwnedMushes, data.ownedItems);
            CaptureInventory(items.OwnedItems, data.inventory);
            CaptureInventory(items.StoredMushes, data.storedMushes);
            CaptureInventory(items.StoredItems, data.storedItems);

            foreach (Tools tool in player.playerMining.tools)
            {
                if (tool != null)
                {
                    data.tools.Add(tool.toolName.ToString());
                }
            }

            return data;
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

        public static void SetData(PlayerData data, bool rewinding = false)
        {
            Player.Player player = Player.Player.Instance;
            Player.PlayerItem items = player.playerItem;
            Player.PlayerMining mining = player.playerMining;
            Player.PlayerStat stat = player.playerStat;

            RestoreInventory(data.ownedItems, items.OwnedMushes);
            RestoreInventory(data.inventory, items.OwnedItems);
            RestoreInventory(data.storedMushes, items.StoredMushes);
            RestoreInventory(data.storedItems, items.StoredItems);
            items.StoredGoldFragments = Mathf.Max(0, data.storedGold);
            if (!rewinding)
            {
                items.EnsureStarterItems();
            }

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
            if (rewinding)
            {
                items.SetLanternActive(data.lanternOn);
            }
            items.canGoHome = data.canGoHome;
            stat.moveSpeed = data.moveSpeed;
            stat.axeSpeed = data.axeSpeed;
            stat.maxCorruption = data.maxCorruption;
            stat.power = data.power;
            stat.SetCorruption(rewinding ? data.corruption : 0f);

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

        private static void CaptureInventory<T>(Dictionary<T, int> inventory, List<ItemData> records)
            where T : struct, Enum
        {
            foreach (var item in inventory)
            {
                if (item.Value > 0)
                {
                    records.Add(new ItemData { itemId = item.Key.ToString(), amount = item.Value });
                }
            }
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
