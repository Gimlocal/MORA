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
            if (!HasItem(ItemId.PlanetInfo))
            {
                AddItem(ItemId.PlanetInfo);
            }

            if (!HasItem(ItemId.Lantern))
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

        public bool HasMush(MushId id)
        {
            return OwnedMushes.ContainsKey(id);
        }

        public bool HasMush(MushId id, int amount)
        {
            return OwnedMushes.ContainsKey(id) && OwnedMushes[id] >= amount;
        }

        public bool HasItem(ItemId id)
        {
            return HasItem(id, 1);
        }

        public bool HasItem(ItemId id, int amount)
        {
            return OwnedItems.TryGetValue(id, out int owned) && owned >= amount;
        }

        public void UseMush(MushId id, int amount = 1)
        {
            if (OwnedMushes.ContainsKey(id) && OwnedMushes[id] >= amount)
            {
                OwnedMushes[id] -= amount;
            }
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
            if (info == null || !HasMush(id, 1))
            {
                return false;
            }

            OwnedMushes[id]--;
            AddGoldFragments(info.value);
            OnMushChanged?.Invoke();
            return true;
        }

        public void AddGoldFragments(int amount)
        {
            goldFragments += amount;
            OnGoldFragmentsChanged?.Invoke();
        }

        public void UseGoldFragments(int amount)
        {
            goldFragments -= amount;
            OnGoldFragmentsChanged?.Invoke();
        }

        private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            if (SceneDatabase.GetSceneType(scene.name) != SceneType.Underground)
            {
                lantern.SetActive(false);
            }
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
