using UnityEngine;
using UnityEngine.InputSystem;

public class CarController : MonoBehaviour
{
    // =========================
    // WHEEL COLLIDERS
    // =========================
    // Estos son los colliders físicos de las ruedas.
    // Son los que realmente hacen que el coche se mueva, gire y frene.
    [Header("Wheel Colliders")]
    public WheelCollider frontLeftWheel;
    public WheelCollider frontRightWheel;
    public WheelCollider rearLeftWheel;
    public WheelCollider rearRightWheel;

    // =========================
    // WHEEL MESHES
    // =========================
    // Estos son los modelos visuales de las ruedas.
    // No hacen física, solo se actualizan para seguir a los WheelCollider.
    [Header("Wheel Meshes")]
    public Transform frontLeftMesh;
    public Transform frontRightMesh;
    public Transform rearLeftMesh;
    public Transform rearRightMesh;

    // =========================
    // CAR SETTINGS
    // =========================
    [Header("Car Settings")]

    // Fuerza del motor al acelerar.
    public float motorForce = 1500f;

    // Fuerza del freno fuerte cuando se pulsa Jump.
    public float brakeForce = 15000f;

    // Ángulo máximo de giro de las ruedas delanteras.
    public float maxSteerAngle = 30f;

    // =========================
    // RIGIDBODY
    // =========================
    [Header("Rigidbody")]

    // Rigidbody del coche.
    // Lo usamos para saber la velocidad y aplicar frenado extra.
    public Rigidbody carRigidbody;

    // =========================
    // FRENADO FUERTE
    // =========================
    [Header("Frenado fuerte")]

    // Multiplicador de velocidad cuando pulsas el freno.
    // Cuanto más bajo, más brusco frena.
    //
    // 0.98 = suave
    // 0.96 = fuerte
    // 0.94 = muy fuerte
    // 0.90 = arcade / muy seco
    public float brakeVelocityMultiplier = 0.94f;

    // Velocidad mínima para aplicar el frenado extra.
    // Evita vibraciones raras cuando el coche está casi parado.
    public float minSpeedForExtraBrake = 0.5f;

    // =========================
    // FRENO AUTOMÁTICO
    // =========================
    [Header("Freno automático al soltar acelerador")]

    // Freno suave que se aplica cuando no estás acelerando.
    // Simula la resistencia del motor, rozamiento, etc.
    public float autoBrakeForce = 800f;

    // Multiplicador de velocidad cuando no aceleras.
    // Cuanto más bajo, antes se para el coche.
    //
    // 0.995 = rueda mucho
    // 0.985 = freno motor normal
    // 0.970 = se para bastante rápido
    public float autoBrakeVelocityMultiplier = 0.985f;

    // Zona muerta del acelerador.
    // Si el input vertical está entre -0.05 y 0.05,
    // consideramos que no estás acelerando.
    public float deadZoneAcceleration = 0.05f;

    // =========================
    // UI
    // =========================
    [Header("UI")]

    // Imagen de STOP que se muestra cuando frenas.
    // Arrastra aquí el objeto Image del Canvas.
    public GameObject imageStop;

    // =========================
    // INPUT SYSTEM
    // =========================

    // Referencia al componente PlayerInput del coche.
    private PlayerInput playerInput;

    // Acción de movimiento.
    // Normalmente devuelve Vector2:
    // X = girar izquierda/derecha
    // Y = acelerar/marcha atrás
    private InputAction moveAction;

    // Acción de freno.
    // Aquí usamos la acción Jump como freno.
    private InputAction brakeAction;

    // Input vertical.
    //  1 = acelerar hacia delante
    // -1 = marcha atrás
    //  0 = no acelerar
    private float accelerationInput;

    // Input horizontal.
    // -1 = izquierda
    //  1 = derecha
    //  0 = recto
    private float steeringInput;

    // Indica si se está pulsando el freno.
    private bool isBraking;

    // Indica si el coche está arrancado.
    // Puede cambiarlo otro script, por ejemplo CarEngineSound.
    public bool arrancado = false;

