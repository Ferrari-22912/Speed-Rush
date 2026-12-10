using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Spawns a prefab at marker positions when the scene starts.
/// Add a spawn point by creating a child Transform under this object (or by filling the Spawn Points list).
/// </summary>
public class PrefabSpawner : MonoBehaviour
{
    [Header("What To Spawn")]
    public bool spawningEnabled = true;
    public GameObject prefab;

    [Header("Where")]
    [Tooltip("Spawned objects become children of this Transform. Empty = this object.")] public Transform spawnParent;
    [Tooltip("Optional explicit marker list. Empty = every child of this object is a spawn point.")] public Transform[] spawnPoints;
    [Tooltip("How many to spawn. 0 = one per spawn point.")] public int spawnCount = 0;

    [Header("Variation")]
    [Tooltip("Copy the marker's scale onto the spawned object.")] public bool copyScale = false;
    [Tooltip("Spin each spawned object around the Y axis by a random angle.")] public bool randomRotation = false;
    public bool randomScale = false;
    public float minScale = 0.9f;
    public float maxScale = 1.1f;

    /// <summary>The markers that will be used (explicit list, or the children). Also used by the Inspector buttons.</summary>
    public List<Transform> GetMarkers()
    {
        List<Transform> markers = new List<Transform>();
        if (spawnPoints != null && spawnPoints.Length > 0)
        {
            for (int i = 0; i < spawnPoints.Length; i++) if (spawnPoints[i] != null) markers.Add(spawnPoints[i]);
        }
        else
        {
            for (int i = 0; i < transform.childCount; i++) markers.Add(transform.GetChild(i));
        }
        return markers;
    }

    void Awake()
    {
        if (!spawningEnabled || prefab == null) return;

        List<Transform> markers = GetMarkers();   // snapshot BEFORE anything is spawned under this object
        int count = (spawnCount > 0) ? Mathf.Min(spawnCount, markers.Count) : markers.Count;
        Transform parent = spawnParent != null ? spawnParent : transform;

        for (int i = 0; i < count; i++)
        {
            Transform marker = markers[i];
            Quaternion rot = marker.rotation;
            if (randomRotation) rot = Quaternion.Euler(0f, Random.Range(0f, 360f), 0f) * rot;

            GameObject g = Instantiate(prefab, marker.position, rot) as GameObject;
            if (copyScale) g.transform.localScale = marker.localScale;
            if (randomScale) g.transform.localScale *= Random.Range(minScale, maxScale);
            g.transform.SetParent(parent, true);
        }
    }

    void OnDrawGizmosSelected()
    {
        List<Transform> markers = GetMarkers();
        Gizmos.color = Color.magenta;
        for (int i = 0; i < markers.Count; i++) Gizmos.DrawWireSphere(markers[i].position, 0.6f);
    }
}
