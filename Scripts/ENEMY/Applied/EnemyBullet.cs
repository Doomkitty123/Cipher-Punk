using UnityEngine;

public class EnemyBullet : MonoBehaviour
{
    //Assignables
    public Rigidbody rb;
    public GameObject explosionGraphic;
    public LayerMask whatIsPlayer;
    public SphereCollider coll;

    //Stats
    [Range(0f, 1f)]
    public float bounciness;
    public bool useGravity;

    //Damage
    public int explosionDamage;
    public float explosionRange;
    public float explosionForce;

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
        if (collisions > maxCollisions) Explode();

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

        //Check for player
        Collider[] player = Physics.OverlapSphere(transform.position, explosionRange, whatIsPlayer);
        for (int i = 0; i < player.Length; i++)
        {
            //Get component of player and call Take Damage
            player[i].GetComponent<Health>().TakeDamage(explosionDamage);

            //Add explosion force (if player has a rigidbody)
            if (player[i].GetComponent<Rigidbody>())
                player[i].GetComponent<Rigidbody>().AddExplosionForce(explosionForce, transform.position, explosionRange);
        }

        //Add a little delay, just to make sure everything works fine
        Invoke("Delay", 0.05f);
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
        if (coll.CompareTag("Player") && explodeOnTouch)
        {
            Explode();
        }
        else if (explodeOnTouch)
        {
            Explode();
        }
    }

    private void Setup()
    {
        //Create a new Physics Material
        physics_mat = new PhysicsMaterial();
        physics_mat.bounciness = bounciness;
        physics_mat.frictionCombine = PhysicsMaterialCombine.Minimum;
        physics_mat.bounceCombine = PhysicsMaterialCombine.Maximum;
        //Assign material to collider
        coll.GetComponent<SphereCollider>().material = physics_mat;

        rb.useGravity = useGravity;
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(transform.position, explosionRange);
    }
}
