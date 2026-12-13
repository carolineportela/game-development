using UnityEngine;

namespace SugarRushGirl.EditorTools
{
    sealed class LevelDefinition
    {
        public int Number { get; }
        public string Name { get; }
        public string Hint { get; }
        public string Music { get; }
        public bool StartsWithDoubleJump { get; }
        public Color Tint { get; }
        public string MapPath => $"Assets/Levels/level{Number}.txt";
        public string SceneName => $"Level{Number}";

        public LevelDefinition(int number, string name, string hint, string music, bool startsWithDoubleJump, Color tint)
        {
            Number = number;
            Name = name;
            Hint = hint;
            Music = music;
            StartsWithDoubleJump = startsWithDoubleJump;
            Tint = tint;
        }
    }

    static class LevelDefinitions
    {
        public static readonly LevelDefinition[] All =
        {
            new LevelDefinition(1, "Vale do Chocolate",
                "A/D ou setas para andar, SHIFT para correr e ESPAÇO para pular.\nPule em cima dos cupcakes malvados!",
                SugarRushGirl.Music.Level, false, Color.white),
            new LevelDefinition(2, "Torres de Bengala",
                "Suba nas escadas de bengala com W/↑ (desça com S/↓).\nCuidado com os cristais de açúcar e procure o Laço Mágico!",
                SugarRushGirl.Music.Level, false, new Color(1f, 0.93f, 0.9f)),
            new LevelDefinition(3, "Nuvens de Algodão-Doce",
                "Plataformas de marshmallow se movem e gelatinas fazem quicar!\nFantasminhas não podem ser pisados: desvie deles.",
                SugarRushGirl.Music.Level, true, new Color(0.9f, 0.96f, 1f)),
            new LevelDefinition(4, "Castelo de Caramelo",
                "Fase final! Use tudo o que aprendeu\npara chegar ao pirulito gigante do castelo.",
                SugarRushGirl.Music.Castle, true, new Color(0.8f, 0.7f, 0.95f)),
        };

        public const string Story =
            "O Reino Açucarado está em perigo! A Bruxa Azeda roubou o Laço Mágico da pequena confeiteira Lila " +
            "e enfeitiçou os cupcakes e os fantasminhas de algodão-doce. Atravesse quatro terras de doces, " +
            "recupere o laço e chegue ao Castelo de Caramelo!";

        public const string Controls =
            "A/D ou ←/→: andar     SHIFT: correr     ESPAÇO: pular (segure para ir mais alto)\n" +
            "W/S ou ↑/↓: subir e descer escadas     Pule em cima dos cupcakes para derrotá-los\n" +
            "Estrela +10   •   Gema +50   •   Coração +1 vida   •   Laço Mágico: pulo duplo\n" +
            "Esc ou P: pausa     M: liga/desliga o som";
    }
}
