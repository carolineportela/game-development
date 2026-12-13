using UnityEngine;

namespace SugarRushGirl
{
    public class LevelInfo : MonoBehaviour
    {
        public static LevelInfo Current { get; private set; }

        [SerializeField] int levelNumber = 1;
        [SerializeField] string levelName = "Vale do Chocolate";
        [SerializeField, TextArea(2, 4)] string hint;
        [SerializeField] string music = Music.Level;
        [SerializeField] float killY = -3f;
        [SerializeField] bool startsWithDoubleJump;
        [SerializeField] float levelWidth = 100f;

        public int LevelNumber => levelNumber;
        public string LevelName => levelName;
        public string Hint => hint;
        public float KillY => killY;
        public bool StartsWithDoubleJump => startsWithDoubleJump;
        public float LevelWidth => levelWidth;
        public int GemsTotal { get; private set; }
        public int GemsCollected { get; private set; }

        void Awake()
        {
            Current = this;
            GameManager.Instance.BeginLevel(this);

            int enemyLayer = LayerMask.NameToLayer(Layers.Enemy);
            Physics2D.IgnoreLayerCollision(enemyLayer, enemyLayer, true);

            foreach (var item in FindObjectsByType<Collectible>(FindObjectsSortMode.None))
                if (item.Type == CollectibleType.Gem) GemsTotal++;
        }

        void Start() => AudioManager.Instance.PlayMusic(music);

        void OnDestroy()
        {
            if (Current == this) Current = null;
        }

        public void RegisterGem() => GemsCollected++;
    }
}
