using UnityEngine;

public class PlayerKnifePickup : MonoBehaviour
{
    public PlayerKnife knifeScript;
    public Rigidbody rb;
    public BoxCollider coll;
    public Transform player, knifeContainer, fpsCam;
    public Animator animator;

    public float pickUpRange;
    public float dropForwardForce, dropUpwardForce;

    public bool equipped;
    public static bool knifeSlotFull;
    public bool knifeSlotIsFull;

    public KeyCode pickUp = KeyCode.E;
    public KeyCode drop = KeyCode.Q;
    public KeyCode drop2 = KeyCode.LeftShift;

    private void Start()
    {
        //setup
        if (!equipped)
        {
            knifeScript.enabled = false;
            rb.isKinematic = false;
            coll.isTrigger = false;
            knifeSlotFull = false;
            animator.enabled = false;
        }

        if (equipped)
        {
            knifeScript.enabled = true;
            rb.isKinematic = true;
            coll.isTrigger = true;
            knifeSlotFull = true;
            animator.enabled = true;
        }
    }

    private void Update()
    {
        //check if player is in range and "pickup key" is pressed
        Vector3 distanceToPlayer = player.position - transform.position;

        if (!equipped && distanceToPlayer.magnitude <= pickUpRange && Input.GetKeyDown(pickUp) && !knifeSlotFull)
        {
            PickUp();
        }

        //Drop if equipped and "Q" is pressed
        if (equipped && Input.GetKeyDown(drop)) Drop();

        knifeSlotIsFull = knifeSlotFull;
    }

    private void PickUp()
    {
        equipped = true;
        knifeSlotFull = true;

        //make Rigidbody kinematic and Box Collider a trigger
        rb.isKinematic = true;
        coll.isTrigger = true;

        //make weapon a child of the camera and move it to default position
        transform.SetParent(knifeContainer);
        transform.localPosition = Vector3.zero;
        transform.localRotation = Quaternion.Euler(Vector3.zero);
        transform.localScale = Vector3.one;

        //enable script
        knifeScript.enabled = true;
        animator.enabled = true;
    }

    private void Drop()
    {
        equipped = false;
        knifeSlotFull = false;

        //make Rigidbody not kinematic and Box Collider not a trigger
        rb.isKinematic = false;
        coll.isTrigger = false;

        //set parent to null
        transform.SetParent(null);

        //gun carries momentum of player
        rb.linearVelocity = player.GetComponent<Rigidbody>().linearVelocity;

        //Addforce
        rb.AddForce(fpsCam.forward * dropForwardForce, ForceMode.Impulse);
        rb.AddForce(fpsCam.up * dropUpwardForce, ForceMode.Impulse);
        //add random rotation
        float random = Random.Range(-1f, 1f);
        rb.AddTorque(new Vector3(random, random, random) * 10);

        //disable script
        knifeScript.enabled = false;
        animator.enabled = false;
    }
}
