using System;
using UnityEngine;

namespace UI
{
    public class InventoryManager : MonoBehaviour
    {
        [SerializeField] private GameObject inventoryPanel;
        public UIBase[] uIBases;
        private EquipmentUI _equipment;
        private WarehouseUI _warehouse;

        private void Awake()
        {
            uIBases = inventoryPanel.GetComponentsInChildren<UIBase>(true);
            _equipment = inventoryPanel.GetComponentInChildren<EquipmentUI>(true);
        }

        private void Update()
        {
            var player = Player.Player.Instance;
            UIManager manager = GameManager.UIManager;
            if (player == null || player.playerStat.IsRewinding || manager.isOptionOpened
                || !Input.GetKeyDown(KeyCode.I))
            {
                return;
            }

            if (inventoryPanel.activeSelf)
            {
                foreach (UIBase tab in uIBases)
                {
                    if (tab.gameObject.activeSelf)
                    {
                        manager.UnRegisterUI(tab);
                    }
                }

                inventoryPanel.SetActive(false);
                if (manager.uIList.Count == 0)
                {
                    player.playerMovement.canMove = true;
                }

                return;
            }

            if (_warehouse != null && _warehouse.gameObject.activeSelf)
            {
                return;
            }

            foreach (UIBase tab in uIBases)
            {
                tab.gameObject.SetActive(tab == _equipment);
            }

            inventoryPanel.SetActive(true);
            _equipment.SelectEquippedTool();
            manager.RegisterUI(_equipment);
            player.playerMovement.canMove = false;
            player.playerMovement.StopPlayer();
        }

        public void ToggleWarehouse()
        {
            UIManager manager = GameManager.UIManager;
            if (_warehouse != null && _warehouse.gameObject.activeSelf && _warehouse.top)
            {
                manager.UnRegisterUI(_warehouse);
                _warehouse.CloseUI();
                if (manager.uIList.Count == 0)
                {
                    Player.Player.Instance.playerMovement.canMove = true;
                }

                return;
            }

            if (manager.uIList.Count > 0)
            {
                return;
            }

            if (_warehouse == null)
            {
                _warehouse = WarehouseUI.Create(transform, _equipment.itemNameText.font);
            }

            _warehouse.Open();
        }
    }
}
