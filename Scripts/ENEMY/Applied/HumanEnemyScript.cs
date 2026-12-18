using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

public class HumanEnemyScript : MonoBehaviour
{
    public float noiseValue;
    public bool idle;
    public bool walking;
    public bool searching;
    bool searchPointSet;
    public bool chasing;
    public bool detected;
    public bool hearing;
    public bool stunned;
    public bool knifed;
    bool alreadyStunned;

    [Header("Ai Stats")]
    //public Animator aiAnim;
    public bool small;
    public bool large;
    public NavMeshAgent agent;
    public int maxHealth;
    public int oldHealth;
    public int newHealth;
    public Transform attackpoint;
    float aiDistance;
    public EnemyBullet enemyProjectile;
    readonly Transform destination;
    public Transform player;
    public float viewRadius;
    [Range(0, 360)]
    public float maxViewRadius;
    public float viewAngle;
    public LayerMask targetMask;
    public LayerMask obstacleMask;
    public Transform playerOBJ;

    public List<Transform> visibleTargets = new List<Transform>();
    public float meshResolution;
    public int edgeResolveIterations;
    public float edgeDstThreshold;
    public MeshFilter viewMeshFilter;
    Mesh viewMesh;
    [HideInInspector]
    public Vector3 playerDirection;
    public PlayerMovement playerM;
    public float meshRes;
    public DetectionLevel levelDetecter;
    public float countDelay = 1f;
    bool alreadyCounted;


    //Patrolling
    [Header("Patrolling")]
    public Vector3 walkPoint;
    bool walkPointSet;
    public float walkPointRange;

    //Attacking
    [Header("Attacking")]
    public float timeBetweenAttacks;
    bool alreadyAttacked;
    public float attackRange;

    //Searching
    [Header("Searching")]
    public float searchDistance;
    public float normalSearchDistance;
    public float crouchSearchDistance;
    public float minSearchTime;
    public float maxSearchTime;
    public float searchSpread;
    public Vector3 searchPoint;


    //Chasing
    [Header("Chasing")]
    public float minChaseTime;
    public float maxChaseTime;
    public float chaseSpeed;

    //Walking
    [Header("Walking")]
    public float walkSpeed;
    public float arrivalTimeout;
    public bool arrived;


    //Idle
    [Header("Idle")]
    public float minIdleTime;
    public float maxIdleTime;
    public float idleTime;

    //Hearing
    [Header("Hearing")]
    public bool deaf;
    public AudioSource playerAudio;
    public float minHearingTime;
    public float maxHearingTime;
    public float hearingTime;

    //stunned
    [Header("Stunned")]
    public float minStunTime;
    public float maxStunTime;
    public float stunTime;
    public float stunCooldown;
    public float knifeStun = 0.5f;



    private void Awake()
    {
        viewMesh = new Mesh
        {
            name = "View Mesh"
        };
        viewMeshFilter.mesh = viewMesh;
        player = GameObject.Find("Player").transform;
        playerM = GameObject.Find("Player").GetComponent<PlayerMovement>();
        playerAudio = GameObject.Find("Player").GetComponent<AudioSource>();
        playerOBJ = GameObject.Find("PlayerObj").GetComponent<Transform>();
        agent = GetComponent<NavMeshAgent>();
        levelDetecter = GameObject.Find("NavMeshHolder").GetComponent<DetectionLevel>();
        walking = true;
        StopCoroutine(nameof(WalkRoutine));
        StartCoroutine(nameof(WalkRoutine));
        detected = false;

        oldHealth = maxHealth;
        newHealth = oldHealth;

        alreadyAttacked = false;
        alreadyStunned = false;
        alreadyCounted = false;
    }

    private void Update()
    {
        playerDirection = (player.position - transform.position).normalized;

        aiDistance = Vector3.Distance(player.position, transform.position);

        if (playerM.crouching == true)
        {
            searchDistance = crouchSearchDistance;
        }
        else
        {
            searchDistance = normalSearchDistance;
        }

        if (searching || levelDetecter.detectionLvl >= 31)
        {
            Searching();
        }
        if (chasing || levelDetecter.detectionLvl >= 71)
        {
            Chasing();
        }
        if (walking && levelDetecter.detectionLvl <= 30)
        {
            Patroling();
        }
        if (stunned)
        {
            agent.speed = 0;
            agent.SetDestination(transform.position);
        }

        Hearing();
    }

