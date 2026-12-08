using System;
using System.Collections.Generic;
using System.Linq;
using Database;
using Mush;
using Object;
using Tool;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Player
{
    public class PlayerItem : MonoBehaviour
    {
        [SerializeField] private MushDatabase mushDatabase;
        [SerializeField] private ItemDatabase itemDatabase;
        [SerializeField] private GameObject lantern;
        [SerializeField] private GameObject defaultLantern;
        public Dictionary<MushId, int> OwnedMushes = new();
        public Dictionary<ItemId, int> OwnedItems = new();
        public Dictionary<MushId, int> StoredMushes { get; } = new();
        public Dictionary<ItemId, int> StoredItems { get; } = new();
        public int StoredGoldFragments { get; set; }
        public int WorkshopGoldFragments => goldFragments + (AtBase ? StoredGoldFragments : 0);
        public bool IsLanternOn => lantern.activeSelf;
        private static bool AtBase => SceneManager.GetActiveScene().name == DataManager.BaseScene;
        [UnityEngine.Serialization.FormerlySerializedAs("gold"), UnityEngine.Serialization.FormerlySerializedAs("metalFragments")]
        public int goldFragments;
        public int suitLevel = 0;
        public bool canGoHome;
        public bool hasLantern;
        public event Action OnMushChanged;
        public event Action OnItemChanged; 
        public event Action OnGoldFragmentsChanged;

        private void Start()
        {
            SceneManager.sceneLoaded += OnSceneLoaded;
            EnsureStarterItems();
        }

        public void EnsureStarterItems()
        {
            if (!HasItem(ItemId.PlanetInfo) && !StoredItems.ContainsKey(ItemId.PlanetInfo))
            {
                AddItem(ItemId.PlanetInfo);
            }

            if (!HasItem(ItemId.Lantern) && !StoredItems.ContainsKey(ItemId.Lantern))
            {
                AddItem(ItemId.Lantern);
            }
        }

        public void NotifyInventoryChanged()
        {
            OnMushChanged?.Invoke();
            OnItemChanged?.Invoke();
            OnGoldFragmentsChanged?.Invoke();
        }

        public void AddMush(MushId id)
        {
            if (!OwnedMushes.TryAdd(id, 1))
            {
                OwnedMushes[id]++;
            }
            OnMushChanged?.Invoke();
        }

        public void AddItem(ItemId id)
        {
            if (!OwnedItems.TryAdd(id, 1))
            {
                OwnedItems[id]++;
            }
            OnItemChanged?.Invoke();
        }

        public List<MushInfo> GetAllMushesInfo()
        {
            List<MushInfo> mushInfos = new();
            foreach (var id in OwnedMushes.Keys)
            {
                var info = mushDatabase.GetItemById(id);
                mushInfos.Add(info);
            }
            return mushInfos;
        }

        public List<ItemInfo> GetAllItemInfos()
        {
            List<ItemInfo> itemInfos = new();
            foreach (var id in OwnedItems.Keys)
            {
                var info = itemDatabase.GetItemById(id);
                itemInfos.Add(info);
            }
            return itemInfos;
        }

        public Dictionary<MushId, int> GetWorkshopMushes()
        {
            Dictionary<MushId, int> stock = new(OwnedMushes);
            if (AtBase)
            {
                foreach (var entry in StoredMushes)
                {
                    stock[entry.Key] = stock.GetValueOrDefault(entry.Key) + entry.Value;
                }
            }

            return stock;
        }

        public bool HasWorkshopMush(MushId id, int amount)
        {
            int stored = AtBase ? StoredMushes.GetValueOrDefault(id) : 0;
            return OwnedMushes.GetValueOrDefault(id) + stored >= amount;
        }

        public string GetMushName(MushId id)
        {
            return mushDatabase.GetItemById(id)?.mushName ?? id.ToString();
        }

        public string GetItemName(ItemId id)
        {
            return itemDatabase.GetItemById(id)?.itemName ?? id.ToString();
        }

        public void StoreMaterials()
        {
            foreach (var entry in OwnedMushes)
            {
                if (entry.Value > 0)
                {
                    StoredMushes[entry.Key] = StoredMushes.GetValueOrDefault(entry.Key) + entry.Value;
                }
            }

            OwnedMushes.Clear();
            StoredGoldFragments += goldFragments;
            goldFragments = 0;
            NotifyInventoryChanged();
        }

        public void TransferMush(MushId id, bool toStorage)
        {
            TransferOne(toStorage ? OwnedMushes : StoredMushes, toStorage ? StoredMushes : OwnedMushes, id);
            OnMushChanged?.Invoke();
        }

        public void TransferItem(ItemId id, bool toStorage)
        {
            TransferOne(toStorage ? OwnedItems : StoredItems, toStorage ? StoredItems : OwnedItems, id);
            if (toStorage && id == ItemId.Lantern && !HasItem(id))
            {
                SetLanternActive(false);
            }

            OnItemChanged?.Invoke();
        }

        public void TransferGold(bool toStorage)
        {
            if (toStorage && goldFragments > 0)
            {
                goldFragments--;
                StoredGoldFragments++;
            }
            else if (!toStorage && StoredGoldFragments > 0)
            {
                StoredGoldFragments--;
                goldFragments++;
            }

            OnGoldFragmentsChanged?.Invoke();
        }

        private static void TransferOne<T>(Dictionary<T, int> source, Dictionary<T, int> destination, T id)
        {
            if (source.GetValueOrDefault(id) > 0)
            {
                RemoveAmount(source, id, 1);
                destination[id] = destination.GetValueOrDefault(id) + 1;
            }
        }

        private static void RemoveAmount<T>(Dictionary<T, int> inventory, T id, int amount)
        {
            if (amount <= 0)
            {
                return;
            }

            int remaining = inventory.GetValueOrDefault(id) - amount;
            if (remaining > 0)
            {
                inventory[id] = remaining;
            }
            else
            {
                inventory.Remove(id);
            }
        }

        public bool HasItem(ItemId id)
        {
            return HasItem(id, 1);
        }

        public bool HasItem(ItemId id, int amount)
        {
            return OwnedItems.TryGetValue(id, out int owned) && owned >= amount;
        }

        public void UseWorkshopMush(MushId id, int amount)
        {
            if (!HasWorkshopMush(id, amount))
            {
                return;
            }

            int fromStorage = AtBase ? Mathf.Min(amount, StoredMushes.GetValueOrDefault(id)) : 0;
            RemoveAmount(StoredMushes, id, fromStorage);
            RemoveAmount(OwnedMushes, id, amount - fromStorage);
            OnMushChanged?.Invoke();
        }

        public bool TryConsumeItem(ItemId id)
        {
            if (!HasItem(id))
            {
                return false;
            }

            if (OwnedItems[id] == 1)
            {
                OwnedItems.Remove(id);
            }
            else
            {
                OwnedItems[id]--;
            }

            OnItemChanged?.Invoke();
            return true;
        }

        public bool TryDisassembleMush(MushId id)
        {
            var info = mushDatabase.GetItemById(id);
            if (info == null || !HasWorkshopMush(id, 1))
            {
                return false;
            }

            if (AtBase)
            {
                StoredGoldFragments += info.value;
            }
            else
            {
                AddGoldFragments(info.value);
            }

            UseWorkshopMush(id, 1);
            if (AtBase)
            {
                OnGoldFragmentsChanged?.Invoke();
            }
            return true;
        }

        public void AddGoldFragments(int amount)
        {
            goldFragments += amount;
            OnGoldFragmentsChanged?.Invoke();
        }

        public void UseWorkshopGold(int amount)
        {
            if (amount > WorkshopGoldFragments)
            {
                return;
            }

            int fromStorage = AtBase ? Mathf.Min(amount, StoredGoldFragments) : 0;
            StoredGoldFragments -= fromStorage;
            goldFragments -= amount - fromStorage;
            OnGoldFragmentsChanged?.Invoke();
        }

        private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            if (SceneDatabase.GetSceneType(scene.name) != SceneType.Underground)
            {
                lantern.SetActive(false);
            }
        }

        public void SetLanternActive(bool active)
        {
            lantern.SetActive(active);
        }

        public void UseDefaultLantern(bool on)
        {
            defaultLantern.SetActive(on);
        }
        
        private void OnDestroy()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
        }
    }
}
