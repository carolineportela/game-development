namespace SugarRushGirl
{
    public static class Tags
    {
        public const string Player = "Player";
        public const string Enemy = "Enemy";
        public const string Hazard = "Hazard";
        public const string Ladder = "Ladder";
    }

    public static class Layers
    {
        public const string Ground = "Ground";
        public const string OneWay = "OneWay";
        public const string Ladder = "Ladder";
        public const string Player = "Player";
        public const string Enemy = "Enemy";
        public const string Hazard = "Hazard";
    }

    public static class Scenes
    {
        public const string MainMenu = "MainMenu";
        public const string GameOver = "GameOver";
        public const string Victory = "Victory";
        public static readonly string[] Levels = { "Level1", "Level2", "Level3", "Level4" };
    }

    public static class Sfx
    {
        public const string Jump = "jump";
        public const string DoubleJump = "double_jump";
        public const string Bounce = "bounce";
        public const string Fall = "fall";
        public const string Hurt = "hurt";
        public const string Stomp = "stomp";
        public const string Ghost = "ghost";
        public const string Star = "star";
        public const string Gem = "gem";
        public const string Heart = "heart";
        public const string PowerUp = "powerup";
        public const string Checkpoint = "checkpoint";
        public const string LevelComplete = "level_complete";
        public const string GameOver = "game_over";
        public const string Click = "click";
    }

    public static class Music
    {
        public const string Menu = "music_menu";
        public const string Level = "music_level";
        public const string Castle = "music_castle";
    }
}