    public void DetectPlayer()
    {
        walking = false;
        StopCoroutine(nameof(WalkRoutine));

        idle = false;
        StopCoroutine(nameof(StayIdle));

        searching = true;
        StopCoroutine(nameof(SearchRoutine));
        StartCoroutine(nameof(SearchRoutine));

        RaiseDetectionLevel();
    }

    void LateUpdate()
    {
        DrawFieldOfView();
        FindVisibleTargets();
    }

    void FindVisibleTargets()
    {
        visibleTargets.Clear();
        Collider[] targetsInViewRadius = Physics.OverlapSphere(transform.position, viewRadius, targetMask);

        for (int i = 0; i < targetsInViewRadius.Length; i++)
        {
            Transform target = targetsInViewRadius[i].transform;
            Vector3 dirToTarget = (target.position - transform.position).normalized;

            if (target.CompareTag("Grenade"))
            {
                agent.SetDestination(-target.position);
            }

            if (Vector3.Angle(transform.forward, dirToTarget) < viewAngle / 2)
            {
                float dstToTarget = Vector3.Distance(transform.position, target.position);

                if (!Physics.Raycast(transform.position, dirToTarget, dstToTarget, obstacleMask))
                {
                    if (target.CompareTag("Player"))
                    {
                        visibleTargets.Add(target);
                    }
                }
            }
        }

        if (visibleTargets.Contains(playerOBJ))
        {
            detected = true;
            DetectPlayer();
        }
        else if (!visibleTargets.Contains(playerOBJ))
        {
            detected = false;
        }

        if (newHealth < oldHealth)
        {
            DetectPlayer();
        }
    }

    void DrawFieldOfView()
    {
        int stepCount = Mathf.RoundToInt(viewAngle * meshResolution);
        float stepAngleSize = viewAngle / stepCount;
        List<Vector3> viewPoints = new List<Vector3>();
        ViewCastInfo oldViewCast = new ViewCastInfo();

        for (int i = 0; i <= stepCount; i++)
        {
            float angle = transform.eulerAngles.y - viewAngle / 2 + stepAngleSize * i;
            ViewCastInfo newViewCast = ViewCast(angle);

            if (i > 0)
            {
                bool edgeDstThresholdExceeded = Mathf.Abs(oldViewCast.dst - newViewCast.dst) > edgeDstThreshold;

                if (oldViewCast.hit != newViewCast.hit || (oldViewCast.hit && newViewCast.hit && edgeDstThresholdExceeded))
                {
                    EdgeInfo edge = FindEdge(oldViewCast, newViewCast);

                    if (edge.pointA != Vector3.zero)
                    {
                        viewPoints.Add(edge.pointA);
                    }
                    if (edge.pointB != Vector3.zero)
                    {
                        viewPoints.Add(edge.pointB);
                    }
                }
            }


            viewPoints.Add(newViewCast.point);
            oldViewCast = newViewCast;
        }

        int vertexCount = viewPoints.Count + 1;
        Vector3[] vertices = new Vector3[vertexCount];
        int[] triangles = new int[(vertexCount - 2) * 3];

        vertices[0] = Vector3.zero;
        for (int i = 0; i < vertexCount - 1; i++)
        {
            vertices[i + 1] = transform.InverseTransformPoint(viewPoints[i]);

            if (i < vertexCount - 2)
            {
                triangles[i * 3] = 0;
                triangles[i * 3 + 1] = i + 1;
                triangles[i * 3 + 2] = i + 2;
            }
        }

        viewMesh.Clear();

        viewMesh.vertices = vertices;
        viewMesh.triangles = triangles;
        viewMesh.RecalculateNormals();
    }


