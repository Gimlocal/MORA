using System;
using Database;
using DG.Tweening;
using Stage;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Serialization;

namespace UI
{
    public class MiniMapManager : MonoBehaviour
    {
        [SerializeField] private CanvasGroup miniMapCanvas;
        private bool _isActive;
        private Tween _tween;
        private const float FadeDuration = 0.2f;

        private void Awake()
        {
            miniMapCanvas.alpha = 0f;
            SceneManager.sceneLoaded += OnSceneLoaded;
        }

        private void Update()
        {
            if (Input.GetKeyDown(KeyCode.Tab) &&
                SceneDatabase.GetSceneType(SceneManager.GetActiveScene().name) == SceneType.Underground &&
                Player.Player.Instance != null && Player.Player.Instance.playerItem.HasItem(ItemId.Scanner))
            {
                _isActive = !_isActive;
                _tween?.Kill();
                _tween = miniMapCanvas.DOFade(_isActive ? 1f : 0f, FadeDuration).SetEase(Ease.OutCubic);
            }
        }

        private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            _tween?.Kill();
            _isActive = false;
            miniMapCanvas.alpha = 0f;
        }

        private void OnDestroy()
        {
            _tween?.Kill();
            SceneManager.sceneLoaded -= OnSceneLoaded;
        }
    }
}
