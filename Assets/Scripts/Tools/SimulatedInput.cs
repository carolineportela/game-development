/// <summary>
/// Entrada "falsa" usada apenas pelo teste automático (AutoTest). No jogo normal fica desligada.
/// </summary>
public static class SimulatedInput
{
    public static bool Active;
    public static float X, Y;
    public static bool Run;
    static bool jump;

    public static void PressJump() => jump = true;

    public static bool ConsumeJump()
    {
        bool j = jump;
        jump = false;
        return j;
    }

    public static void Reset()
    {
        X = Y = 0f;
        Run = false;
        jump = false;
    }
}
