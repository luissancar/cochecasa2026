using UnityEngine;
using TMPro; // Necesario para usar TextMeshProUGUI

public class CarSpeed : MonoBehaviour
{
    [Header("Referencias")]
    // Rigidbody del coche. De aquí obtendremos la velocidad real del vehículo.
    [SerializeField] private Rigidbody carRigidbody;

    // Texto de la interfaz donde mostraremos la velocidad.
    [SerializeField] private TextMeshProUGUI speedText;

    [Header("Opciones")]
    // Si está activado, la velocidad se mostrará en km/h.
    // Si está desactivado, se mostrará en m/s.
    [SerializeField] private bool showInKmH = true;

    // Esta propiedad podrá ser leída desde otros scripts.
    // La velocidad estará en km/h.
    public float speed { get; private set; }

    private void Reset()
    {
        // Reset se ejecuta al añadir el script o al pulsar Reset en el componente.
        // Intenta asignar automáticamente el Rigidbody del mismo GameObject.
        carRigidbody = GetComponent<Rigidbody>();
    }

    private void Awake()
    {
        // Awake se ejecuta al iniciar la escena.
        // Si no hemos asignado el Rigidbody desde el Inspector,
        // intentamos buscarlo en el mismo GameObject.
        if (carRigidbody == null)
            carRigidbody = GetComponent<Rigidbody>();
    }

    private void Update()
    {
        // Obtenemos la velocidad del Rigidbody.
        // linearVelocity devuelve un Vector3 con la velocidad en X, Y y Z.
        // magnitude convierte ese Vector3 en un solo número: la rapidez total.
        speed = carRigidbody.linearVelocity.magnitude;

        // Si queremos mostrar la velocidad en kilómetros por hora...
        if (showInKmH)
        {
            // Unity trabaja en metros por segundo.
            // Para convertir de m/s a km/h, multiplicamos por 3.6.
            float speedKmH = speed * 3.6f;

            // Mostramos la velocidad sin decimales.
            speedText.text = speedKmH.ToString("0") + " km/h";
        }
        else
        {
            // Mostramos la velocidad en metros por segundo con un decimal.
            speedText.text = speed.ToString("0.0") + " m/s";
        }
    }
}