    // =========================
    // AWAKE
    // =========================
    // Awake se ejecuta antes de Start.
    private void Awake()
    {
        // Buscamos el componente PlayerInput en este mismo GameObject.
        playerInput = GetComponent<PlayerInput>();

        // Si no existe PlayerInput, el coche no podrá leer controles.
        if (playerInput == null)
        {
            Debug.LogError("Falta el componente PlayerInput en el coche.", this);
            enabled = false;
            return;
        }

        // Buscamos la acción Move dentro del Input Actions.
        moveAction = playerInput.actions["Move"];

        // Buscamos la acción Jump dentro del Input Actions.
        // En este juego la usamos como freno.
        brakeAction = playerInput.actions["Jump"];

        // Si no hemos asignado el Rigidbody en el Inspector,
        // intentamos obtenerlo automáticamente.
        if (carRigidbody == null)
        {
            carRigidbody = GetComponent<Rigidbody>();
        }

        // Al empezar, ocultamos la imagen STOP.
        if (imageStop != null)
        {
            imageStop.SetActive(false);
        }
    }

    // =========================
    // UPDATE
    // =========================
    // Update se ejecuta una vez por frame.
    // Aquí leemos input y actualizamos cosas visuales.
    private void Update()
    {
        // Si el coche está apagado, no dejamos conducir.
        if (!arrancado)
        {
            // Ponemos los inputs a cero para que no se queden valores antiguos.
            accelerationInput = 0f;
            steeringInput = 0f;
            isBraking = false;

            // Ocultamos STOP si el coche está apagado.
            MostrarImagenStop();

            // Seguimos actualizando las ruedas visuales.
            UpdateWheelMeshes();

            return;
        }

        // Leemos la acción Move.
        Vector2 moveInput = moveAction.ReadValue<Vector2>();

        // Eje horizontal para girar.
        steeringInput = moveInput.x;

        // Eje vertical para acelerar o ir marcha atrás.
        accelerationInput = moveInput.y;

        // Comprobamos si Jump está pulsado.
        isBraking = brakeAction.IsPressed();

        // Mostramos u ocultamos la imagen STOP.
        MostrarImagenStop();

        // Actualizamos las ruedas visuales.
        UpdateWheelMeshes();
    }

    // =========================
    // FIXED UPDATE
    // =========================
    // FixedUpdate se ejecuta a intervalos fijos.
    // Es el lugar correcto para física.
    private void FixedUpdate()
    {
        // Si falta algún WheelCollider, no continuamos.
        if (!WheelsAssigned())
            return;

        // Si el coche está apagado, no aplicamos motor.
        if (!arrancado)
        {
            StopMotorForce();

            // No frenamos aquí con brakeForce porque si el coche está apagado
            // quizá quieras que pueda quedarse quieto sin bloquear raro.
            ApplyBrakeTorque(0f);

            return;
        }

        // Motor.
        HandleMotor();

        // Dirección.
        HandleSteering();

        // Frenado.
        HandleBraking();
    }

    // =========================
    // UI STOP
    // =========================
    // Muestra u oculta la imagen STOP.
    private void MostrarImagenStop()
    {
        // Si no está asignada, salimos para evitar errores.
        if (imageStop == null)
            return;

        // Se muestra solo mientras se frena.
        imageStop.SetActive(isBraking);
    }

    // =========================
    // COMPROBACIONES
    // =========================
    // Comprueba que todos los WheelCollider estén asignados.
    private bool WheelsAssigned()
    {
        if (frontLeftWheel == null ||
            frontRightWheel == null ||
            rearLeftWheel == null ||
            rearRightWheel == null)
        {
            Debug.LogError("Falta asignar uno o más WheelCollider en: " + gameObject.name, this);
            return false;
        }

        return true;
    }

    // =========================
    // MOTOR
    // =========================
    // Controla la aceleración del coche.
    private void HandleMotor()
    {
        // Si estás frenando, cortamos el motor.
        // Así el coche no acelera y frena a la vez.
        if (isBraking)
        {
            StopMotorForce();
            return;
        }

        // Si no estás acelerando, también cortamos el motor.
        // Esto evita que se quede empujando con valores pequeños.
        if (Mathf.Abs(accelerationInput) < deadZoneAcceleration)
        {
            StopMotorForce();
            return;
        }

        // Calculamos la fuerza del motor.
        float motorTorque = accelerationInput * motorForce;

        // Tracción trasera: solo empujan las ruedas traseras.
        rearLeftWheel.motorTorque = motorTorque;
        rearRightWheel.motorTorque = motorTorque;
    }

