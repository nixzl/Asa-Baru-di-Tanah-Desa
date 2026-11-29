using UnityEngine;
using UnityEngine.AI;

[RequireComponent(typeof(NavMeshAgent))]
public class PlayerAnimator : MonoBehaviour
{
    public static PlayerAnimator Instance;

    [Header("Animation Settings")]
    public float animationSmoothTime = 0.1f;

    private Animator animator;
    private NavMeshAgent agent;

    private static readonly int SpeedHash = Animator.StringToHash("Speed");
    private static readonly int PickupHash = Animator.StringToHash("Pickup");
    private static readonly int InteractHash = Animator.StringToHash("Interact");

    void Awake()
    {
        if (Instance == null) Instance = this;
        else Destroy(gameObject);

        agent = GetComponent<NavMeshAgent>();
        animator = GetComponentInChildren<Animator>();
    }

    void Update()
    {
        if (animator == null || agent == null) return;

        // Drive Walk/Idle smoothly from NavMeshAgent movement speed
        float currentSpeed = agent.velocity.magnitude;
        animator.SetFloat(SpeedHash, currentSpeed, animationSmoothTime, Time.deltaTime);
    }

    public void TriggerPickup(Vector3 targetPosition)
    {
        if (animator == null) return;

        FaceTarget(targetPosition);
        animator.ResetTrigger(InteractHash);
        animator.SetTrigger(PickupHash);
    }

    public void TriggerInteract(Vector3 targetPosition)
    {
        if (animator == null) return;

        FaceTarget(targetPosition);
        animator.ResetTrigger(PickupHash);
        animator.SetTrigger(InteractHash);
    }

    private void FaceTarget(Vector3 targetPosition)
    {
        Vector3 direction = targetPosition - transform.position;
        direction.y = 0f; // Keep character upright on the ground plane

        if (direction.sqrMagnitude > 0.001f)
        {
            transform.rotation = Quaternion.LookRotation(direction);
        }
    }
}