using System.Collections;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using UnityEngine;

public class CustomBullet : MonoBehaviour
{
    //Assignables
    public Rigidbody rb;
    public GameObject explosionGraphic;
    public LayerMask whatIsEnemies;
    public CapsuleCollider coll;
    [HideInInspector]
    public List<Transform> hitEnemies = new List<Transform>();

    //Stats
    [Range(0f, 1f)]
    public float bounciness;
    public bool useGravity;
    public bool stunsLargeEnemies;
    public bool stunsSmallEnemies;

    //Damage
    public int humanDamage;
    public int robotDamage;

    public int explosionDamage;

    public float explosionRange;
    public float explosionForce;
    public float timeToExplode;

    public float explosionNoise;
    public float explosionNoiseRange;

    //Lifetime
    public int maxCollisions;
    public float maxLifetime;
    public bool explodeOnTouch = true;

    int collisions;
    PhysicsMaterial physics_mat;

    private void Start()
    {
        Setup();
    }

    private void Update()
    {
        //when to explode
        if (collisions > maxCollisions)
        {
            Invoke(nameof(Explode), timeToExplode);
        }

        //Count down lifetime
        maxLifetime -= Time.deltaTime;
        if (maxLifetime <= 0) Explode();
    }

    private void Explode()
    {
        //Instatiate explosion
        if (explosionGraphic != null)
        {
            GameObject explosion = Instantiate(explosionGraphic, transform.position, Quaternion.identity);
            Destroy(explosion, 1f);
        }

        //Check for enemies
        hitEnemies.Clear();
        Collider[] enemies = Physics.OverlapSphere(transform.position, explosionRange, whatIsEnemies);

        for (int i = 0; i < enemies.Length; i++)
        {
            Transform enemy = enemies[i].transform;
            Vector3 dirToTarget = (enemy.position - transform.position).normalized;

            if( Physics.Raycast(transform.position, dirToTarget, explosionRange, whatIsEnemies))
            {
                hitEnemies.Add(enemy);
            }


            foreach (Transform enemyHit in hitEnemies)
            {
                if (enemyHit.TryGetComponent(out RobotEnemyScript A))
                {
                    A.TakeDamage(robotDamage);

                    if (A.small && stunsSmallEnemies)
                    {
                        A.Stun();
                    }
                    if (A.large && stunsLargeEnemies)
                    {
                        A.Stun();
                    }
                }

                if (enemyHit.TryGetComponent(out HumanEnemyScript B))
                {
                    B.TakeDamage(humanDamage);

                    if (B.small && stunsSmallEnemies)
                    {
                        B.Stun();
                    }
                    if (B.large && stunsLargeEnemies)
                    {
                        B.Stun();
                    }
                }
            }

            //Add explosion force (if enemy has a rigidbody)
            if (enemies[i].GetComponent<Rigidbody>())
                enemies[i].GetComponent<Rigidbody>().AddExplosionForce(explosionForce, transform.position, explosionRange);
        }

        //Add a little delay, just to make sure everything works fine
        Invoke(nameof(Delay), 0.05f);
    }

    private void Delay()
    {
        Destroy(gameObject);
    }

    private void OnCollisionEnter(Collision collision)
    {
        //Count up collisions
        collisions++;

        //Explode if bullet hits an enemy directly and explodeOnTouch is activated
        if (coll.CompareTag("Enemy") && explodeOnTouch)
        {
            Explode();
            Debug.Log("Hit!!!");
        }
        else if (explodeOnTouch)
        {
            Explode();
        }
    }

    private void Setup()
    {
        //Create a new Physics Material
        physics_mat = new PhysicsMaterial
        {
            bounciness = bounciness,
            frictionCombine = PhysicsMaterialCombine.Minimum,
            bounceCombine = PhysicsMaterialCombine.Maximum
        };
        //Assign material to collider
        coll.GetComponent<CapsuleCollider>().material = physics_mat;

        rb.useGravity = useGravity;
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(transform.position, explosionRange);

        Gizmos.color = Color.green;
        Gizmos.DrawWireSphere(transform.position, explosionNoiseRange);
    }
}
