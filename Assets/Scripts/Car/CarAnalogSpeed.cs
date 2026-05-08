using UnityEngine;

public class CarAnalogSpeed : MonoBehaviour
{

    // en la aguja poner pivot a 0
    [Header("Script que contiene la velocidad")]
    [SerializeField] private CarSpeed carSpeed;

    [Header("Aguja del velocímetro")]
    [SerializeField] private RectTransform needle;

    [Header("Configuración")]
    [SerializeField] private float maxSpeedKmh = 120f;
    [SerializeField] private float minNeedleAngle = 120f;
    [SerializeField] private float maxNeedleAngle = -120f;

    [Header("Sensibilidad")]
    [SerializeField] private float speedMultiplier = 1f;

    private void Update()
    {
        if (carSpeed == null || needle == null)
            return;

        // Leemos la velocidad desde CarSpeed.
        // Si la aguja va lenta, puedes subir speedMultiplier.
        float speed = carSpeed.speed * speedMultiplier;

        // Limitamos la velocidad entre 0 y el máximo del velocímetro.
        float clampedSpeed = Mathf.Clamp(speed, 0f, maxSpeedKmh);

        // Convertimos la velocidad a un valor entre 0 y 1.
        float normalizedSpeed = clampedSpeed / maxSpeedKmh;

        // Calculamos el ángulo según la velocidad.
        float needleAngle = Mathf.Lerp(minNeedleAngle, maxNeedleAngle, normalizedSpeed);

        // Rotamos la aguja.
        needle.localEulerAngles = new Vector3(0f, 0f, needleAngle);
    }
}
