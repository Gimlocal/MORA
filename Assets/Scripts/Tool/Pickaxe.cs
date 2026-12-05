using System.Collections;
using Database;
using DG.Tweening;
using Sound;
using UnityEngine;

namespace Tool
{
    public class Pickaxe : Tools
    {
        private Tween _miningTween;
        private Collider2D _collider;

        private void Awake()
        {
            _collider = GetComponent<Collider2D>();
        }

        public override void Mining(Vector2Int direction)
        {
            SoundManager.Instance.Play(AudioCategory.Tool, audioKey);
            SetSwingSorting(direction);
            var player = Player.Player.Instance;
            StartCoroutine(Swing(direction, player.playerStat.AxeSpeed, player.playerMovement.IsFacingLeft));
        }

        private IEnumerator Swing(Vector2Int direction, float duration, bool facingLeft)
        {
            bool mirror = direction.x < 0;
            if (direction.y > 0)
            {
                mirror = !facingLeft;
            }
            else if (direction.y < 0)
            {
                mirror = facingLeft;
            }

            float side = mirror ? -1f : 1f;
            float directionAngle = direction.y * 90f;
            float startAngle = (directionAngle + 70f) * side;
            float endAngle = (directionAngle - 30f) * side;

            transform.localScale = new Vector3(side, 1f, 1f);
            transform.localPosition = new Vector3(direction.x * 0.1f, 1.2f, 0f);
            transform.localRotation = Quaternion.Euler(0f, 0f, startAngle);

            _miningTween = transform.DOLocalRotate(new Vector3(0f, 0f, endAngle), duration)
                .SetEase(Ease.InOutCubic);

            yield return new WaitForSeconds(duration * 0.8f);
            _collider.enabled = true;
            if (_miningTween.IsActive())
            {
                yield return _miningTween.WaitForCompletion();
            }

            yield return new WaitForFixedUpdate();
            yield return new WaitForFixedUpdate();
            gameObject.SetActive(false);
        }

        private void OnDisable()
        {
            _miningTween?.Kill();
            _miningTween = null;
            _collider.enabled = false;
        }
    }
}
