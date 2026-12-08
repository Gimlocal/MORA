using System;
using System.Collections;
using Database;
using Settings.Shader;
using Sound;
using UI;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using DG.Tweening;
using UnityEngine.SceneManagement;

namespace Player
{
    public class PlayerStat : MonoBehaviour
    {
        private const float RewindDuration = 0.14f;

        [Header("Player Stat")]
        public float moveSpeed;
        public float moveAcceleration;
        public float axeSpeed;
        public float corruption;
        public float maxCorruption;
        public float power;
        public float MoveSpeed => _isPenaltyApplied ? moveSpeed * moveSpeedPenaltyRatio : moveSpeed;
        public float AxeSpeed => _isPenaltyApplied ? axeSpeed * axeSpeedPenaltyRatio : axeSpeed;

        [Header("Penalty Value")] 
        [SerializeField] private float moveSpeedPenaltyRatio;
        [SerializeField] private float axeSpeedPenaltyRatio;
        [SerializeField] private float firstPenaltyRatio;
        [SerializeField] private float secondPenaltyRatio;
        [SerializeField] private float firstVignetteIntensity;
        [SerializeField] private float secondVignetteIntensity;
        [SerializeField] private float chromaticAberrationIntensity;
        [SerializeField] private float postDistortionIntensity;
        public float deathCount;

        public event Action OnCorruptionChanged; 

        private Coroutine _deathCoroutine;
        private bool _isPenaltyApplied;
        private Volume _mainCameraVolume;
        private Vignette _vignette;
        private ChromaticAberration _chromaticAberration;
        private Bloom _bloom;
        private DepthOfField _depthOfField;
        private PostDistortion _postDistortion;
        private ColorAdjustments _colorAdjustments;
        
        private PlayerData _playerData;
        private bool _hasDeparture;

        public bool IsRewinding { get; private set; }

        [HideInInspector] public bool isInGasTrap;

        private void Start()
        {
            if (Camera.main != null && Camera.main.TryGetComponent(out _mainCameraVolume))
            {
                _mainCameraVolume.profile.TryGet(out _vignette);
                _mainCameraVolume.profile.TryGet(out _chromaticAberration);
                _mainCameraVolume.profile.TryGet(out _bloom);
                _bloom.intensity.value = 1f;
                _mainCameraVolume.profile.TryGet(out _depthOfField);
                _mainCameraVolume.profile.TryGet(out _postDistortion);
                _mainCameraVolume.profile.TryGet(out _colorAdjustments);
            }
        }

        public void Cleanse()
        {
            SetCorruption(0f);
        }

        public void Corrupt(float value)
        {
            SetCorruption(corruption + value);
        }

        public void SetCorruption(float value)
        {
            corruption = Mathf.Clamp(value, 0f, maxCorruption);
            OnCorruptionChanged?.Invoke();
            CheckCorruptionState();
        }

        public void IncreaseMaxCorruption(float value)
        {
            maxCorruption += value;
            OnCorruptionChanged?.Invoke();
            CheckCorruptionState();
        }

        public void IncreasePower(float value)
        {
            power += value;
        }

        public void CheckCorruptionState()
        {
            float ratio = corruption / maxCorruption;
            
            if (ratio >= firstPenaltyRatio && !_isPenaltyApplied)
            {
                ApplyPenalty();
            }
            else if (ratio < firstPenaltyRatio && _isPenaltyApplied && !isInGasTrap)
            {
                RemovePenalty();
            }
            
            bool canDie = ratio >= secondPenaltyRatio
                && SceneManager.GetActiveScene().name != DataManager.BaseScene
                && !IsRewinding;
            if (canDie && _deathCoroutine == null)
            {
                _deathCoroutine = StartCoroutine(DeathCountdown(deathCount));
            }
            else if (!canDie && _deathCoroutine != null)
            {
                StopCoroutine(_deathCoroutine);
                _vignette.intensity.value = _isPenaltyApplied ? firstVignetteIntensity : 0f;
                _chromaticAberration.intensity.value = 0;
                _postDistortion.intensity.value = 0;
                _deathCoroutine = null;
            }
        }

        public void ApplyPenalty()
        {
            _isPenaltyApplied = true;
            _vignette.intensity.value = firstVignetteIntensity;
        }

        public void RemovePenalty()
        {
            _isPenaltyApplied = false;
            _vignette.intensity.value = 0f;
        }

        private IEnumerator DeathCountdown(float duration)
        {
            yield return ApplyStrongPenalty(duration);

            _deathCoroutine = null;
            if (corruption / maxCorruption >= secondPenaltyRatio
                && SceneManager.GetActiveScene().name != DataManager.BaseScene)
            {
                Die();
            }
        }

        private IEnumerator ApplyStrongPenalty(float duration)
        {
            float dt = 0;
            while (dt < duration)
            {
                dt += Time.deltaTime;
                float ratio = dt / duration;
                _vignette.intensity.value = firstVignetteIntensity + (secondVignetteIntensity - firstVignetteIntensity) * ratio;
                _chromaticAberration.intensity.value = chromaticAberrationIntensity * ratio;
                _postDistortion.intensity.value = postDistortionIntensity * ratio;
                yield return null;
            }
        }

        private void Die()
        {
            IsRewinding = true;
            _hasDeparture = DataManager.TryGetExpeditionStart(out _playerData);
            if (!_hasDeparture)
            {
                _playerData = DataManager.LoadData();
            }

            GameManager.UIManager.CloseAll();
            _vignette.intensity.value = 0;
            _chromaticAberration.intensity.value = 0;
            _postDistortion.intensity.value = 0;
            _colorAdjustments.saturation.value = -100;
            PlayerMovement movement = Player.Instance.playerMovement;
            movement.canMove = false;
            movement.StopPlayer();
            Player.Instance.playerMining.StopMining();
            Player.Instance.playerMining.canMine = false;
            int dir = movement.Facing.x >= 0 ? -1 : 1;
            float angle = 90 * dir;
            Transform spriteTransform = Player.Instance.playerSprite.transform;
            spriteTransform.DORotate(new Vector3(0f, 0f, angle), 0.3f)
                .SetEase(Ease.InSine)
                .SetLink(gameObject)
                .OnComplete(() =>
                {
                    SceneManager.sceneLoaded += DeadSceneLoaded;
                    SceneManager.LoadScene(_playerData.sceneName);
                });
        }

        private void DeadSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            SceneManager.sceneLoaded -= DeadSceneLoaded;
            isInGasTrap = false;
            DataManager.SetData(_playerData, _hasDeparture);
            DataManager.EndExpedition();

            Player.Instance.playerItem.UseDefaultLantern(false);
            _colorAdjustments.saturation.value = 0;
            RewindStatic.Play(RewindDuration);
            SoundManager.Instance.Play(AudioCategory.Effect, "RewindStatic");
            Player.Instance.playerSprite.transform.DORotate(Vector3.zero, RewindDuration)
                .SetEase(Ease.OutCubic)
                .SetUpdate(true)
                .SetLink(gameObject)
                .OnComplete(() =>
                {
                    IsRewinding = false;
                    Player.Instance.playerMining.canMine = true;
                    Player.Instance.playerMovement.canMove = true;
                });
        }
    }
}
