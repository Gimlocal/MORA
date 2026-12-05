using UnityEngine;

namespace Tool
{
    public enum ToolName
    {
        Pickaxe,
        Drill,
    }

    public enum ToolType
    {
        OneTime,
        Continuous,
    }
    
    public abstract class Tools : MonoBehaviour
    {
        public ToolName toolName;
        public ToolType toolType;
        public float mineInterval;
        public string audioKey;
        public string hitAudioKey;
        public string toolKName;
        [TextArea] public string toolDescription;
        
        public abstract void Mining(Vector2Int direction);

        protected void SetSwingSorting(Vector2Int direction)
        {
            SpriteRenderer body = Player.Player.Instance.playerSprite.GetComponent<SpriteRenderer>();
            GetComponent<SpriteRenderer>().sortingOrder = body.sortingOrder + (direction.y > 0 ? -1 : 1);
        }
    }
}
