using UnityEngine;

/// <summary>
/// Dados da fase atual: número, nome, dica inicial, música, altura de queda (kill zone)
/// e contagem de gemas. Existe um por cena de fase.
/// </summary>
public class LevelInfo : MonoBehaviour
{
    public static LevelInfo Current { get; private set; }

    public int levelNumber = 1;
    public string levelName = "Vale do Chocolate";
    [TextArea(2, 4)] public string hint;
    public string music = "music_level";
    [Tooltip("Abaixo desta altura a personagem perde uma vida")]
    public float killY = -3f;
    public bool startsWithDoubleJump;
    public float levelWidth = 100f;

    public int GemsTotal { get; private set; }
    public int GemsCollected { get; set; }

    void Awake()
    {
        Current = this;
        GameManager.Instance.BeginLevel(this);
        int enemy = LayerMask.NameToLayer("Enemy");
        Physics2D.IgnoreLayerCollision(enemy, enemy, true);   // cupcakes atravessam uns aos outros

        foreach (var c in FindObjectsByType<Collectible>(FindObjectsSortMode.None))
            if (c.type == CollectibleType.Gem) GemsTotal++;
    }

    void Start()
    {
        AudioManager.Instance.PlayMusic(music);
    }
}
