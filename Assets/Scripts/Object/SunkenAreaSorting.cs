using UnityEngine;
using UnityEngine.Rendering;

namespace Object
{
    [RequireComponent(typeof(PolygonCollider2D))]
    public class SunkenAreaSorting : MonoBehaviour
    {
        [SerializeField] private int playerOrder = 8;

        private static SunkenAreaSorting _activeArea;
        private PolygonCollider2D _floorBoundary;
        private SortingGroup _playerGroup;
        private int _surfaceOrder;

        private void Awake()
        {
            _floorBoundary = GetComponent<PolygonCollider2D>();
        }

        private void LateUpdate()
        {
            var player = Player.Player.Instance;
            if (player == null || !_floorBoundary.OverlapPoint(player.transform.position))
            {
                RestoreSurfaceOrder();
                return;
            }

            if (_playerGroup != null || !player.TryGetComponent(out SortingGroup playerGroup))
            {
                return;
            }

            if (_activeArea != null)
            {
                _activeArea.RestoreSurfaceOrder();
            }

            _activeArea = this;
            _playerGroup = playerGroup;
            _surfaceOrder = playerGroup.sortingOrder;
            playerGroup.sortingOrder = playerOrder;
        }

        private void OnDisable()
        {
            RestoreSurfaceOrder();
        }

        private void RestoreSurfaceOrder()
        {
            if (_activeArea != this)
            {
                return;
            }

            if (_playerGroup != null)
            {
                _playerGroup.sortingOrder = _surfaceOrder;
            }

            _playerGroup = null;
            _activeArea = null;
        }
    }
}
