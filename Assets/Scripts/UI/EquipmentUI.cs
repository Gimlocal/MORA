using System;
using System.Collections.Generic;
using Database;
using Mush;
using Object;
using Sound;
using TMPro;
using Tool;
using UnityEngine;
using UnityEngine.UI;

namespace UI
{
    public class EquipmentUI : InventoryUI
    {
        public GameObject itemButtonPrefab;
        public Transform itemListParent;
        public Image itemImage;
        public TextMeshProUGUI itemNameText;
        public TextMeshProUGUI itemDescriptionText;

        private List<Tools> _ownedTools;
        private const int UIIndex = 2;
        private UIBase[] _uiBases;

        private void Start()
        {
            _uiBases = GetComponentInParent<InventoryManager>().uIBases;
        }
        
        private void OnEnable()
        {
            Player.Player.Instance.playerMining.OnToolsChanged += RefreshInventory;
            RefreshInventory();
        }

        private void OnDisable()
        {
            Player.Player.Instance.playerMining.OnToolsChanged -= RefreshInventory;
        }
        
        private void RefreshInventory()
        {
            LoadItemsFromPlayer();
            DisplayItemList();
            UpdateItemInfoUI();
        }

        public void SelectEquippedTool()
        {
            var currentTool = Player.Player.Instance.playerMining.toolName;
            SelectedIndex = Mathf.Max(0, _ownedTools.FindIndex(tool => tool.toolName == currentTool));
            UpdateItemInfoUI();
        }

        protected override void Act()
        {
            if (Input.GetKeyDown(KeyCode.Space) && SelectedIndex >= 0 && SelectedIndex < _ownedTools.Count)
            {
                Player.Player.Instance.playerMining.toolName = _ownedTools[SelectedIndex].toolName;
                UpdateItemInfoUI();
                SoundManager.Instance.Play(AudioCategory.UI, "Success");
            }
        }

        protected override void ManageMoveSelection()
        {
            base.ManageMoveSelection();
            
            if (Input.GetKeyDown(KeyCode.LeftArrow))
            {
                int idx = Mod(UIIndex - 1, _uiBases.Length);
                GameManager.UIManager.RegisterUI(_uiBases[idx]);
                GameManager.UIManager.UnRegisterUI(this);
                _uiBases[idx].gameObject.SetActive(true);
                gameObject.SetActive(false);
            }
            else if (Input.GetKeyDown(KeyCode.RightArrow))
            {
                int idx = Mod(UIIndex + 1, _uiBases.Length);
                GameManager.UIManager.RegisterUI(_uiBases[idx]);
                GameManager.UIManager.UnRegisterUI(this);
                _uiBases[idx].gameObject.SetActive(true);
                gameObject.SetActive(false);
            }
        }

        private int Mod(int a, int b)
        {
            return  (a % b + b) % b;
        }

        private void LoadItemsFromPlayer()
        {
            _ownedTools = Player.Player.Instance.playerMining.tools;
        }

        private void DisplayItemList()
        {
            foreach (Transform child in itemListParent)
            {
                Destroy(child.gameObject);
            }
            
            ItemButtons.Clear();

            int index = 0;
            foreach (var tool in _ownedTools)
            {
                GameObject buttonObj = Instantiate(itemButtonPrefab, itemListParent);
                buttonObj.GetComponentInChildren<TextMeshProUGUI>().text = $"{tool.toolKName}";

                int capturedIndex = index; // 캡처한 인덱스
                buttonObj.GetComponent<Button>().onClick.AddListener(() =>
                {
                    SelectedIndex = capturedIndex;
                    HighlightSelectedItem();
                    UpdateItemInfoUI();
                });

                index++;
                ItemButtons.Add(buttonObj);
            }


            HighlightSelectedItem();
        }

        protected override void MoveSelection(int dir)
        {
            SelectedIndex += dir;
            SelectedIndex = Mathf.Clamp(SelectedIndex, 0, _ownedTools.Count - 1);
            HighlightSelectedItem();
            UpdateItemInfoUI();
        }

        private void UpdateItemInfoUI()
        {
            if (_ownedTools.Count == 0)
            {
                itemImage.sprite = null;
                itemImage.gameObject.SetActive(false);
                itemNameText.text = "";
                itemDescriptionText.text = "";
                return;
            }
            
            SelectedIndex = Mathf.Clamp(SelectedIndex, 0, _ownedTools.Count - 1);
            HighlightSelectedItem();

            var tool = _ownedTools[SelectedIndex];
            itemImage.gameObject.SetActive(true);
            itemImage.sprite = tool.GetComponent<SpriteRenderer>().sprite;
            itemNameText.text = tool.toolKName;
            var currentTool = Player.Player.Instance.playerMining.toolName;
            itemDescriptionText.text = tool.toolName == currentTool
                ? $"장착 중\n{tool.toolDescription}"
                : tool.toolDescription;
        }
    }
}