    EdgeInfo FindEdge(ViewCastInfo minViewCast, ViewCastInfo maxViewCast)
    {
        float minAngle = minViewCast.angle;
        float maxAngle = maxViewCast.angle;
        Vector3 minPoint = Vector3.zero;
        Vector3 maxPoint = Vector3.zero;

        for (int i = 0; i < edgeResolveIterations; i++)
        {
            float angle = (minAngle + maxAngle) / 2;
            ViewCastInfo newViewCast = ViewCast(angle);

            bool edgeDstThresholdExceeded = Mathf.Abs(minViewCast.dst - newViewCast.dst) > edgeDstThreshold;
            if (newViewCast.hit == minViewCast.hit && !edgeDstThresholdExceeded) {
                minAngle = angle;
                minPoint = newViewCast.point;
            } else {
                maxAngle = angle;
                maxPoint = newViewCast.point;
            }
        }

        return new EdgeInfo(minPoint, maxPoint);
    }

    ViewCastInfo ViewCast(float globalAngle)
    {
        Vector3 dir = DirFromAngle(globalAngle, true);
        RaycastHit hit;

        if (Physics.Raycast(transform.position, dir, out hit, viewRadius, obstacleMask))
        {
            return new ViewCastInfo(true, hit.point, hit.distance, globalAngle);
        } else {
            return new ViewCastInfo(false, transform.position + dir * viewRadius, viewRadius, globalAngle);
        }
    }

    public Vector3 DirFromAngle(float angleInDegrees, bool angleIsGlobal)
    {
        if (!angleIsGlobal)
        {
            angleInDegrees += transform.eulerAngles.y;
        }
        return new Vector3(Mathf.Sin(angleInDegrees * Mathf.Deg2Rad), 0, Mathf.Cos(angleInDegrees * Mathf.Deg2Rad));
    }

    public struct ViewCastInfo
    {
        public bool hit;
        public Vector3 point;
        public float dst;
        public float angle;

        public ViewCastInfo(bool _hit, Vector3 _point, float _dst, float _angle)
        {
            hit = _hit;
            point = _point;
            dst = _dst;
            angle = _angle;
        }
    }

    public struct EdgeInfo
    {
        public Vector3 pointA;
        public Vector3 pointB;

        public EdgeInfo(Vector3 _pointA, Vector3 _pointB)
        {
            pointA = _pointA;
            pointB = _pointB;
        }
    }

    public void Hearing()
    {
        hearing = true;

        if (noiseValue >= 1 && aiDistance < attackRange)
        {
            DetectPlayer();
            StopCoroutine(nameof(HearingRoutine));
            StartCoroutine(nameof(HearingRoutine));
        }

        if (noiseValue >= 2 && aiDistance < searchDistance)
        {
            DetectPlayer();
            StopCoroutine(nameof(HearingRoutine));
            StartCoroutine(nameof(HearingRoutine));
        }

        if (noiseValue >= 3 && aiDistance < viewRadius)
        {
            DetectPlayer();
            StopCoroutine(nameof(HearingRoutine));
            StartCoroutine(nameof(HearingRoutine));
        }

    }

    IEnumerator HearingRoutine()
    {
        hearingTime = Random.Range(minHearingTime, maxHearingTime);
        yield return new WaitForSeconds(hearingTime);

        noiseValue = 0f;
    }

    public void Stun()
    {
        if (!alreadyStunned)
        {
            stunned = true;

            if (knifed)
            {
                stunTime = knifeStun;
            }
            else
            {
                stunTime = Random.Range(minStunTime, maxStunTime);
            }

            StopCoroutine(nameof(StayStunned));
            StartCoroutine(nameof(StayStunned));
            alreadyStunned = true;
        }
    }

    IEnumerator StayStunned()
    {
        yield return new WaitForSeconds(stunTime);

        knifed = false;
        stunned = false;

        if (detected)
        {
            DetectPlayer();
        }
        else if (!detected)
        {
            walking = true;
            StopCoroutine(nameof(WalkRoutine));
            StartCoroutine(nameof(WalkRoutine));

            searching = false;
            StopCoroutine(nameof(SearchRoutine));
            searchPointSet = false;
        }

        Invoke(nameof(ResetStun), stunCooldown);
    }

    void ResetStun()
    {
        alreadyStunned = false;
    }

    IEnumerator StayIdle()
    {
        idleTime = Random.Range(minIdleTime, maxIdleTime);
        agent.SetDestination(transform.position);
        yield return new WaitForSeconds(idleTime);

        walking = true;
        StopCoroutine(nameof(WalkRoutine));
        StartCoroutine(nameof(WalkRoutine));

        idle = false;
    }

