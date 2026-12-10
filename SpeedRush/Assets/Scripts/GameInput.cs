using UnityEngine;

/// <summary>Keyboard input (legacy Input Manager).</summary>
public static class GameInput
{
    public static float Throttle()
    {
        float v = 0f;
        if (Input.GetKey(KeyCode.W) || Input.GetKey(KeyCode.UpArrow)) v += 1f;
        if (Input.GetKey(KeyCode.S) || Input.GetKey(KeyCode.DownArrow)) v -= 1f;
        return v;
    }

    public static float Steer()
    {
        float v = 0f;
        if (Input.GetKey(KeyCode.D) || Input.GetKey(KeyCode.RightArrow)) v += 1f;
        if (Input.GetKey(KeyCode.A) || Input.GetKey(KeyCode.LeftArrow)) v -= 1f;
        return v;
    }

    public static bool Handbrake() { return Input.GetKey(KeyCode.Space); }
    public static bool PausePressed() { return Input.GetKeyDown(KeyCode.Escape); }
}
