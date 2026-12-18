using UnityEngine;

public class PlayerKnife : MonoBehaviour
{
    //knife
    public GameObject knife;

    //knife stats
    public float swingDistance = 3f;
    public float swingDelay = 0.4f;
    public float swingSpeed = 1f;
    public int knifeDamage = 1;
    public int lethalDamage = 500;
    public float spread;

    //bools
    bool attacking, readyToAttack;
    int attackCount;

    //reference
    public KeyCode stabKey = KeyCode.Mouse1;
    public LayerMask attackLayer;
    public Camera cam;
    public RaycastHit hit;

    //graphics
    public GameObject slashMark;
    public Animator animator;

    //animations
    public const string ATTACK1 = "Attack 1";
    public const string ATTACK2 = "Attack 2";
    public const string NOTATTACKING = "Not Attacking";

    string currentAnimationState;

    private void Start()
    {
        attacking = false;
        readyToAttack = true;

    }

    private void Update()
    {
        if (Input.GetKey(stabKey))
        {
            Attack();
        }

        SetAnimations();
    }

    public void Attack()
    {
        if (!readyToAttack || attacking) return;

        readyToAttack = false;
        attacking = true;

        Invoke(nameof(ResetAttack), swingSpeed);
        Invoke(nameof(AttackRaycast), swingDelay);

        if(attackCount == 0)
        {
            ChangeAnimationState(ATTACK1);
            attackCount++;
        }
        else
        {
            ChangeAnimationState(ATTACK2);
            attackCount = 0;
        }
    }

    public void ResetAttack()
    {
        attacking = false;
        readyToAttack = true;
    }

    public void AttackRaycast()
    {
        //Spread
        float x = Random.Range(-spread, spread);
        float y = Random.Range(-spread, spread);

        //Calculate Direction with Spread
        Vector3 direction = cam.transform.forward + new Vector3(x, y, 0);

        //check if ray hits something
        if (Physics.Raycast(cam.transform.position, direction, out hit, swingDistance, attackLayer))
        {            
            if (hit.transform.TryGetComponent(out RobotEnemyScript A))
            {
                if(!A.detected && !A.searching && !A.chasing)
                {
                    A.TakeDamage(knifeDamage + lethalDamage);
                    A.knifed = true;
                    A.Stun();
                }
                else
                {
                    A.TakeDamage(knifeDamage);
                    A.knifed = true;
                    A.Stun();
                }
            }
            else if (hit.transform.TryGetComponent(out HumanEnemyScript B))
            {
                if(!B.detected && !B.searching && !B.chasing)
                {
                    B.TakeDamage(knifeDamage + lethalDamage);
                    B.knifed = true;
                    B.Stun();
                }
                else
                {
                    B.TakeDamage(knifeDamage);
                    B.knifed = true;
                    B.Stun();
                }
            }
        }
        else
        {
            GameObject slash = Instantiate(slashMark, hit.point, Quaternion.identity);
            Destroy(slash, 20f);
        }
    }

    void SetAnimations()
    {
        if (!attacking)
        {
            ChangeAnimationState(NOTATTACKING);
        }
    }

    public void ChangeAnimationState(string newState)
    {
        //Stop the same animation from interrupting with itself
        if (currentAnimationState == newState) return;
        
        //play the animation
        currentAnimationState = newState;
        animator.CrossFadeInFixedTime(currentAnimationState, 0.2f);
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(transform.position, swingDistance);
    }
}
