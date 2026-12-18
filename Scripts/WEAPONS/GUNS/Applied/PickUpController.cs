using UnityEngine;

public class PickUpController : MonoBehaviour
{
    public ProjectileGunSystem gunScript;
    public GunSystem bulletHolesScript;
    public Rigidbody rb;
    public BoxCollider coll;
    public Transform player, gunContainer, fpsCam;
    public GameObject myIcon;

    public float pickUpRange;
    public float dropForwardForce, dropUpwardForce;

    public bool equipped;
    public static bool slotFull;
    public static bool slot2Full;
    public bool slotIsFull;
    public bool slotIs2Full;

    public KeyCode pickUp = KeyCode.E;
    public KeyCode drop = KeyCode.Q;

    private void Start()
    {
        //setup
        if (!equipped)
        {
            gunScript.enabled = false;
            bulletHolesScript.enabled = false;
            rb.isKinematic = false;
            coll.isTrigger = false;
            slotFull = false;
            
            if(!slotFull)
            {
                slot2Full = false;
            }    
        }

        if (equipped)
        {
            gunScript.enabled = true;
            bulletHolesScript.enabled = true;
            rb.isKinematic = true;
            coll.isTrigger = true;
            slotFull = true;

            if (slotFull && gunContainer.childCount >= 2)
            {
                slotFull = true;
                slot2Full = true;
            }
            else if (gunContainer.childCount >= 1)
            {
                slotFull = 
                slot2Full = false;
            }           
        }
    }

    private void Update()
    {
        //check if player is in range and "pickup key" is pressed
        Vector3 distanceToPlayer = player.position - transform.position;

        if (!equipped && distanceToPlayer.magnitude <= pickUpRange && Input.GetKeyDown(pickUp) && !slotFull && !slot2Full)
        {
            PickUp();
        }
        else if (!equipped && distanceToPlayer.magnitude <= pickUpRange && Input.GetKeyDown(pickUp) && slotFull && !slot2Full)
        {
            PickUp();
        }

        //Drop if equipped and "Q" is pressed
        if (equipped && Input.GetKeyDown(drop)) Drop();
                
        slotIsFull = slotFull;
        slotIs2Full = slot2Full;

        if (equipped && this.isActiveAndEnabled)
        {
            myIcon.SetActive(true);
        }
        else
        {
            myIcon.SetActive(false);
        }
    }

    private void PickUp()
    {
        equipped = true;
        slotFull = true;

        //make Rigidbody kinematic and Box Collider a trigger
        rb.isKinematic = true;
        coll.isTrigger = true;

        //make weapon a child of the camera and move it to default position
        transform.SetParent(gunContainer);
        transform.localPosition = Vector3.zero;
        transform.localRotation = Quaternion.Euler(Vector3.zero);
        transform.localScale = Vector3.one;

        //enable scripts
        gunScript.enabled = true;
        bulletHolesScript.enabled = true;

        if (gunContainer.childCount < 2)
        {
            slot2Full = false;
        }
        else if (gunContainer.childCount >= 2)
        {
            slot2Full = true;
            slotFull = true;
        }

    }

    private void Drop()
    {
        equipped = false;
        slot2Full = false;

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

        //disable scripts
        gunScript.enabled = false;
        bulletHolesScript.enabled = false;

        if (gunContainer.childCount <= 0)
        {
            slotFull = false;
            slot2Full = false;
        }
        else if (gunContainer.childCount > 0)
        {
            slotFull = true;
        }
    }
}