    private void Patroling()
    {
        searching = false;
        StopCoroutine(nameof(SearchRoutine));
        searchPointSet = false;

        chasing = false;
        StopCoroutine(nameof(ChaseRoutine));

        agent.speed = walkSpeed;

        //aiAnim.ResetTrigger("sprint");
        //aiAnim.ResetTrigger("idle");
        //aiAnim.ResetTrigger("search");
        //aiAnim.SetTrigger("walk");

        if (!walkPointSet) SearchWalkPoint();

        if (walkPointSet)
        {
            agent.SetDestination(walkPoint);
        }

        Vector3 distanceToWalkPoint = transform.position - walkPoint;

        if (distanceToWalkPoint.magnitude <= agent.stoppingDistance)
        {
            arrived = true;

            walkPointSet = false;
            walking = false;

            idle = true;
            StopCoroutine(nameof(StayIdle));
            StartCoroutine(nameof(StayIdle));

            //aiAnim.ResetTrigger("sprint");
            //aiAnim.ResetTrigger("walk");
            //aiAnim.ResetTrigger("search");
            //aiAnim.SetTrigger("idle");

            agent.speed = 0;
        }
        else
        {
            arrived = false;
        }
    }
    private void SearchWalkPoint()
    {
        //Calculate random point in range
        float randomZ = Random.Range(-walkPointRange, walkPointRange);
        float randomX = Random.Range(-walkPointRange, walkPointRange);

        walkPoint = new Vector3(transform.position.x + randomX, transform.position.y, transform.position.z + randomZ);
        if (Physics.Raycast(walkPoint, -transform.up, 2f, obstacleMask))
            walkPointSet = true;
    }

    private IEnumerator WalkRoutine()
    {
        yield return new WaitForSeconds(arrivalTimeout);

        if (!arrived)
        {
            walkPointSet = false;
        }
    }

    private void Searching()
    {
        walking = false;
        StopCoroutine(nameof(WalkRoutine));

        agent.speed = walkSpeed;

        if (!searchPointSet)
        {
            CalculateSearchPoint();
        }

        if (searchPointSet)
        {
            agent.SetDestination(searchPoint);
        }

        //aiAnim.ResetTrigger("walk");
        //aiAnim.ResetTrigger("idle");
        //aiAnim.ResetTrigger("sprint");
        //aiAnim.SetTrigger("search");

        Vector3 distanceToSearchPoint = transform.position - searchPoint;

        if (distanceToSearchPoint.magnitude <= agent.stoppingDistance && !detected)
        {
            searchPointSet = false;
            searching = false;
            StopCoroutine(nameof(SearchRoutine));

            walking = true;
            StopCoroutine(nameof(WalkRoutine));
            StartCoroutine(nameof(WalkRoutine));

            idle = true;
            StopCoroutine(nameof(StayIdle));
            StartCoroutine(nameof(StayIdle));

            //aiAnim.ResetTrigger("sprint");
            //aiAnim.ResetTrigger("walk");
            //aiAnim.ResetTrigger("search");
            //aiAnim.SetTrigger("idle");

            Debug.Log("Hmmm....I guess nobody's here after all...");

            oldHealth = newHealth;
        }
        else if (distanceToSearchPoint.magnitude <= agent.stoppingDistance && detected)
        {
            idle = false;
            StopCoroutine(nameof(StayIdle)); ;

            searching = false;
            StopCoroutine(nameof(SearchRoutine));
            searchPointSet = false;

            chasing = true;
            StopCoroutine(nameof(ChaseRoutine));
            StartCoroutine(nameof(ChaseRoutine));

            Debug.Log("Hah, found you!");
        }

        if (aiDistance <= searchDistance && detected)
        {
            idle = false;
            StopCoroutine(nameof(StayIdle)); ;

            searching = false;
            StopCoroutine(nameof(SearchRoutine));
            searchPointSet = false;

            chasing = true;
            StopCoroutine(nameof(ChaseRoutine));
            StartCoroutine(nameof(ChaseRoutine));

            Debug.Log("Hah, found you!");
        }
    }
    private void CalculateSearchPoint()
    {
        Vector3 distanceFromSearchToPlayer = searchPoint - player.position;

        //Calculate random point in range of player
        float randomX = Random.Range(-searchSpread, searchSpread);
        float randomZ = Random.Range(-searchSpread, searchSpread);

        float x = playerDirection.x + -randomX;
        float z = playerDirection.z + -randomZ;

        //calculate search point
        searchPoint = new Vector3(player.position.x + x, player.position.y, player.position.z + z);
        if (Physics.Raycast(searchPoint, -transform.up, 2f, obstacleMask) && distanceFromSearchToPlayer.magnitude < 10)
            searchPointSet = true;
    }
    IEnumerator SearchRoutine()
    {
        yield return new WaitForSeconds(Random.Range(minSearchTime, maxSearchTime));

        Debug.Log("I must be getting paranoid.");

        searchPointSet = false;
        searching = false;

        walking = true;
        StopCoroutine(nameof(WalkRoutine));
        StartCoroutine(nameof(WalkRoutine));

        oldHealth = newHealth;
    }

