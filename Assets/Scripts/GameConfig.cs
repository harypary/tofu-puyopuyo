/// <summary>遊びの数字。動き・大きさ・高さは最初の版（1.0）と同じ。</summary>
public static class GameConfig
{
    // 豆腐の動き（1.0 と同じ）
    public const float MoveSpeed = 2.0f, MoveRange = 2.0f, DropCooldown = 0.5f, SpawnHeight = 6.0f;
    public const float SizeX = 1.5f, SizeY = 0.8f, SizeZ = 1.5f;
    public const float SpawnClearance = 3.0f, CamAboveSpawn = 2.0f, CamFollowSpeed = 2.0f;
    public const float FallY = -5f;       // ここより下へ落ちたら終わり
    public const float HardTorque = 3f;   // ハードの回転

    // 物理の質
    public const int SolverIterations = 30, SolverVelocityIterations = 12;
    public const float Friction = 0.6f;
    public const float AirSpinDamping = 0.25f, TouchSpinDamping = 3.5f; // 触れている間は回転を吸収（やわらかい豆腐はサイコロのように転がらない）
}
