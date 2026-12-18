using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class StickyScript : MonoBehaviour
{
    private Rigidbody rb;

    private bool targetHit;

    public GameObject projectile;

    private void Start()
    {
       rb = GetComponent<Rigidbody>();
    }

    private void OnCollisionEnter(Collision collision)
    {
        //make sure only stick to the first target you hit
        if (targetHit)
            return;
        else 
            targetHit = true;

        //make sure projectile sticks to surface
        rb.isKinematic = true;
        rb.collisionDetectionMode = CollisionDetectionMode.Discrete;
        rb.interpolation = RigidbodyInterpolation.None;

        //make sure projectile moves with target
        projectile.transform.SetParent(collision.transform);
        Debug.Log(projectile.transform.parent.name);
    }
}
