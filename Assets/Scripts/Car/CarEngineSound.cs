using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

public class CarEngineSound : MonoBehaviour
{
    [Header("Referencias")]
    // Rigidbody del coche. Lo usamos para saber la velocidad real.
    public Rigidbody carRigidbody;

    // AudioSource que reproduce el sonido del motor.
    public AudioSource engineAudioSource;

    // AudioSource que reproduce arranque  del motor.
    public AudioSource startEngineAudioSource;


    // AudioSource que reproduce el pito.
    public AudioSource pitoAudioSource;


    //
    [Header("Configuración del sonido")]
    // Pitch cuando el coche está parado o casi parado.
    public float minPitch = 0.8f;

    // Pitch cuando el coche va rápido.
    public float maxPitch = 2.0f;

    // Velocidad a la que se alcanza el pitch máximo.
    public float maxSpeed = 50f;

    [Header("Suavizado")]
    // Hace que el cambio de pitch no sea brusco.
    public float pitchSmoothSpeed = 3f;

    public CarController carController;


    private void Awake()
    {
        // Si no has asignado el Rigidbody en el Inspector,
        // intenta buscarlo automáticamente en este GameObject.
        if (carRigidbody == null)
        {
            carRigidbody = GetComponent<Rigidbody>();
        }


    }

    private void Start()
    {
        // Comprobamos que existe el AudioSource.
        if (engineAudioSource == null)
        {
            Debug.LogError("Falta asignar el AudioSource del motor.", this);
            enabled = false;
            return;
        }

        // Comprobamos que existe el Rigidbody.
        if (carRigidbody == null)
        {
            Debug.LogError("Falta asignar el Rigidbody del coche.", this);
            enabled = false;
            return;
        }

        // Hacemos que el sonido se repita en bucle.
        engineAudioSource.loop = true;

        startEngineAudioSource.Stop();
        engineAudioSource.Stop();
        pitoAudioSource.Stop();
    }

    public void OnPito(InputValue value)
    {
        Debug.Log("OnPito");
        if (value.isPressed && !pitoAudioSource.isPlaying)
        {
            pitoAudioSource.Play();
        }
    }


    public void OnArrancar(InputValue value)
    {
        if (value.isPressed)
        {
            carController.arrancado = !carController.arrancado;
            if (carController.arrancado)
            {
               StartCoroutine(SonidoArranqueYMotor());
            }
            else
            {
               engineAudioSource.Stop();
               startEngineAudioSource.Stop();

            }
        }
    }


    private IEnumerator SonidoArranqueYMotor()
    {// Reproducimos el sonido de arranque.
        startEngineAudioSource.Play();

        // Esperamos mientras el sonido de arranque siga sonando.
        yield return new WaitWhile(() => startEngineAudioSource.isPlaying);

        // Cuando termina el arranque, empieza el sonido de motor.
        if (carController.arrancado)
            engineAudioSource.Play();

    }


    private void Update()
    {
        if (!carController.arrancado)
            return;
        UpdateEnginePitch();
    }

    private void UpdateEnginePitch()
    {
        // Obtenemos la velocidad actual del coche.
        float speed = carRigidbody.linearVelocity.magnitude;

        // Convertimos la velocidad en un valor entre 0 y 1.
        // 0 = parado
        // 1 = velocidad máxima definida en maxSpeed
        float speedPercent = Mathf.Clamp01(speed / maxSpeed);

        // Calculamos el pitch deseado según la velocidad.
        float targetPitch = Mathf.Lerp(minPitch, maxPitch, speedPercent);

        // Suavizamos el cambio para que no sea instantáneo.
        engineAudioSource.pitch = Mathf.Lerp(
            engineAudioSource.pitch,
            targetPitch,
            Time.deltaTime * pitchSmoothSpeed
        );
    }
}