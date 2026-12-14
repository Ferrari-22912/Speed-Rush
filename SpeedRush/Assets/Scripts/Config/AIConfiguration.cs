using System;
using System.Collections.Generic;
using UnityEngine;

public enum AIDifficulty { Easy, Medium, Hard, Custom }

/// <summary>Settings of one AI opponent. Add as many as you like to an AIConfiguration list.</summary>
[Serializable]
public class AIOpponentSettings
{
    [Tooltip("Untick to skip this opponent without deleting it.")] public bool enabled = true;
    public string aiName = "AI Racer";
    [Tooltip("AI car prefab. If empty, the RaceManager's default AI prefab is used.")] public GameObject carPrefab;
    [Tooltip("Index into the RaceManager 'Grid Points' list. 0 is the player, so use 1, 2, 3... If the slot is invalid or already taken, the next free slot is used.")] public int gridPosition = 1;
    [Tooltip("Label only - set the numbers below to match.")] public AIDifficulty difficulty = AIDifficulty.Medium;

    [Header("Driving")]
    [Tooltip("Maximum speed in km/h.")] public float maxSpeedKmh = 110f;
    [Range(0f, 1f)] [Tooltip("Throttle strength when accelerating (1 = full).")] public float acceleration = 1f;
    [Range(0f, 1f)] [Tooltip("Brake strength when slowing down (1 = full).")] public float braking = 1f;
    [Range(0.1f, 2f)] [Tooltip("Multiplier on the steering input (1 = normal).")] public float steeringSensitivity = 1f;
    [Tooltip("Sideways offset from the waypoint line (metres). Negative = left, positive = right.")] public float laneOffset = 0f;
    [Range(0.1f, 1f)] [Tooltip("Fraction of top speed used in sharp corners (lower = slower in corners).")] public float cornerSpeedFactor = 0.5f;

    [Header("Track & Look")]
    [Tooltip("0 = the RaceManager's main Waypoint Path. 1, 2... = entries of 'Extra Waypoint Paths'.")] public int waypointPathIndex = 0;
    public Color carColor = Color.white;
}

/// <summary>List of AI opponents. Change the list size or elements in the Inspector - no code needed.</summary>
[CreateAssetMenu(fileName = "AIConfiguration", menuName = "Speed Rush/AI Configuration")]
public class AIConfiguration : ScriptableObject
{
    public List<AIOpponentSettings> opponents = new List<AIOpponentSettings>();

    public int EnabledCount
    {
        get
        {
            int n = 0;
            if (opponents == null) return 0;
            for (int i = 0; i < opponents.Count; i++) if (opponents[i] != null && opponents[i].enabled) n++;
            return n;
        }
    }
}
