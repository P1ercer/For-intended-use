using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(Text))]
public class SlamCounter : MonoBehaviour
{
    private Text counterText;

    private void Awake()
    {
        counterText = GetComponent<Text>();
        counterText.alignment = TextAnchor.UpperLeft;
        counterText.fontSize = 24;
        counterText.color = Color.white;
    }

    public void SetRemainingSlams(int remainingSlams)
    {
        if (counterText == null)
        {
            counterText = GetComponent<Text>();
        }

        counterText.text = "Slams: " + Mathf.Max(0, remainingSlams);
    }
}