    private void Chasing()
    {
        agent.SetDestination(player.position);
        agent.speed = chaseSpeed;

        //aiAnim.ResetTrigger("walk");
        //aiAnim.ResetTrigger("idle");
        //aiAnim.ResetTrigger("search");
        //aiAnim.SetTrigger("sprint");

        if (aiDistance <= attackRange && detected)
        {
            AttackPlayer();
        }
    }
    IEnumerator ChaseRoutine()
    {
        yield return new WaitForSeconds(Random.Range(minChaseTime, maxChaseTime));

        searchPointSet = false;
        walkPointSet = false;

        oldHealth = newHealth;

        if (!detected)
        {
            StopChase();
            Debug.Log("Hey, where'd you go?");
        }
    }
    public void StopChase()
    {
        chasing = false;
        StopCoroutine(nameof(ChaseRoutine));

        if (!detected)
        {
            walking = true;
            StopCoroutine(nameof(WalkRoutine));
            StartCoroutine(nameof(WalkRoutine));

            searching = false;
            StopCoroutine(nameof(SearchRoutine));
            searchPointSet = false;
        }
        else if (detected)
        {
            DetectPlayer();
        }

        oldHealth = newHealth;
    }

    private void AttackPlayer()
    {
        //Make sure enemy doesn't move
        agent.SetDestination(transform.position);

        transform.LookAt(player);

        if (!alreadyAttacked && !stunned)
        {
            ///attack code here
            Rigidbody rb = Instantiate(enemyProjectile, attackpoint.position, Quaternion.identity).GetComponent<Rigidbody>();

            rb.AddForce(transform.forward * 32f, ForceMode.Impulse);
            rb.AddForce(transform.up * 4f, ForceMode.Impulse);

            alreadyAttacked = true;
            Invoke(nameof(ResetAttack), timeBetweenAttacks);
        }
    }
    private void ResetAttack()
    {
        alreadyAttacked = false;
    }

    public void TakeDamage(int Damage)
    {
        newHealth -= Damage;

        if (newHealth <= 0) Invoke(nameof(DestroyEnemy), 0.5f);
    }

    private void DestroyEnemy()
    {
        if (!detected && !searching && !chasing)
        {
            levelDetecter.SetLevel(10);
        }
        else
        {
            levelDetecter.SetLevel(5);
        }

        Destroy(gameObject);
    }

    public void RaiseDetectionLevel()
    {
        if (!alreadyCounted)
        {
            alreadyCounted = true;
            StartCoroutine(nameof(DetectionLevelCountUp));
        }
    }

    public IEnumerator DetectionLevelCountUp()
    {
        yield return new WaitForSeconds(countDelay);

        if (detected)
        {
            levelDetecter.detectionLvl ++;
            ResetCount();
        }        
        if (!detected)
        {
            StopCountUp();
        }
    }
    public void StopCountUp()
    {
        alreadyCounted = false;
        StopCoroutine(nameof(DetectionLevelCountUp));
    }

    public void ResetCount()
    {
        alreadyCounted = false;
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(transform.position, attackRange);

        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(transform.position, searchDistance);

        Gizmos.color = Color.green;
        Gizmos.DrawWireSphere(transform.position, viewRadius);

        Gizmos.color = Color.white;
        Gizmos.DrawWireSphere(searchPoint, 3f);
    }
}
