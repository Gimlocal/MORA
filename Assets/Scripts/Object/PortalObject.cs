using System;
using Database;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Object
{
    public class PortalObject : MonoBehaviour
    {
        [SerializeField] private PortalID portalID;
        [SerializeField] private PortalDatabase portalDatabase;
        [SerializeField] private Canvas canvas;
        [SerializeField] private int portalRestriction;
        private PortalData _portalData;
        private bool _isPlayerInRange;

        private void Awake()
        {
            _portalData = portalDatabase.GetPortal(portalID);
        }

        private void Update()
        {
            if (_isPlayerInRange && Input.GetKeyDown(KeyCode.Z) && GameManager.UIManager.uIList.Count == 0
                                 && !GameManager.UIManager.isOptionOpened
                                 && !Player.Player.Instance.playerStat.IsRewinding
                                 && Player.Player.Instance.playerItem.suitLevel >= portalRestriction)
            {
                if (SceneManager.GetActiveScene().name == DataManager.BaseScene
                    && _portalData.targetScene != DataManager.BaseScene)
                {
                    DataManager.BeginExpedition();
                }

                SceneManager.sceneLoaded += OnSceneLoaded;
                SceneManager.LoadScene(_portalData.targetScene);
            }
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (other.CompareTag("Player"))
            {
                _isPlayerInRange = true;
                Player.Player.Instance.playerMining.SetInteractionInRange(this, true);
                canvas.gameObject.SetActive(true);
            }
        }

        private void OnTriggerExit2D(Collider2D other)
        {
            if (other.CompareTag("Player"))
            {
                _isPlayerInRange = false;
                Player.Player.Instance.playerMining.SetInteractionInRange(this, false);
                canvas.gameObject.SetActive(false);
            }
        }
        
        private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            Player.Player.Instance.playerMining.SetInteractionInRange(this, false);
            Player.Player.Instance.playerMovement.StopPlayer();
            Player.Player.Instance.transform.position = _portalData.targetPos;
            Player.Player.Instance.playerStat.CheckCorruptionState();

            if (scene.name == DataManager.BaseScene)
            {
                DataManager.CompleteExpedition();
            }

            SceneManager.sceneLoaded -= OnSceneLoaded;
        }
    }
}
