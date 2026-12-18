using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

public class TurretScript : MonoBehaviour
{
    public bool detected;
    public bool dormant;

    [Header("Ai Stats")]
    //public Animator aiAnim;
    public int maxHealth;
    public int oldHealth;
    public int newHealth;
    public Transform attackpoint;
    float aiDistance;
    public EnemyBullet enemyProjectile;

    //referances
    public Transform player;
    [HideInInspector]
    public Vector3 playerDirection;
    public PlayerMovement playerM;
    public Transform playerOBJ;

    //viewcone stats
    public float viewRadius;
    [Range(0, 360)]
    public float maxViewRadius;
    public float viewAngle;
    public LayerMask targetMask;
    public LayerMask obstacleMask;
    [HideInInspector]
    public List<Transform> visibleTargets = new List<Transform>();
    public float meshResolution;
    public int edgeResolveIterations;
    public float edgeDstThreshold;
    public MeshFilter viewMeshFilter;
    Mesh viewMesh;
    public float meshRes;

    //detection level
    public DetectionLevel levelDetecter;
    public float countDelay = 1f;
    bool alreadyCounted;

    //Attacking
    [Header("Attacking")]
    public float timeBetweenAttacks;
    bool alreadyAttacked;
    public float attackRange;

    private void Awake()
    {
        viewMesh = new Mesh
        {
            name = "View Mesh"
        };
        viewMeshFilter.mesh = viewMesh;
        player = GameObject.Find("Player").transform;
        playerM = GameObject.Find("Player").GetComponent<PlayerMovement>();
        playerOBJ = GameObject.Find("PlayerObj").GetComponent<Transform>();
        levelDetecter = GameObject.Find("NavMeshHolder").GetComponent<DetectionLevel>();
        detected = false;

        oldHealth = maxHealth;
        newHealth = oldHealth;

        alreadyAttacked = false;
        alreadyCounted = false;
    }

    private void Update()
    {
        playerDirection = (player.position - transform.position).normalized;

        aiDistance = Vector3.Distance(player.position, transform.position);

        if (dormant)
        {
            Dormant();
        }
    }

    private void Dormant()
    {
        viewRadius = 0;

        if (newHealth < maxHealth || levelDetecter.detectionLvl >= 31)
        {
            viewRadius = maxViewRadius;

            if (detected)
            {
                DetectPlayer();
            }

            dormant = false;
        }
    }

    public void DetectPlayer()
    {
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
            if (newViewCast.hit == minViewCast.hit && !edgeDstThresholdExceeded)
            {
                minAngle = angle;
                minPoint = newViewCast.point;
            }
            else
            {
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
        }
        else
        {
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

    private void AttackPlayer()
    {
        transform.LookAt(player);

        if (!alreadyAttacked)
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
        if (!detected)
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
            levelDetecter.detectionLvl++;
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

        Gizmos.color = Color.green;
        Gizmos.DrawWireSphere(transform.position, viewRadius);
    }
}
