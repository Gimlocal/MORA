using System.Collections;
using Player;
using UnityEngine;

namespace Stage
{
    public class GasTrapRoom : RoomSetting
    {
        [SerializeField] private float damageDelay;
        [SerializeField] private float damage;
        private Coroutine _gasTrapCoroutine;
        private PlayerStat _stat;

        protected override void OnTriggerEnter2D(Collider2D other)
        {
            if (IsInRoom || !other.CompareTag("Player"))
            {
                return;
            }

            base.OnTriggerEnter2D(other);
            _stat = Player.Player.Instance.playerStat;
            _stat.isInGasTrap = true;
            _gasTrapCoroutine = StartCoroutine(GasTrapCoroutine());
        }

        protected override void OnPlayerLeftRoom()
        {
            base.OnPlayerLeftRoom();
            StopGasExposure();
        }

        private void OnDisable()
        {
            StopGasExposure();
        }

        private void StopGasExposure()
        {
            if (_gasTrapCoroutine == null)
            {
                return;
            }

            StopCoroutine(_gasTrapCoroutine);
            _gasTrapCoroutine = null;
            if (_stat != null)
            {
                _stat.isInGasTrap = false;
                _stat.CheckCorruptionState();
            }
        }

        private IEnumerator GasTrapCoroutine()
        {
            while (true)
            {
                yield return new WaitForSeconds(damageDelay);
                _stat.Corrupt(damage);
            }
        }
    }
}
