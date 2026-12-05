using System;
using System.Collections.Generic;
using Tool;
using UnityEngine;

namespace Player
{
    public class PlayerMining : MonoBehaviour
    {
        public List<Tools> tools;
        public ToolName toolName;
        public bool canMine = true;

        private readonly HashSet<MonoBehaviour> _nearbyInteractions = new();
        private Tools _activeTool;
        public event Action OnToolsChanged;

        private void Update()
        {
            _nearbyInteractions.RemoveWhere(interaction => interaction == null || !interaction.isActiveAndEnabled);

            PlayerMovement movement = Player.Instance.playerMovement;
            if (!canMine || !movement.canMove || _nearbyInteractions.Count > 0 || GameManager.UIManager.uIList.Count > 0)
            {
                StopMining();
                return;
            }

            if (!Input.GetKeyDown(KeyCode.Z) || (_activeTool != null && _activeTool.gameObject.activeSelf))
            {
                return;
            }

            _activeTool = tools.Find(tool => tool != null && tool.toolName == toolName);
            if (_activeTool == null)
            {
                return;
            }

            movement.ReadMovementInput();
            _activeTool.gameObject.SetActive(true);
            _activeTool.Mining(movement.Facing);
        }

        public void SetInteractionInRange(MonoBehaviour interaction, bool inRange)
        {
            if (inRange)
            {
                _nearbyInteractions.Add(interaction);
                StopMining();
            }
            else
            {
                _nearbyInteractions.Remove(interaction);
            }
        }

        public void StopMining()
        {
            if (_activeTool != null)
            {
                _activeTool.gameObject.SetActive(false);
                _activeTool = null;
            }
        }

        public void AddTool(Tools tool)
        {
            tools.Add(tool);
            OnToolsChanged?.Invoke();
        }

        public void NotifyToolsChanged()
        {
            OnToolsChanged?.Invoke();
        }
    }
}
