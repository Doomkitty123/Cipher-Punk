using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;

public class ShootingAi : MonoBehaviour
{ 
    public bool idle;
    public bool walking;
    public bool detected;
    public bool searching;
    public bool chasing;

    [Header("Ai Stats")]
    //public Animator aiAnim;
    public NavMeshAgent agent;
    public float health;
    public Transform attackpoint;
    float aiDistance;
    public EnemyBullet enemyProjectile;
    readonly Transform destination;

    [Header("References")]
    public Transform player;
    public LayerMask whatIsGround, whatIsPlayer;
    public Vector3 playerDirection;
    public PlayerMovement playerM;
    
    [Header("Raycast")]
    public Vector3 rayCastOffset;
    public RaycastHit hit;
    
    //Patrolling
    [Header("Patrolling")]
    public Vector3 walkPoint;
    bool walkPointSet;
    public float walkPointRange;
    public float detectionDistance;

    //Attacking
    [Header("Attacking")]
    public float timeBetweenAttacks;
    bool alreadyAttacked;
    public float attackRange;

    //Searching
    [Header("Searching")]
    public float searchDistance;
    public float minSearchTime;
    public float maxSearchTime;
    public float searchSpread;
    bool searchPointSet;
    public Vector3 searchPoint;


    //Chasing
    [Header("Chasing")]
    public float minChaseTime;
    public float maxChaseTime;
    public float chaseSpeed;

    //Walking
    [Header("Walking")]
    public float walkSpeed;


    //Idle
    [Header("Idle")]
    public float minIdleTime;
    public float maxIdleTime;
    public float idleTime;


    private void Awake()
    {
        player = GameObject.Find("Player").transform;
        playerM = GameObject.Find("Player").GetComponent<PlayerMovement>();
        agent = GetComponent<NavMeshAgent>();
        walking = true;
    }
    
    private void Update()
    {
        Vector3 direction = (player.position - transform.position).normalized;

        playerDirection = (player.position - transform.position).normalized;
        
        aiDistance = Vector3.Distance(player.position, this.transform.position);

        if (Physics.Raycast(transform.position + rayCastOffset, direction, out hit, detectionDistance, whatIsPlayer))
        {
            if (hit.collider.gameObject.CompareTag("Player"))
            {
                walking = false;
                StopCoroutine(nameof(StayIdle));
                StopCoroutine(nameof(SearchRoutine));
                StartCoroutine(nameof(SearchRoutine));
                searching = true;
                detected = true;
            }
            else
            {
                detected = false;
            }
        }

        if(playerM.crouching == true) 
        {
            detectionDistance /= 2f;
            searchDistance /=  2f;
            attackRange /= 2f;
        }

        if (searching == true)
        {
            Searching();
        }
        if (chasing == true)
        {
            Chasing();
        }
        if (walking == true)
        {
            Patroling();
        }  
    }

    IEnumerator StayIdle()
    {
        idleTime = Random.Range(minIdleTime, maxIdleTime);
        agent.SetDestination(transform.position);
        yield return new WaitForSeconds(idleTime);
        
        walking = true;
        idle = false;
    }

    private void Patroling()
    {
        searching = false;
        chasing = false;
        idle = false;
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

        if (distanceToWalkPoint.magnitude < 1f)
        {    
            walkPointSet = false;

            walking = false;
            idle = true;

            //aiAnim.ResetTrigger("sprint");
            //aiAnim.ResetTrigger("walk");
            //aiAnim.ResetTrigger("search");
            //aiAnim.SetTrigger("idle");

            agent.speed = 0;

            StopCoroutine(nameof(StayIdle));
            StartCoroutine(nameof(StayIdle));
        }
    }
    private void SearchWalkPoint()
    {
        //Calculate random point in range
        float randomZ = Random.Range(-walkPointRange, walkPointRange);
        float randomX = Random.Range(-walkPointRange, walkPointRange);

        walkPoint = new Vector3(transform.position.x + randomX, transform.position.y, transform.position.z + randomZ);
        if (Physics.Raycast(walkPoint, -transform.up, 2f, whatIsGround))
            walkPointSet = true;
    }

    private void Searching()
    {
        walking = false;
        idle = false;

        agent.speed = walkSpeed;
        
        if (!searchPointSet) CalculateSearchPoint();

        if (searchPointSet)
        {
            agent.SetDestination(searchPoint);
        }
        
        
        //aiAnim.ResetTrigger("walk");
        //aiAnim.ResetTrigger("idle");
        //aiAnim.ResetTrigger("sprint");
        //aiAnim.SetTrigger("search");

        Vector3 distanceToSearchPoint = transform.position - searchPoint;

        if (distanceToSearchPoint.magnitude < 1f)
        {    
            searchPointSet = false;

            walking = false;
            idle = true;

            //aiAnim.ResetTrigger("sprint");
            //aiAnim.ResetTrigger("walk");
            //aiAnim.ResetTrigger("search");
            //aiAnim.SetTrigger("idle");

            agent.speed = 0;

            StopCoroutine(nameof(StayIdle));
            StartCoroutine(nameof(StayIdle));
        }

        if (aiDistance <= searchDistance && detected)
        {
            StopCoroutine(nameof(StayIdle));
            StopCoroutine(nameof(SearchRoutine));
            StopCoroutine(nameof(ChaseRoutine));
            StartCoroutine(nameof(ChaseRoutine));

            chasing = true;
            searching = false;
        }
    }
    private void CalculateSearchPoint()
    {

        //Calculate random point in range of player
        float randomX = Random.Range(-searchSpread, searchSpread);
        float randomZ = Random.Range(-searchSpread, searchSpread);

        float x = playerDirection.x - randomX;
        float z = playerDirection.z - randomZ;

        //calculate search point
        searchPoint = new Vector3(transform.position.x + x, transform.position.y, transform.position.z + z);
        if (Physics.Raycast(searchPoint, -transform.up, 2f, whatIsGround))
           searchPointSet = true;
    }
    IEnumerator SearchRoutine()
    {
        yield return new WaitForSeconds(Random.Range(minSearchTime, maxSearchTime));

        searching = false;
        walking = true;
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

        if(!detected)
        {
            StopChase();
        }
    }
    public void StopChase()
    {
        chasing = false;

        if(!detected)
        {
            walking = true;
            searching = false;
        }
        else if(detected)
        {
            searching = true;
            walking = false;
        }

        StopCoroutine(nameof(ChaseRoutine));
    }

    private void AttackPlayer()
    {
        //Make sure enemy doesn't move
        agent.SetDestination(transform.position);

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

    public void TakeDamage (int Damage)
    {
        health -= Damage;

        if (health <= 0) Invoke(nameof(DestroyEnemy), 0.5f);
    }
    private void DestroyEnemy()
    {
        Destroy(gameObject);
    }

    private void OnDrawGizmos()
    {
        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(transform.position, attackRange);
        
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(transform.position, searchDistance);

        Gizmos.color = Color.green;
        Gizmos.DrawWireSphere(transform.position, detectionDistance);

        Gizmos.color = Color.black;
        Gizmos.DrawWireSphere(searchPoint, 1f);

        Gizmos.color = Color.red;
        Gizmos.DrawRay(transform.position, player.position);

    }
}
