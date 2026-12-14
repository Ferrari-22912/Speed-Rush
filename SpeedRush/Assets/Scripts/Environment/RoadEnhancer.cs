using UnityEngine;

/// <summary>
/// Doubles the width of the generated road at runtime: the road surface and its box collider grow,
/// the red/white barriers are pushed out to the new edges and the checkpoint / finish gates are
/// widened with the road so cars cannot drive around them.
/// </summary>
public static class RoadEnhancer
{
    public const float WidthMultiplier = 2f;

    public static void Enhance(WaypointPath path)
    {
        Transform[] all = Object.FindObjectsOfType<Transform>();

        int roads = 0;
        for (int i = 0; i < all.Length; i++)
        {
            Transform t = all[i];
            if (!t.name.StartsWith("Road_")) continue;
            BoxCollider box = t.GetComponent<BoxCollider>();
            if (box == null) continue;

            Vector3 size = box.size;
            size.x *= WidthMultiplier;
            box.size = size;

            for (int c = 0; c < t.childCount; c++)
            {
                Transform child = t.GetChild(c);
                if (child.name != "Surface") continue;
                Vector3 s = child.localScale;
                s.x *= WidthMultiplier;
                child.localScale = s;
            }
            roads++;
        }
        if (roads == 0) return;

        // old road half-width is 7 -> move the barriers by the added 7 units
        float extra = 7f * (WidthMultiplier - 1f);
        int moved = 0;
        if (path != null && path.waypoints != null && path.waypoints.Length > 0)
        {
            for (int i = 0; i < all.Length; i++)
            {
                Transform t = all[i];
                if (t.name.IndexOf("Barrier", System.StringComparison.OrdinalIgnoreCase) < 0) continue;
                for (int c = 0; c < t.childCount; c++)
                {
                    Transform b = t.GetChild(c);
                    Vector3 pos = b.position;
                    float best = float.MaxValue;
                    Transform nearest = null;
                    for (int w = 0; w < path.waypoints.Length; w++)
                    {
                        Transform wp = path.waypoints[w];
                        if (wp == null) continue;
                        float d = (wp.position - pos).sqrMagnitude;
                        if (d < best) { best = d; nearest = wp; }
                    }
                    if (nearest == null) continue;
                    float side = Mathf.Sign(Vector3.Dot(pos - nearest.position, nearest.right));
                    if (Mathf.Abs(side) < 0.01f) side = 1f;
                    b.position = pos + nearest.right * side * extra;
                    moved++;
                }
            }
        }

        // gates: posts sit at +-8.6 and the trigger is 14 wide, so scaling X doubles both correctly
        int gates = 0;
        for (int i = 0; i < all.Length; i++)
        {
            Transform t = all[i];
            if (t.name != "FinishGate" && !t.name.StartsWith("Checkpoint_")) continue;
            Vector3 s = t.localScale;
            s.x *= WidthMultiplier;
            t.localScale = s;
            gates++;
        }

        Debug.Log("RoadEnhancer: road doubled (" + roads + " segments, " + moved + " barriers moved, " + gates + " gates widened).");
    }
}
