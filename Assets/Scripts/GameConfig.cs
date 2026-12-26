/// <summary>遊びの数字。動き・大きさ・高さは最初の版（1.0）と同じ。</summary>
public static class GameConfig
{
    // 豆腐の動き（1.0 と同じ）
    public const float MoveSpeed = 2.0f, MoveRange = 2.0f, DropCooldown = 0.5f, SpawnHeight = 6.0f;
    public const float SizeX = 1.5f, SizeY = 0.8f, SizeZ = 1.5f;
    public const float SpawnClearance = 3.0f, CamAboveSpawn = 2.0f, CamFollowSpeed = 2.0f;
    public const float LowerFrom = 0.8f;   // 塔がこれより低くなったら、豆腐と画面も下げる（少しの揺れでは動かさない）
    public const float FallY = -5f;       // ここより下へ落ちたら終わり
    public const float HardTorque = 3f;   // ハードの回転

    // 物理の質
    public const float Friction = 0.6f;
    /// <summary>積みやすさ。0＝1.0 と同じ物理（真ん中積みで約10個）、0.15＝少しだけ安定（約12個、ユーザー決定）、0.4＝約18個、1＝いちばん安定（約24個）</summary>
    public static float Steady = 0.15f;
    static float Mix(float a, float b) => a + (b - a) * Steady;
    public static int SolverIterations => (int)(Mix(6, 30) + .5f);
    public static int SolverVelocityIterations => (int)(Mix(1, 12) + .5f);
    public static float AirSpinDamping => Mix(.05f, .25f);
    public static float TouchSpinDamping => Mix(.05f, 3.5f); // 触れている間に回転を吸収する強さ
    public static float PushOut => Mix(10, 1.5f);            // めりこみを押し戻す速さ
    public static float Step => Mix(.02f, 1f / 60);
    public static float ContactGap => Mix(.01f, .006f);
    public static float Sleep => Mix(.005f, .003f);
}
