using UnityEngine;

// Sphere motion, and the two sends to the contact patch: speed and impulse.
// LibPdInstance already owns the patch and the bridge. This only calls SendFloat.
//
// Play launches the sphere once. The inspector Launch button throws it again.
// The container keeps the motion.
[RequireComponent(typeof(Rigidbody))]
public class ContactVoice : MonoBehaviour
{
    [SerializeField] LibPdInstance pd;

    [SerializeField] float launchSpeed = 6f;
    [HideInInspector][SerializeField] Vector3 launchDirection = new Vector3(1f, 0.03f, -0.75f);

    [SerializeField] float sendRate = 30f;
    [SerializeField] float maxSpeed = 10f;
    [SerializeField] float fullScaleImpulse = 5f;

    Rigidbody body;
    Vector3 restPosition;
    Quaternion restRotation;

    float sendTimer;
    float lastImpulse;
    float hitSpeed;
    float hitSpeedUntil;
    float logTimer;

    void Awake()
    {
        body = GetComponent<Rigidbody>();
        if (pd == null)
            pd = FindAnyObjectByType<LibPdInstance>();
        body.useGravity = true;
        body.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
        body.linearDamping = 0.04f;
        body.angularDamping = 0.05f;
        restPosition = body.position;
        restRotation = body.rotation;
        ApplyBounce();
    }

    void Start()
    {
        Launch();
    }

    public void Launch()
    {
        if (body == null)
            body = GetComponent<Rigidbody>();

        body.linearVelocity = Vector3.zero;
        body.angularVelocity = Vector3.zero;
        body.position = restPosition;
        body.rotation = restRotation;

        Vector3 heading = launchDirection;
        if (heading.sqrMagnitude < 0.0001f)
            heading = Vector3.right;
        body.linearVelocity = heading.normalized * launchSpeed;
        body.WakeUp();
    }

    void ApplyBounce()
    {
        var bounce = new PhysicsMaterial("ContainerBounce")
        {
            bounciness = 0.8f,
            dynamicFriction = 0.2f,
            staticFriction = 0.2f,
            bounceCombine = PhysicsMaterialCombine.Maximum,
            frictionCombine = PhysicsMaterialCombine.Minimum
        };

        var sphere = GetComponent<SphereCollider>();
        if (sphere != null)
            sphere.sharedMaterial = bounce;

        var container = GameObject.Find("Container");
        if (container == null)
            return;

        var boxes = container.GetComponentsInChildren<BoxCollider>();
        for (int i = 0; i < boxes.Length; i++)
            boxes[i].sharedMaterial = bounce;
    }

    void Update()
    {
        float speed = Time.time < hitSpeedUntil
            ? hitSpeed
            : Mathf.Clamp01(Velocity.magnitude / Mathf.Max(0.001f, maxSpeed));

        logTimer -= Time.deltaTime;
        if (logTimer <= 0f)
        {
            logTimer = 0.25f;
            Vector3 p = transform.position;
           // Debug.Log($"x {p.x:0.00} y {p.y:0.00} z {p.z:0.00} speed {speed:0.00} impulse {lastImpulse:0.00}");
        }

        if (pd == null || !pd.IsLoaded)
            return;

        sendTimer -= Time.deltaTime;
        if (sendTimer > 0f)
            return;
        sendTimer += 1f / Mathf.Max(1f, sendRate);

        //pd.SendFloat("speed", speed);
    }

    void OnCollisionEnter(Collision collision)
    {
        if (pd == null || !pd.IsLoaded)
            return;

        float approach = collision.relativeVelocity.magnitude;
        float speed = Mathf.Clamp01(approach / Mathf.Max(0.001f, maxSpeed));
        float deltaV = collision.impulse.magnitude / Mathf.Max(body.mass, 0.0000001f);
        float impulse = Mathf.Clamp01(deltaV / Mathf.Max(0.001f, fullScaleImpulse));
        if (impulse < 0.02f)
            impulse = speed;
        impulse = Mathf.Sqrt(impulse);
        if (impulse <= 0f)
            return;

        hitSpeed = speed;
        hitSpeedUntil = Time.time + 0.2f;
        lastImpulse = impulse;
        pd.SendFloat("speed", speed);
        pd.SendFloat("impulse", impulse);
    }

    Vector3 Velocity
    {
        get { return body.linearVelocity; }
    }
}
