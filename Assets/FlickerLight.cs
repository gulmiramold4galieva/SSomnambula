using UnityEngine;

public class FlickerLight : MonoBehaviour
{
    private Light myLight;
    public float minTime = 0.05f;
    public float maxTime = 0.5f;
    private float timer;

    void Start()
    {
        myLight = GetComponent<Light>();
        if (myLight == null)
        {
            Debug.LogError("На объекте нет компонента Light!");
        }
    }

    void Update()
    {
        if (myLight == null) return;

        timer -= Time.deltaTime;

        if (timer <= 0f)
        {
            myLight.enabled = !myLight.enabled;

            if (myLight.enabled)
                timer = Random.Range(minTime, maxTime);
            else
                timer = Random.Range(0.01f, 0.1f);
        }
    }
}





