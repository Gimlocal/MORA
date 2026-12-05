using System.Collections;
using Database;
using Sound;
using UnityEngine;

namespace Tool
{
    public class Drill : Tools
    {
        private Vector3 _restPosition;
        private bool _playing;

        private void Awake()
        {
            _restPosition = transform.localPosition;
        }

        public override void Mining(Vector2Int direction)
        {
            SetSwingSorting(direction);
            float directionAngle = Mathf.Atan2(direction.y, Mathf.Max(0, direction.x)) * Mathf.Rad2Deg;
            transform.localPosition = _restPosition + new Vector3(0f, direction.y * 0.4f, 0f);
            transform.localRotation = Quaternion.Euler(0f, 0f, directionAngle);
            StartCoroutine(DrillCoroutine(direction.x < 0 ? -1f : 1f));
        }

        private IEnumerator DrillCoroutine(float side)
        {
            SoundManager.Instance.Play(AudioCategory.Tool, audioKey, true);
            _playing = true;

            while (Input.GetKey(KeyCode.Z))
            {
                float scale = 0.6f + Random.Range(-0.03f, 0.03f);
                transform.localScale = new Vector3(scale * side, scale, 1f);
                yield return null;
            }

            gameObject.SetActive(false);
        }

        private void OnDisable()
        {
            if (_playing && SoundManager.Instance != null)
            {
                SoundManager.Instance.Stop(AudioCategory.Tool);
            }

            _playing = false;
        }
    }
}
