using TMPro;
using UnityEngine;

public class DetectionLevel : MonoBehaviour
{

    public TextMeshProUGUI detectionLevelTXT;
    [Range(0,100)]
    public int detectionLvl;

    private void Update()
    {
        if(detectionLevelTXT != null)
        {
            if(detectionLvl >= 100)
            {
                detectionLevelTXT.SetText("MAX");
            }
            else
            {
                detectionLevelTXT.SetText(detectionLvl + "%");
            }

            if (detectionLvl <= 33)
            {
                detectionLevelTXT.color = Color.green;
            }
            else if (detectionLvl >= 33 && detectionLvl < 66)
            {
                detectionLevelTXT.color = Color.yellow;
            }
            else 
            {
                detectionLevelTXT.color = Color.red;
            }
        }
    }

    public void SetLevel(int lowerAmount)
    {
        detectionLvl -= lowerAmount;
    }
}
