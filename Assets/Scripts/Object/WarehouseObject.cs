using System;
using UI;
using UnityEngine;

namespace Object
{
    public class WarehouseObject : InteractableObject
    {
        [SerializeField] private Canvas interactionPrompt;
        private InventoryManager _inventory;

        protected override void Start()
        {
            base.Start();
            _inventory = GameManager.Instance.GetComponent<InventoryManager>();
        }

        protected override void ManageUI()
        {
            UIManager manager = GameManager.UIManager;
            if (IsPlayerInRange && Input.GetKeyDown(KeyCode.Z) && !manager.isOptionOpened
                && !Player.playerStat.IsRewinding)
            {
                _inventory.ToggleWarehouse();
            }
        }

        protected override void OnTriggerEnter2D(Collider2D other)
        {
            base.OnTriggerEnter2D(other);
            if (other.CompareTag("Player"))
            {
                interactionPrompt.gameObject.SetActive(true);
            }
        }

        protected override void OnTriggerExit2D(Collider2D other)
        {
            base.OnTriggerExit2D(other);
            if (other.CompareTag("Player"))
            {
                interactionPrompt.gameObject.SetActive(false);
            }
        }

        private void OnDisable()
        {
            if (Player != null && IsPlayerInRange)
            {
                Player.playerMining.SetInteractionInRange(this, false);
                IsPlayerInRange = false;
                interactionPrompt.gameObject.SetActive(false);
            }
        }
    }
}
