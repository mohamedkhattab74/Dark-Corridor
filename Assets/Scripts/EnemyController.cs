using UnityEngine;
using UnityEngine.AI;

public class EnemyController : MonoBehaviour
{
    [Header("Waypoints")]
    public Transform[] waypoints;
    
    [Header("Timing")]
    public float idleTime = 2f;
    
    [Header("Speed")]
    public float walkSpeed = 2f;
    public float chaseSpeed = 4f;
    
    [Header("Detection")]
    public float sightDistance = 10f;
    public float fovAngle = 60f; // زاوية الرؤية
    
    [Header("Audio")]
    public AudioClip idleSound;
    public AudioClip walkingSound;
    public AudioClip chasingSound;

    // المكونات
    private NavMeshAgent agent;
    private Animator animator;
    private AudioSource audioSource;
    
    // الحالة
    private enum EnemyState { Idle, Walk, Chase }
    private EnemyState currentState = EnemyState.Idle;
    
    // المتغيرات
    private int currentWaypointIndex = 0;
    private float idleTimer = 0f;
    private Transform player;

    void Start()
    {
        agent = GetComponent<NavMeshAgent>();
        animator = GetComponent<Animator>();
        audioSource = GetComponent<AudioSource>();
        
        // البحث عن اللاعب
        GameObject playerObj = GameObject.FindGameObjectWithTag("Player");
        if (playerObj != null)
        {
            player = playerObj.transform;
        }
        else
        {
            Debug.LogError("No GameObject with tag 'Player' found!");
        }
        
        // التأكد من وجود waypoints
        if (waypoints.Length == 0)
        {
            Debug.LogError("No waypoints assigned to enemy!");
            return;
        }
        
        // بدء الحركة
        SetDestinationToWaypoint();
        
        Debug.Log("Enemy initialized. State: " + currentState);
    }

    void Update()
    {
        if (player == null) return;
        
        // سرعة الحركة الفعلية (لتحريك الأنيميشن)
        float currentSpeed = agent.velocity.magnitude;
        animator.SetFloat("Speed", currentSpeed);
        
        switch (currentState)
        {
            case EnemyState.Idle:
                idleTimer += Time.deltaTime;
                animator.SetBool("IsWalking", false);
                animator.SetBool("IsChasing", false);
                
                if (audioSource != null && idleSound != null)
                    PlaySound(idleSound);
                
                // العودة للحركة بعد الانتظار
                if (idleTimer >= idleTime)
                    NextWaypoint();
                
                // التحقق من رؤية اللاعب
                CheckForPlayerDetection();
                break;

            case EnemyState.Walk:
                idleTimer = 0f;
                animator.SetBool("IsWalking", true);
                animator.SetBool("IsChasing", false);
                agent.speed = walkSpeed;
                
                if (audioSource != null && walkingSound != null)
                    PlaySound(walkingSound);
                
                // الوصول للـ waypoint
                if (agent.remainingDistance <= agent.stoppingDistance && !agent.pathPending)
                {
                    currentState = EnemyState.Idle;
                    Debug.Log("Reached waypoint, going idle.");
                }
                
                CheckForPlayerDetection();
                break;

            case EnemyState.Chase:
                idleTimer = 0f;
                animator.SetBool("IsWalking", false);
                animator.SetBool("IsChasing", true);
                agent.speed = chaseSpeed;
                
                if (player != null)
                    agent.SetDestination(player.position);
                
                if (audioSource != null && chasingSound != null)
                    PlaySound(chasingSound);
                
                // فقدان اللاعب (خرج بره المسافة)
                if (player != null &&
                    Vector3.Distance(transform.position, player.position) > sightDistance * 1.2f)
                {
                    Debug.Log("Lost player, returning to patrol.");
                    currentState = EnemyState.Walk;
                    SetDestinationToWaypoint();
                }
                break;
        }
    }

    // استدعاء من الرؤية
    void CheckForPlayerDetection()
    {
        if (player == null) return;
        
        Vector3 playerDirection = player.position - transform.position;
        float distanceToPlayer = playerDirection.magnitude;
        
        // 1) المسافة
        if (distanceToPlayer > sightDistance) return;
        
        // 2) زاوية الرؤية
        float angleToPlayer = Vector3.Angle(transform.forward, playerDirection.normalized);
        if (angleToPlayer > fovAngle / 2f)
            return; // خارج مجال الرؤية
        
        // 3) Raycast للتأكد من عدم وجود عوائق
        RaycastHit hit;
        if (Physics.Raycast(transform.position + Vector3.up * 1f,
                            playerDirection.normalized,
                            out hit,
                            sightDistance))
        {
            if (hit.collider.CompareTag("Player"))
            {
                Debug.Log($"Player detected! Angle: {angleToPlayer:F1}°, Distance: {distanceToPlayer:F1}");
                currentState = EnemyState.Chase;
                Debug.DrawLine(transform.position + Vector3.up * 1f, player.position, Color.red, 0.5f);
            }
        }
    }

    // استدعاء من المسدس عندما تصيبه رصاصة أو يسمع طلقة
    public void OnShotHeard(Vector3 shooterPosition)
    {
        if (player == null) return;

        currentState = EnemyState.Chase;
        agent.speed = chaseSpeed;

        // يخلي العدو يبص ناحية اللاعب
        Vector3 dir = player.position - transform.position;
        dir.y = 0f;
        if (dir.sqrMagnitude > 0.1f)
            transform.rotation = Quaternion.LookRotation(dir.normalized);

        // يحدد أول وجهة في المطاردة
        agent.SetDestination(player.position);

        Debug.Log("Enemy alerted by gunshot, chasing player!");
    }

    void PlaySound(AudioClip soundClip)
    {
        if (audioSource == null || soundClip == null) return;
        
        if (!audioSource.isPlaying || audioSource.clip != soundClip)
        {
            audioSource.clip = soundClip;
            audioSource.Play();
        }
    }

    void NextWaypoint()
    {
        currentWaypointIndex = (currentWaypointIndex + 1) % waypoints.Length;
        SetDestinationToWaypoint();
    }

    void SetDestinationToWaypoint()
    {
        if (waypoints.Length == 0 || currentWaypointIndex >= waypoints.Length) return;
        
        Transform targetWaypoint = waypoints[currentWaypointIndex];
        if (targetWaypoint != null)
        {
            agent.SetDestination(targetWaypoint.position);
            currentState = EnemyState.Walk;
            agent.speed = walkSpeed;
            Debug.Log($"Moving to waypoint {currentWaypointIndex}: {targetWaypoint.position}");
        }
    }

    void OnDrawGizmos()
    {
        // خط الرؤية
        Gizmos.color = currentState == EnemyState.Chase ? Color.red : Color.green;
        if (player != null)
            Gizmos.DrawLine(transform.position + Vector3.up * 1f, player.position);
        
        // مجال الرؤية
        Gizmos.color = new Color(1, 1, 0, 0.3f);
        Vector3 leftBoundary =
            Quaternion.Euler(0, -fovAngle / 2f, 0) * transform.forward * sightDistance;
        Vector3 rightBoundary =
            Quaternion.Euler(0, fovAngle / 2f, 0) * transform.forward * sightDistance;
        Gizmos.DrawRay(transform.position + Vector3.up * 1f, leftBoundary);
        Gizmos.DrawRay(transform.position + Vector3.up * 1f, rightBoundary);
    }
}
