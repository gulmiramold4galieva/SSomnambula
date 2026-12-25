using UnityEngine;

public class LightTest : MonoBehaviour
{
    public Light targetLight;

    void Start()
    {
        if (targetLight == null)
            targetLight = GetComponent<Light>();

        if (targetLight != null)
        {
            targetLight.enabled = true;
            targetLight.type = LightType.Point;
            targetLight.intensity = 5f;
            targetLight.range = 10f;
            targetLight.color = Color.white;
            targetLight.renderMode = LightRenderMode.ForcePixel;
            Debug.Log("Light ON: " + targetLight.name);
        }
        else
        {
            Debug.LogWarning("Light component not found!");
        }
    }
}