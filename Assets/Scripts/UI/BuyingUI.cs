using System;
using System.Collections.Generic;
using System.Linq;
using Database;
using Object;
using Sound;
using TMPro;
using UnityEngine;
using UnityEngine.Serialization;
using UnityEngine.UI;

namespace UI
{
    public class BuyingUI : InventoryUI
    {
        [SerializeField] private ProductDatabase productDatabase;
        [SerializeField] private MushDatabase mushDatabase;
        
        [SerializeField] private GameObject itemButtonPrefab;
        [SerializeField] private Transform itemListParent;
        [SerializeField] private TextMeshProUGUI goldFragmentAmount;
        [SerializeField] private Image itemImage;
        [SerializeField] private TextMeshProUGUI itemNameText;
        [SerializeField] private TextMeshProUGUI itemDescriptionText;
        
        private ProductData[] _productData;
        private Player.PlayerItem _playerItem;
        private List<ProductID> _productIDs = new();

        private void Awake()
        {
            _productData = productDatabase.products;
            _playerItem = Player.Player.Instance.playerItem;
            DisplayItemList();
            UpdateItemInfoUI();
            UpdateMetalAmount();
        }

        private void OnEnable()
        {
            _playerItem.OnGoldFragmentsChanged += UpdateMetalAmount;
            DisplayItemList();
            UpdateItemInfoUI();
            UpdateMetalAmount();
        }

        private void OnDisable()
        {
            _playerItem.OnGoldFragmentsChanged -= UpdateMetalAmount;
        }
        
        private void UpdateMetalAmount()
        {
            goldFragmentAmount.text = $"×{_playerItem.WorkshopGoldFragments}";
        }

        protected override void Act()
        {
            if (!Input.GetKeyDown(KeyCode.Space) || SelectedIndex < 0 || SelectedIndex >= _productIDs.Count)
            {
                return;
            }

            ProductData product = productDatabase.GetProductById(_productIDs[SelectedIndex]);
            bool hasMaterials = product.ingredients.All(ingredient => _playerItem.HasWorkshopMush(ingredient.mushId, ingredient.amount));
            if (!hasMaterials || _playerItem.WorkshopGoldFragments < product.goldFragmentCost)
            {
                SoundManager.Instance.Play(AudioCategory.UI, "Fail");
                return;
            }

            _playerItem.UseWorkshopGold(product.goldFragmentCost);
            foreach (MushIngredient ingredient in product.ingredients)
            {
                _playerItem.UseWorkshopMush(ingredient.mushId, ingredient.amount);
            }

            productDatabase.GetEffect(product.productID);
            SoundManager.Instance.Play(AudioCategory.UI, "Success");
            DisplayItemList();
            UpdateItemInfoUI();
        }

        protected override void MoveSelection(int dir)
        {
            SelectedIndex += dir;
            SelectedIndex = Mathf.Clamp(SelectedIndex, 0, ItemButtons.Count - 1);
            UpdateItemInfoUI();
            HighlightSelectedItem();
        }

        private void DisplayItemList()
        {
            foreach (Transform child in itemListParent)
            {
                Destroy(child.gameObject);
            }
            
            ItemButtons.Clear();
            _productIDs.Clear();

            int index = 0;
            foreach (var info in _productData)
            {
                if (info.type == ProductType.Equipment &&
                    Player.Player.Instance.playerMining.tools.Any(t => t.name == info.productID.ToString()))
                {
                    continue;
                }

                if (info.type == ProductType.Item && info.productID != ProductID.DisposableCleanser &&
                    (_playerItem.OwnedItems.Any(item => item.Value > 0 && item.Key.ToString() == info.productID.ToString())
                        || (UnityEngine.SceneManagement.SceneManager.GetActiveScene().name == DataManager.BaseScene
                            && _playerItem.StoredItems.Any(item => item.Value > 0 && item.Key.ToString() == info.productID.ToString()))))
                {
                    continue;
                }

                _productIDs.Add(info.productID);
                GameObject buttonObj = Instantiate(itemButtonPrefab, itemListParent);
                buttonObj.GetComponentInChildren<TextMeshProUGUI>().text = info.name;
                
                int capturedIndex = index;
                buttonObj.GetComponent<Button>().onClick.AddListener(() =>
                {
                    SelectedIndex = capturedIndex;
                    HighlightSelectedItem();
                    UpdateItemInfoUI();
                });
                
                index++;
                ItemButtons.Add(buttonObj);
            }
            
            SelectedIndex = _productIDs.Count > 0 ? Math.Clamp(SelectedIndex, 0, _productIDs.Count - 1) : 0;
            HighlightSelectedItem();
        }
        
        private void UpdateItemInfoUI()
        {
            if (_productIDs.Count == 0)
            {
                itemImage.gameObject.SetActive(false);
                itemNameText.text = "";
                itemDescriptionText.text = "";
                return;
            }

            var itemData =  productDatabase.GetProductById(_productIDs[SelectedIndex]);
            
            itemImage.gameObject.SetActive(true);
            itemImage.sprite = itemData.sprite;
            itemNameText.text = "";
            itemDescriptionText.text = itemData.description;
            foreach (MushIngredient ingredient in itemData.ingredients)
            {
                string ingredientName = mushDatabase.GetItemById(ingredient.mushId).mushName;
                itemNameText.text += $"{ingredientName} x{ingredient.amount}\n";
            }

            itemNameText.text += $"금빛 조각 ×{itemData.goldFragmentCost}";
        }
    }
}
