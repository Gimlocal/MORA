using Sound;
using UnityEngine;

namespace Player
{
    public class PlayerMovement : MonoBehaviour
    {
        private Rigidbody2D _playerRb;
        private SpriteRenderer _playerSr;
        private Animator _playerAnim;
        private Vector2 _movement;
        public bool canMove = true;
        public Vector2Int Facing { get; private set; } = Vector2Int.right;
        public bool IsFacingLeft { get; private set; }

        private Vector2Int _previousInput;
        private static readonly int IsWalking = Animator.StringToHash("isWalking");

        private void Awake()
        {
            _playerRb = GetComponent<Rigidbody2D>();
        }

        private void Start()
        {
            _playerSr = Player.Instance.playerSprite.GetComponent<SpriteRenderer>();
            _playerAnim = Player.Instance.playerSprite.GetComponent<Animator>();
            SetFacing(Facing);
        }

        private void Update()
        {
            ReadMovementInput();
        }

        private void FixedUpdate()
        {
            if (!canMove)
            {
                return;
            }

            ReadMovementInput();
            _playerAnim.SetBool(IsWalking, _movement != Vector2.zero);
            SoundManager.Instance.PlayWalk(_movement != Vector2.zero);

            PlayerStat stat = Player.Instance.playerStat;
            Vector2 velocity = _playerRb.linearVelocity;
            _playerRb.linearVelocity = Vector2.Lerp(
                velocity, _movement * stat.MoveSpeed, stat.moveAcceleration * Time.fixedDeltaTime);
        }

        public void ReadMovementInput()
        {
            if (!canMove)
            {
                return;
            }

            int x = (Input.GetKey(KeyCode.RightArrow) ? 1 : 0) - (Input.GetKey(KeyCode.LeftArrow) ? 1 : 0);
            int y = (Input.GetKey(KeyCode.UpArrow) ? 1 : 0) - (Input.GetKey(KeyCode.DownArrow) ? 1 : 0);
            ApplyMovementInput(new Vector2Int(x, y));
        }

        private void ApplyMovementInput(Vector2Int input)
        {
            _movement = ((Vector2)input).normalized;

            bool preferVertical = input.x == 0 ||
                (input.x == _previousInput.x && (input.y != _previousInput.y || Facing.y == input.y));
            if (input.y != 0 && preferVertical)
            {
                Facing = new Vector2Int(0, input.y);
            }
            else if (input.x != 0)
            {
                Facing = new Vector2Int(input.x, 0);
            }

            ApplySpriteFacing(input.x);
            _previousInput = input;
        }

        public void SetFacing(Vector2Int direction)
        {
            Facing = direction;
            ApplySpriteFacing(direction.x);
        }

        private void ApplySpriteFacing(int horizontal)
        {
            if (horizontal != 0)
            {
                IsFacingLeft = horizontal < 0;
            }

            if (_playerSr != null)
            {
                _playerSr.flipX = IsFacingLeft;
            }
        }

        public void StopPlayer()
        {
            _playerAnim.SetBool(IsWalking, false);
            _movement = Vector2.zero;
            _previousInput = Vector2Int.zero;
            SoundManager.Instance.PlayWalk(false);
            _playerRb.linearVelocity = Vector2.zero;
        }
    }
}
