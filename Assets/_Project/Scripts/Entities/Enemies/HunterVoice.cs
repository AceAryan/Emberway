using UnityEngine;

// Shared voice lines for the human hunters (trapper, gunner). Each archetype changes the pitch.
public static class HunterVoice
{
    public static string Clip(Enemy.VoiceLine line)
    {
        switch (line)
        {
            case Enemy.VoiceLine.Alert: return "hunter_alert";
            case Enemy.VoiceLine.Idle:
                float r = Random.value;
                return r < 0.6f ? "hunter_mutter" : r < 0.85f ? "hunter_whistle" : "hunter_laugh";
            case Enemy.VoiceLine.Hurt:
            case Enemy.VoiceLine.Attack: return "hunter_grunt";
            case Enemy.VoiceLine.Death: return "hunter_death";
            default: return null;
        }
    }
}
