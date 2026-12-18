using UnityEngine;
using TMPro;

public class Health : MonoBehaviour
{
    public float playerHealth;
    public float totalHealth;
    public TextMeshProUGUI healthDisplay;
    public GameObject player;
    public RectTransform healthBar;
    
    float xScale;
    float convertNum;

    private void Start()
    {
        playerHealth = totalHealth;

        xScale = healthBar.localScale.x;

        convertNum = xScale / playerHealth;
    }

    // Update is called once per frame
    void Update()
    {
        //SetText
        if (healthDisplay != null)
            healthDisplay.SetText("Health: " + playerHealth);

        //healthbar
        Vector3 scale = healthBar.localScale;
        scale.x = convertNum * playerHealth;
        healthBar.localScale = scale;
    }
    public void TakeDamage(int Damage)
    {
        playerHealth -= Damage;

        if (playerHealth <= 0) Invoke(nameof(DestroyPlayer), 0.5f);
    }

    private void DestroyPlayer()
    {
        Destroy(player);
    }
}