    // Quita completamente la fuerza del motor.
    private void StopMotorForce()
    {
        rearLeftWheel.motorTorque = 0f;
        rearRightWheel.motorTorque = 0f;
    }

    // =========================
    // DIRECCIÓN
    // =========================
    // Controla el giro del coche.
    private void HandleSteering()
    {
        // Calculamos el ángulo de giro.
        float steerAngle = steeringInput * maxSteerAngle;

        // Giramos las ruedas delanteras.
        frontLeftWheel.steerAngle = steerAngle;
        frontRightWheel.steerAngle = steerAngle;
    }

    // =========================
    // FRENADO
    // =========================
    // Controla el frenado fuerte y el freno automático.
    private void HandleBraking()
    {
        // Fuerza actual de freno para los WheelCollider.
        float currentBrakeForce = 0f;

        if (isBraking)
        {
            // Freno fuerte cuando pulsas Jump.
            currentBrakeForce = brakeForce;
        }
        else if (Mathf.Abs(accelerationInput) < deadZoneAcceleration)
        {
            // Freno suave automático cuando sueltas el acelerador.
            currentBrakeForce = autoBrakeForce;
        }

        // Aplicamos brakeTorque a las ruedas.
        ApplyBrakeTorque(currentBrakeForce);

        if (isBraking)
        {
            // Frenado extra fuerte con Rigidbody.
            ApplyExtraBrake();
        }
        else if (Mathf.Abs(accelerationInput) < deadZoneAcceleration)
        {
            // Freno motor suave al soltar el acelerador.
            ApplyAutoBrake();
        }
    }

    // Aplica brakeTorque a las cuatro ruedas.
    private void ApplyBrakeTorque(float currentBrakeForce)
    {
        frontLeftWheel.brakeTorque = currentBrakeForce;
        frontRightWheel.brakeTorque = currentBrakeForce;
        rearLeftWheel.brakeTorque = currentBrakeForce;
        rearRightWheel.brakeTorque = currentBrakeForce;
    }

    // Frenado fuerte usando el Rigidbody.
    private void ApplyExtraBrake()
    {
        if (carRigidbody == null)
            return;

        float speed = carRigidbody.linearVelocity.magnitude;

        if (speed < minSpeedForExtraBrake)
        {
            // Si va muy lento, lo paramos del todo.
            carRigidbody.linearVelocity = Vector3.zero;
            carRigidbody.angularVelocity = Vector3.zero;
            return;
        }

        // Reducimos la velocidad varias veces por segundo.
        carRigidbody.linearVelocity *= brakeVelocityMultiplier;
    }

    // Freno automático suave cuando no aceleras.
    private void ApplyAutoBrake()
    {
        if (carRigidbody == null)
            return;

        float speed = carRigidbody.linearVelocity.magnitude;

        if (speed < minSpeedForExtraBrake)
        {
            // Si el coche está casi parado, lo paramos totalmente.
            carRigidbody.linearVelocity = Vector3.zero;
            carRigidbody.angularVelocity = Vector3.zero;
            return;
        }

        // Freno motor suave.
        // Cuanto más bajo sea autoBrakeVelocityMultiplier,
        // antes se detendrá el coche.
        carRigidbody.linearVelocity *= autoBrakeVelocityMultiplier;
    }

    // =========================
    // RUEDAS VISUALES
    // =========================
    // Actualiza la posición y rotación visual de todas las ruedas.
    private void UpdateWheelMeshes()
    {
        UpdateSingleWheel(frontLeftWheel, frontLeftMesh);
        UpdateSingleWheel(frontRightWheel, frontRightMesh);
        UpdateSingleWheel(rearLeftWheel, rearLeftMesh);
        UpdateSingleWheel(rearRightWheel, rearRightMesh);
    }

    // Actualiza una sola rueda visual a partir de su WheelCollider.
    private void UpdateSingleWheel(WheelCollider wheelCollider, Transform wheelMesh)
    {
        // Si falta algo, no hacemos nada.
        if (wheelCollider == null || wheelMesh == null)
            return;

        // Variables donde guardamos la posición y rotación reales.
        Vector3 position;
        Quaternion rotation;

        // Obtenemos la pose física del WheelCollider.
        wheelCollider.GetWorldPose(out position, out rotation);

        // La aplicamos al modelo visual de la rueda.
        wheelMesh.position = position;
        wheelMesh.rotation = rotation;
    }
}
