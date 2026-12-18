using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using TMPro;

public class ProjectileGunSystem : MonoBehaviour
{
    //bullet 
    public GameObject bullet;
    public Rigidbody bulletRb;

    //bullet force
    public float shootForce, upwardForce;

    //Gun stats
    public float timeBetweenShooting, spread, reloadTime, timeBetweenShots;
    public int magazineSize, bulletsPerTap;
    public bool allowButtonHold;

    int bulletsLeft, bulletsShot;

    public float soundOutput;
    public float soundRange;
    public LayerMask whatIsEnemies;

    //Recoil
    public Rigidbody playerRb;
    public float recoilForce;

    //bools
    bool shooting, readyToShoot, reloading;

    //Reference
    public Camera fpsCam;
    public Transform attackPoint;
    public GameObject player;
    public KeyCode shootKey = KeyCode.Mouse0;
    public AudioSource gunAudio;
    public AudioClip shootSound;
    public int shootVolume;
    public CamShake camShaker;
    public float camShakeDuration, camShakeMagnitude;

    //Graphics
    public GameObject muzzleFlash;
    public TextMeshProUGUI ammunitionDisplay;
    public RectTransform ammunitionBar;
    float yScale;
    float convertNum;

    //bug fixing :D
    public bool allowInvoke = true;

    private void Awake()
    {
        //make sure magazine is full
        bulletsLeft = magazineSize;
        yScale = ammunitionBar.localScale.y;

        convertNum = yScale / bulletsLeft;
        readyToShoot = true;
        bulletRb = bullet.GetComponent<Rigidbody>();
        gunAudio = GetComponent<AudioSource>();
    }

    private void Update()
    {
        MyInput();

        //Set ammo display, if it exists :D
        if (ammunitionDisplay != null)
        {
            ammunitionDisplay.SetText(bulletsLeft / bulletsPerTap + " / " + magazineSize / bulletsPerTap);

            if (bulletsLeft <= 0)
            {
                ammunitionDisplay.color = Color.red;
            }
            else
            {
                ammunitionDisplay.color = Color.white;
            }
        }


        //ammo bar
        Vector3 scale = ammunitionBar.localScale;
        scale.y = convertNum * bulletsLeft;
        ammunitionBar.localScale = scale;
    }
    private void MyInput()
    {
        //Check if allowed to hold down button and take corresponding input
        if (allowButtonHold) shooting = Input.GetKey(shootKey);
        else shooting = Input.GetKeyDown(shootKey);

        //Reloading 
        if (Input.GetKeyDown(KeyCode.R) && bulletsLeft < magazineSize && !reloading) Reload();
        //Reload automatically when trying to shoot without ammo
        if (readyToShoot && shooting && !reloading && bulletsLeft <= 0) Reload();

        //Shooting
        if (readyToShoot && shooting && !reloading && bulletsLeft > 0)
        {
            //Set bullets shot to 0
            bulletsShot = 0;

            Shoot();
        }
    }

    private void Shoot()
    {
        readyToShoot = false;

        //Find the exact hit position using a raycast
        Ray ray = fpsCam.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0)); //Just a ray through the middle of your current view

        //check if ray hits something
        Vector3 targetPoint;
        if (Physics.Raycast(ray, out RaycastHit hit))
            targetPoint = hit.point;
        else
            targetPoint = ray.GetPoint(75); //Just a point far away from the player

        //Calculate direction from attackPoint to targetPoint
        Vector3 directionWithoutSpread = targetPoint - attackPoint.position;

        //Calculate spread
        float x = Random.Range(-spread, spread);
        float y = Random.Range(-spread, spread);

        //Calculate new direction with spread
        Vector3 directionWithSpread = directionWithoutSpread + new Vector3(x, y, 0); //Just add spread to last direction

        //Instantiate bullet/projectile
        GameObject currentBullet = Instantiate(bullet, attackPoint.position, Quaternion.LookRotation(hit.normal)); //store instantiated bullet in currentBullet
        
        //Rotate bullet to shoot direction
        currentBullet.transform.forward = directionWithSpread.normalized;

        //make sure projectile carries player's momentum
        bulletRb.linearVelocity = player.GetComponent<Rigidbody>().linearVelocity;

        //add forces to bullet
        currentBullet.GetComponent<Rigidbody>().AddForce(directionWithSpread.normalized * shootForce, ForceMode.Impulse);
        currentBullet.GetComponent<Rigidbody>().AddForce(fpsCam.transform.up * upwardForce, ForceMode.Impulse);

        //Instantiate muzzle flash, if you have one
        if (muzzleFlash != null)
        {
            GameObject flash = Instantiate(muzzleFlash, attackPoint.position, Quaternion.LookRotation(directionWithoutSpread.normalized));
            Destroy(flash, 0.1f);
        }

        //ShakeCamera
        _ = camShaker.Shake(camShakeDuration, camShakeMagnitude);

        bulletsLeft--;
        bulletsShot++;

        SoundOutput();

        //Invoke resetShot function (if not already invoked), with your timeBetweenShooting
        if (allowInvoke)
        {
            Invoke(nameof(ResetShot), timeBetweenShooting);
            allowInvoke = false;

            //Add recoil to player (should only be called once)
            playerRb.AddForce(-directionWithSpread.normalized * recoilForce, ForceMode.Impulse);
        }

        //if more than one bulletsPerTap make sure to repeat shoot function
        if (bulletsShot < bulletsPerTap && bulletsLeft > 0)
            Invoke(nameof(Shoot), timeBetweenShots);
    }
    private void ResetShot()
    {
        //Allow shooting and invoking again
        readyToShoot = true;
        allowInvoke = true;
    }

    private void Reload()
    {
        reloading = true;
        Invoke(nameof(ReloadFinished), reloadTime); //Invoke ReloadFinished function with your reloadTime as delay
    }
    private void ReloadFinished()
    {
        //Fill magazine
        bulletsLeft = magazineSize;
        reloading = false;
    }

    public void SoundOutput()
    {
        //Check for enemies
        Collider[] enemies = Physics.OverlapSphere(transform.position, soundRange, whatIsEnemies);
        
        for (int i = 0; i < enemies.Length; i++)
        {
            Transform enemy = enemies[i].transform;
            Vector3 dirToEnemy = (enemy.position - transform.position).normalized;
            float dstToEnemy = Vector3.Distance(enemy.position, transform.position);

            if(Physics.Raycast(transform.position, dirToEnemy, dstToEnemy, whatIsEnemies))
            {
                //Get component of enemy and call Take Damage
                if (enemy.TryGetComponent(out StealthShootAI _))
                {
                    enemies[i].GetComponent<StealthShootAI>().noiseValue = soundOutput;                  
                }
            }
        }
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(transform.position, soundRange);
    }
}


