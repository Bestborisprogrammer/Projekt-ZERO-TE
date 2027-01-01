using UnityEngine;
using System.Collections.Generic;

public class PartyFollower : MonoBehaviour
{
    public Transform target;
    public float followDistance = 2f;
    public float moveSpeed = 10f;
    public float teleportDistance = 15f;

    private Queue<Vector3> path = new Queue<Vector3>();
    private Vector3 lastPosition;

    void Start()
    {
        if (target != null)
            lastPosition = target.position;
    }

    void LateUpdate()
    {
        if (target == null) return;

        if (Vector3.Distance(target.position, lastPosition) > teleportDistance ||
            Vector3.Distance(transform.position, target.position) > teleportDistance)
        {
            path.Clear();
            transform.position = target.position + Vector3.down * followDistance;
            lastPosition = target.position;
            return;
        }

        if (Vector3.Distance(target.position, lastPosition) >= 0.1f)
        {
            path.Enqueue(target.position);
            lastPosition = target.position;
        }

        if (path.Count == 0) return;

        if (Vector3.Distance(transform.position, target.position) > followDistance
            || path.Count > Mathf.CeilToInt(followDistance / 0.1f))
        {
            transform.position = Vector3.MoveTowards(
                transform.position,
                path.Peek(),
                moveSpeed * Time.deltaTime
            );

            if (Vector3.Distance(transform.position, path.Peek()) < 0.01f)
                path.Dequeue();
        }
    }
}