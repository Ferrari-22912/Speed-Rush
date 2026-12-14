using System.Collections.Generic;
using UnityEngine;

/// <summary>Top-level game setup: scene names and the list of tracks shown in Track Selection.</summary>
[CreateAssetMenu(fileName = "GameConfiguration", menuName = "Speed Rush/Game Configuration")]
public class GameConfiguration : ScriptableObject
{
    [Header("Scene Names")]
    public string mainMenuScene = "MainMenu";
    public string trackSelectionScene = "TrackSelection";
    public string resultsScene = "Results";

    [Header("Tracks (order = order in Track Selection)")]
    public List<TrackConfiguration> tracks = new List<TrackConfiguration>();
}
