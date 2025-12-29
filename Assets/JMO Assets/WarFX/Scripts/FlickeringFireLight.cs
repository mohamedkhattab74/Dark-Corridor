using UnityEngine;
public class FlickeringFireLight : MonoBehaviour
{
    [Header("Flickering Settings")]
    public float minIntensity = 0.7f; // أقل سطوع
    public float maxIntensity = 1.5f; // أعلى سطوع
    public float flickerSpeed = 10f;  // سرعة التردد (كلما زادت زادت السرعة)

    [Header("Color Variation (Optional)")]
    public bool changeColor = false; // هل تريد تغيير اللون؟
    public Color minColor = new Color(1f, 0.4f, 0.1f); // برتقالي فاتح
    public Color maxColor = new Color(1f, 0.2f, 0f);   // برتقالي محمر

    private Light fireLight;
    private float baseIntensity;
    private Color baseColor;

    void Start()
    {
        fireLight = GetComponent<Light>();
        if (fireLight == null)
        {
            Debug.LogError("No Light component found on this GameObject!");
            enabled = false;
            return;
        }

        baseIntensity = fireLight.intensity;
        baseColor = fireLight.color;
    }

    void Update()
    {
        // 1. جعل السطوع يتأرجح باستخدام دالة Perlin Noise لحركة طبيعية
        float noise = Mathf.PerlinNoise(Time.time * flickerSpeed, 0f);
        fireLight.intensity = Mathf.Lerp(minIntensity, maxIntensity, noise) * baseIntensity;

        // 2. (اختياري) تغيير اللون بشكل تدريجي
        if (changeColor)
        {
            float colorNoise = Mathf.PerlinNoise(Time.time * flickerSpeed * 0.5f, 10f);
            fireLight.color = Color.Lerp(minColor, maxColor, colorNoise);
        }

        // 3. (اختياري) جعل الضوء يتحرك قليلاً مع الريح
        // transform.localPosition = new Vector3(
        //     Mathf.Sin(Time.time * 2) * 0.02f,
        //     Mathf.Cos(Time.time * 1.7f) * 0.02f,
        //     0
        // );
    }

    // دالة مساعدة لضبط الإعدادات السريعة من الكود
    public void SetFlickerPreset(bool isWildFire)
    {
        if (isWildFire)
        {
            minIntensity = 0.3f;
            maxIntensity = 2.5f;
            flickerSpeed = 15f;
        }
        else // نار هادئة
        {
            minIntensity = 0.8f;
            maxIntensity = 1.3f;
            flickerSpeed = 5f;
        }
    }
}