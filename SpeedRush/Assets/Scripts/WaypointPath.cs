using UnityEngine;

/// <summary>Closed loop of waypoints for the AI cars. Move the waypoint objects in the Scene View to reshape the path.</summary>
public class WaypointPath : MonoBehaviour
{
    [Tooltip("Waypoints in driving order. The last one connects back to the first.")] public Transform[] waypoints;

    [Header("Gizmos")]
    public bool drawGizmos = true;
    public Color gizmoColor = Color.yellow;
    public float gizmoRadius = 0.8f;

    public int Count { get { return waypoints == null ? 0 : waypoints.Length; } }
    public int Next(int i) { return (i + 1) % Count; }

    public Vector3 GetPoint(int i, float lateralOffset)
    {
        Transform w = waypoints[((i % Count) + Count) % Count];
        return w.position + w.right * lateralOffset;
    }

    public int FindStartIndex(Vector3 pos, Vector3 forward)
    {
        int best = 0; float bestDist = float.MaxValue;
        for (int i = 0; i < Count; i++)
        {
            Vector3 to = waypoints[i].position - pos;
            if (Vector3.Dot(forward, to) <= 0f) continue;
            float d = to.sqrMagnitude;
            if (d < bestDist) { bestDist = d; best = i; }
        }
        return best;
    }

    /// <summary>Fills the waypoint list with all child Transforms of this object (in hierarchy order).</summary>
    public void CollectChildWaypoints()
    {
        waypoints = new Transform[transform.childCount];
        for (int i = 0; i < waypoints.Length; i++) waypoints[i] = transform.GetChild(i);
    }

    void OnDrawGizmos()
    {
        if (!drawGizmos || waypoints == null) return;
        Gizmos.color = gizmoColor;
        for (int i = 0; i < waypoints.Length; i++)
        {
            if (waypoints[i] == null) continue;
            Gizmos.DrawSphere(waypoints[i].position, gizmoRadius);
            Transform n = waypoints[(i + 1) % waypoints.Length];
            if (n != null) Gizmos.DrawLine(waypoints[i].position, n.position);
#if UNITY_EDITOR
            UnityEditor.Handles.Label(waypoints[i].position + Vector3.up * 1.5f, i.ToString());
#endif
        }
    }
}
