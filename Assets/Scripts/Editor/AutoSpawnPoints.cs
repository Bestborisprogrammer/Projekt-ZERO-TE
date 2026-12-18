using UnityEngine;
using UnityEditor;

public static class AutoSpawnPoints
{
    private const float SpawnDistance = 3f;

    [MenuItem("Tools/Generate Room Spawn Points")]
    public static void Generate()
    {
        ZoneTrigger[] zones =
            Object.FindObjectsByType<ZoneTrigger>(
                FindObjectsSortMode.None);

        int count = 0;

        foreach (ZoneTrigger zone in zones)
        {
            if (!zone.destinationCanTeleportBack)
                continue;

            if (zone.destinationReturnCollider == null)
                continue;

            if (zone.useManualDestination)
                continue;

            if (!zone.gameObject.name.StartsWith("Transition"))
                continue;

            Collider2D source =
                zone.GetComponent<Collider2D>();

            Collider2D destination =
                zone.destinationReturnCollider;

            if (source == null)
                continue;

            Vector3 a = source.bounds.center;
            Vector3 b = destination.bounds.center;

            Vector3 direction = b - a;
            direction.z = 0;

            if (direction.sqrMagnitude < 0.001f)
                continue;

            if (Mathf.Abs(direction.x) >
                Mathf.Abs(direction.y))
            {
                direction = new Vector3(
                    Mathf.Sign(direction.x), 0, 0);
            }
            else
            {
                direction = new Vector3(
                    0, Mathf.Sign(direction.y), 0);
            }

            float sourceExtent =
                Mathf.Abs(direction.x) * source.bounds.extents.x +
                Mathf.Abs(direction.y) * source.bounds.extents.y;

            float destinationExtent =
                Mathf.Abs(direction.x) * destination.bounds.extents.x +
                Mathf.Abs(direction.y) * destination.bounds.extents.y;

            Undo.RecordObject(zone, "Assign Spawn Points");

            if (zone.returnSpawnPoint == null)
            {
                Vector3 position = a - direction *
                    (sourceExtent + SpawnDistance);

                zone.returnSpawnPoint = CreatePoint(
                    zone.transform,
                    "ReturnSpawnPoint",
                    position);
            }

            if (zone.destinationPoint == destination.transform
                || zone.destinationPoint == null)
            {
                Vector3 position = b + direction *
                    (destinationExtent + SpawnDistance);

                zone.destinationPoint = CreatePoint(
                    destination.transform,
                    "SpawnPoint",
                    position);
            }

            EditorUtility.SetDirty(zone);
            count++;
        }

        Debug.Log("Room transitions processed: " + count);
    }

    private static Transform CreatePoint(
        Transform parent,
        string pointName,
        Vector3 position)
    {
        Transform existing = parent.Find(pointName);

        if (existing != null)
            return existing;

        GameObject point = new GameObject(pointName);

        Undo.RegisterCreatedObjectUndo(
            point, "Create Spawn Point");

        point.transform.SetParent(parent);
        point.transform.position = position;

        return point.transform;
    }
}