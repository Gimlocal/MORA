using System;
using System.Collections.Generic;
using System.Linq;
using Database;
using Mush;
using Object;
using Sound;
using TMPro;
using UnityEngine;
using UnityEngine.Serialization;
using UnityEngine.UI;

namespace UI
{
    public class SellingUI : InventoryUI
    {
        [SerializeField] private MushDatabase mushDatabase;
        
        public GameObject itemButtonPrefab;
        public Transform itemListParent;
        public TextMeshProUGUI goldFragmentAmount;

        private Dictionary<MushId, int> _ownedItems;
        private List<MushId> _itemKeys = new();
        private void OnEnable()
        {
            Player.Player.Instance.playerItem.OnMushChanged += RefreshInventory;

            UpdateMetalAmount();
            LoadItemsFromPlayer();
            DisplayItemList();
        }

        private void OnDisable()
        {
            Player.Player.Instance.playerItem.OnMushChanged -= RefreshInventory;
        }
        
        private void RefreshInventory()
        {
            UpdateMetalAmount();
            LoadItemsFromPlayer();
            DisplayItemList();
        }

        protected override void Act()
        {
            if (Input.GetKeyDown(KeyCode.Space) && SelectedIndex >= 0 && SelectedIndex < _itemKeys.Count &&
                Player.Player.Instance.playerItem.TryDisassembleMush(_itemKeys[SelectedIndex]))
            {
                SoundManager.Instance.Play(AudioCategory.UI, "Success");
            }
        }

        private void UpdateMetalAmount()
        {
            goldFragmentAmount.text = $"×{Player.Player.Instance.playerItem.WorkshopGoldFragments}";
        }

        private void LoadItemsFromPlayer()
        {
            _ownedItems = Player.Player.Instance.playerItem.GetWorkshopMushes();
        }

        private void DisplayItemList()
        {
            foreach (Transform child in itemListParent)
            {
                Destroy(child.gameObject);
            }
            
            ItemButtons.Clear();
            _itemKeys.Clear();

            int index = 0;
            foreach (var id in _ownedItems.Keys)
            {
                if (_ownedItems[id] <= 0)
                {
                    continue;
                }

                _itemKeys.Add(id);
                GameObject buttonObj = Instantiate(itemButtonPrefab, itemListParent);
                MushInfo mushInfo = mushDatabase.GetItemById(id);
                buttonObj.GetComponentsInChildren<Image>().FirstOrDefault(img => img.gameObject != buttonObj)!.sprite = mushInfo.sprite;
                buttonObj.GetComponentInChildren<TextMeshProUGUI>().text = 
                    $"{mushInfo.mushName}  x{_ownedItems[id]}\n금빛 조각 +{mushInfo.value}";

                int capturedIndex = index;
                buttonObj.GetComponent<Button>().onClick.AddListener(() =>
                {
                    SelectedIndex = capturedIndex;
                    HighlightSelectedItem();
                });

                index++;
                ItemButtons.Add(buttonObj);
            }
            
            SelectedIndex = _itemKeys.Count > 0 ? Math.Clamp(SelectedIndex, 0, _itemKeys.Count - 1) : 0;
            HighlightSelectedItem();
        }

        protected override void MoveSelection(int dir)
        {
            SelectedIndex += dir;
            SelectedIndex = Mathf.Clamp(SelectedIndex, 0, _itemKeys.Count - 1);
            HighlightSelectedItem();
        }
    }
}
