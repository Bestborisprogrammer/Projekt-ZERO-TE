using UnityEngine;

// Sample after PartyFollower.LateUpdate, including movement around corners.
[DefaultExecutionOrder(100)]
[RequireComponent(typeof(Animator), typeof(PartyFollower))]
public sealed class HiroseFollowerAnimation : MonoBehaviour
{
    enum Facing { Down, Left, Right, Up }
    static readonly int[] Idle = StateHashes("Idle");
    static readonly int[] Walk = StateHashes("Walk");

    static int[] StateHashes(string action)
    {
        var hashes = new int[4];
        foreach (Facing direction in System.Enum.GetValues(typeof(Facing)))
            hashes[(int)direction] = Animator.StringToHash("Base Layer.Hirose" + action + direction);
        return hashes;
    }

    Animator animator;
    PartyFollower follower;
    Vector2 previous;
    Facing facing;
    int currentState;
    float idleDelay;

    void Awake()
    {
        animator = GetComponent<Animator>();
        follower = GetComponent<PartyFollower>();
    }

    void OnEnable()
    {
        previous = transform.position;
        currentState = 0;
        idleDelay = 0f;
    }

    void LateUpdate()
    {
        Vector2 position = transform.position;
        Vector2 delta = position - previous;
        previous = position;
        if (!animator.isActiveAndEnabled || !animator.runtimeAnimatorController)
        {
            currentState = 0;
            return;
        }

        // Ignore repositioning jumps and bridge short gaps between queued waypoints.
        if (delta.sqrMagnitude > follower.teleportDistance * follower.teleportDistance)
            idleDelay = 0f;
        else if (delta.sqrMagnitude > 0.00000001f)
        {
            facing = Mathf.Abs(delta.x) > Mathf.Abs(delta.y)
                ? (delta.x > 0 ? Facing.Right : Facing.Left)
                : (delta.y > 0 ? Facing.Up : Facing.Down);
            idleDelay = 0.06f;
        }
        else
            idleDelay = Mathf.Max(0f, idleDelay - Time.deltaTime);

        int state = (idleDelay > 0f ? Walk : Idle)[(int)facing];
        if (state == currentState) return;
        animator.Play(state, 0, 0f);
        currentState = state;
    }
}
