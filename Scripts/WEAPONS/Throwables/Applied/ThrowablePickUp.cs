using UnityEngine;

public class ThrowablePickUp : MonoBehaviour
{
    public GameObject player;
    public Throwables thrower;
    public Transform playerPos;
    public GameObject throwable;

    public float pickUpRange;
    public bool isInRange;
    public bool pickUpKeyIsPressed;
    public bool readyToPickup;

    public KeyCode pickUp = KeyCode.E;

    private void Start()
    {
        thrower = player.GetComponent<Throwables>();
    }

    private void Update()
    {
        //check if player is in range and "pickup key" is pressed
        Vector3 distanceToPlayer = playerPos.position - throwable.transform.position;

        if (distanceToPlayer.magnitude <= pickUpRange && Input.GetKeyDown(pickUp) && thrower.totalThrows < thrower.maxThrows)
        {
            PickUp();
        }

        if(distanceToPlayer.magnitude <= pickUpRange)
        {
            isInRange = true;
        }

        if (thrower.totalThrows > thrower.maxThrows)
        {
            readyToPickup = true;
        }

        if (Input.GetKeyDown(pickUp))
        {
            pickUpKeyIsPressed = true;
        }
    }

    private void PickUp()
    {
        thrower.ResetThrows();

        //destroy pickup
        Destroy(throwable, 0.01f);
    }
}
