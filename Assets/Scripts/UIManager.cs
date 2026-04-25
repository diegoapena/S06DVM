using TMPro;
using UnityEngine;

public class UIManager : MonoBehaviour
{
    public static UIManager Instance;

    public TextMeshProUGUI playerHealthText;

    private void Awake()
    {
        Instance = this;
    }

    public void UpdatePlayerHealth(int current, int max)
    {
        playerHealthText.text = $"{current} ";
    }
}
