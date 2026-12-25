using UnityEngine;

public class HintsController : MonoBehaviour
{
    public GameObject hintsPanel;

    public void ToggleHints()
    {
        if (hintsPanel != null)
        {
            hintsPanel.SetActive(!hintsPanel.activeSelf);
        }
    }
}