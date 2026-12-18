using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class WeaponSwitch : MonoBehaviour
{
    public List<Transform> weapons = new List<Transform>();
    public int selectedWeapon = 0;
    public float childCount;

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        SelectWeapon();
    }

    // Update is called once per frame
    void Update()
    {
        int previousSelectedWeapon = selectedWeapon;

        if(Input.GetAxis("Mouse ScrollWheel") > 0f)
        {
            if (selectedWeapon >= transform.childCount - 1)
                selectedWeapon = 0;
            else
                selectedWeapon++;
        }

        if (Input.GetAxis("Mouse ScrollWheel") < 0f)
        {
            if (selectedWeapon <= 0)
                selectedWeapon = transform.childCount -1;
            else 
                selectedWeapon--;
        }

        if (previousSelectedWeapon != selectedWeapon)
        {
            SelectWeapon();
        }

        if(transform.childCount> 1)
        {
            SelectWeapon();
        }
    }

    private void SelectWeapon()
    {
        int i = 0;
        foreach (Transform weapon in transform)
        {
            PickUpController equipper = weapon.GetComponent<PickUpController>();

            GameObject icon = equipper.myIcon;

            if (i == selectedWeapon)
            {
                weapon.gameObject.SetActive(true);
                icon.SetActive(true);
            }
            else
            {
                icon.SetActive(false);
                weapon.gameObject.SetActive(false);
            }

            i++;
        }
    }
}
