using Sirenix.OdinInspector;
using System.Collections;
using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

public class ThirdPersonController : MonoBehaviour
{
    [FoldoutGroup("References")]
    public InputSystem_Actions inputs;
    [FoldoutGroup("References")]
    private CharacterController controller;
    [FoldoutGroup("References")]
    public CinemachineCamera characterCamera;
    [FoldoutGroup("References")]
    public Animator animator;


    [FoldoutGroup("Controller")]
    public float moveSpeed = 5f;
    [FoldoutGroup("Controller")]
    public float rotationSpeed = 200f;
    [FoldoutGroup("Controller")]
    public float verticalVelocity = 0;
    [FoldoutGroup("Controller")]
    public float jumpForce = 10;
    [FoldoutGroup("Controller")]
    public float pushForce = 4;

    [FoldoutGroup("Controller/Dash")]
    private bool IsDashing;
    [FoldoutGroup("Controller/Dash")]
    public float dashForce;
    private bool dashOnCooldown = false;
    [FoldoutGroup("Controller/Dash")]
    public float dashDuration = 0.2f;
    [FoldoutGroup("Controller/Dash")]
    private float dashTimer;
    [FoldoutGroup("Controller/Animator"), SerializeField]
    private CinemachineImpulseSource source;

    [SerializeField] private Vector2 moveInput;



    [FoldoutGroup("WallRun")]
    public float rayLenght;
    [FoldoutGroup("WallRun")]
    public float cameraTitlt = 15;
    [FoldoutGroup("WallRun")]
    public float maxTimeInAir;
    [FoldoutGroup("WallRun")]
    private bool wallJumpOnCooldown = false;
    [FoldoutGroup("WallRun")]
    public float wallJumpCooldownTime = 5f;
    [FoldoutGroup("WallRun")]
    public bool enableWallRun;

    [FoldoutGroup("Vida")]
    public int maxHealth = 100;
    public int currentHealth;

    Vector3 normalDebug;
    Vector3 impactPoint;
    Vector3 crossResult;

    private void Awake()
    {
        inputs = new();
        controller = GetComponent<CharacterController>();

        Cursor.visible = false;
        Cursor.lockState = CursorLockMode.Locked;
    }
    private void OnEnable()
    {
        inputs.Enable();

        inputs.Player.Move.performed += ctx => moveInput = ctx.ReadValue<Vector2>();
        inputs.Player.Move.canceled += ctx => moveInput = Vector2.zero;


        inputs.Player.Jump.performed += OnJump;

        inputs.Player.Sprint.performed += OnDash;
    }
    private void OnDisable()
    {
        inputs.Disable(); 
        inputs.Player.Jump.performed -= OnJump; 
        inputs.Player.Sprint.performed -= OnDash; 
    }
    void Start()
    {
        currentHealth = maxHealth;
        UIManager.Instance.UpdatePlayerHealth(currentHealth, maxHealth);
    }
    void Update()
    {
        EnableWallRun();
        OnMove();
        //OnSimpleMove();
    }
    public void TakeDamage(int amount)
    {
        currentHealth -= amount;
        Debug.Log("Vida actual: " + currentHealth);

        UIManager.Instance.UpdatePlayerHealth(currentHealth, maxHealth);

        if (currentHealth <= 0)
        {
            SceneManager.LoadScene(SceneManager.GetActiveScene().name);
        }
    }


    public void OnMove()
    {
        if (controller == null) return;
        Vector3 cameraForwardDir = characterCamera.transform.forward;
        cameraForwardDir.y = 0;
        cameraForwardDir.Normalize();


        if(moveInput != Vector2.zero)
        {
            Quaternion targetQuaternion = Quaternion.LookRotation(cameraForwardDir);
            //transform.rotation = targetQuaternion;
            transform.rotation = Quaternion.Slerp(
                transform.rotation,
                targetQuaternion,
                rotationSpeed * Time.deltaTime);


        }
        
        Vector3 moveDir;
        if (!enableWallRun)
        {
            moveDir = (cameraForwardDir * moveInput.y + transform.right * moveInput.x) * moveSpeed;
        }
        else
        {
            moveDir = (crossResult * moveInput.y) * moveSpeed;


            
        }

        float magnitud = Mathf.Abs(controller.velocity.magnitude);
        // print(magnitud);
        animator.SetFloat("Speed", magnitud);


        verticalVelocity += Physics.gravity.y * Time.deltaTime;

        if (enableWallRun)
            verticalVelocity = 0;

        if (controller.isGrounded && verticalVelocity < 0)
            verticalVelocity = -2f;


        moveDir.y = verticalVelocity;

        animator.SetBool("Grounded", controller.isGrounded);


        if (IsDashing)
        {
            //->convertir el dash a un barrido por el piso! dash con gravedad integrada omaegoto!
            moveDir = transform.forward * dashForce * (dashTimer / dashDuration);

            dashTimer -= Time.deltaTime;

            if (dashTimer <= 0)
                IsDashing = false;
        }
        controller.Move(moveDir * Time.deltaTime);
    }

    private void OnJump(InputAction.CallbackContext context)
    {
        if (controller == null) return;
        if (enableWallRun && !wallJumpOnCooldown) // Detectar si está en Wall Run y no en cooldown
        {
            PerformWallJump();
            StartCoroutine(WallJumpCooldownCoroutine()); // Inicia la corrutina de cooldown
        }
        else if (controller.isGrounded) // Salto normal
        {
            animator.SetTrigger("Jump");
            source.GenerateImpulse();
            verticalVelocity = jumpForce;
        }
    }
    private void PerformWallJump()
    {
        animator.SetTrigger("WallJump");
        source.GenerateImpulse();
        verticalVelocity = jumpForce; 
        Debug.Log("Wall Jump realizado");
        // Detectamos la pared con raycast lateral
        RaycastHit hit;
        if (Physics.Raycast(transform.position, transform.right, out hit, rayLenght) && hit.collider.CompareTag("Wall"))
        {
            // UN poco de logica el impulspo hacia la izquierda si la pared está a la derecha
            ApplyWallJumpImpulse(-transform.right, hit.normal);
        }
        else if (Physics.Raycast(transform.position, -transform.right, out hit, rayLenght) && hit.collider.CompareTag("Wall"))
        {
            // UN poco de logica el impulspo hacia la derecha si la pared está a la izquierda
            ApplyWallJumpImpulse(transform.right, hit.normal);
        }
    }
    private void ApplyWallJumpImpulse(Vector3 horizontalDirection, Vector3 wallNormal)
    {
        // Aplicar impulso horizontal y vertical
        Vector3 jumpDirection = horizontalDirection + Vector3.up;
        verticalVelocity = jumpForce; // Impulso vertical
        controller.Move(jumpDirection.normalized * jumpForce * Time.deltaTime); // Impulso horizontal

        
        animator.SetTrigger("WallJump");
        source.GenerateImpulse();
        Debug.Log("Wall Jump realizado");
    }

    private IEnumerator WallJumpCooldownCoroutine()
    {
        wallJumpOnCooldown = true; // Activo el cooldown
        yield return new WaitForSeconds(wallJumpCooldownTime); // waitforseconds con el tiempo de cooldown
        wallJumpOnCooldown = false; // booleano que reactica la habilidad de wall jump
    }
    public void OnSimpleMove()
    {
        transform.Rotate(Vector3.up * moveInput.x * rotationSpeed * Time.deltaTime);
        Vector3 moveDir = transform.forward * moveSpeed * moveInput.y;
        controller.SimpleMove(moveDir);
    }
    private void OnControllerColliderHit(ControllerColliderHit hit)
    {


        Vector3 pushDir = (hit.transform.position - transform.position).normalized;

        if (hit.rigidbody != null && hit.rigidbody.linearVelocity == Vector3.zero)
        {
            print(hit.gameObject.name);
            hit.rigidbody.AddForce(pushDir * pushForce, ForceMode.Impulse);
        }
    }
    private void OnDash(InputAction.CallbackContext context)
    {
        if (dashOnCooldown) return; // Si está en cooldown, obiamente no hace nada
        {
            IsDashing = true;
            dashTimer = dashDuration;
            StartCoroutine(DashCooldownCoroutine()); // Inicio la corrutina de cooldown 
        }
    }

    private IEnumerator DashCooldownCoroutine()
    {
        dashOnCooldown = true;
        yield return new WaitForSeconds(5f); // Espera 5 segundos
        dashOnCooldown = false;
    }

    public void EnableWallRun()
    {
       
        RaycastHit hit = default;

        Physics.Raycast(transform.position, transform.right, out RaycastHit hitRight, rayLenght);
        Physics.Raycast(transform.position, -transform.right, out RaycastHit hitLeft, rayLenght);

        
        if (wallJumpOnCooldown)
        {
            characterCamera.Lens.Dutch = 0;
            enableWallRun = false;
            return;
        }

        if (hitRight.collider != null && hitRight.collider.gameObject.tag == "Wall")
        {
            hit = hitRight;
            characterCamera.Lens.Dutch = cameraTitlt;
        }
        else if (hitLeft.collider != null && hitLeft.collider.gameObject.tag == "Wall")
        {
            hit = hitLeft;
            characterCamera.Lens.Dutch = -cameraTitlt;
        }
        else
        {
            characterCamera.Lens.Dutch = 0;
            enableWallRun = false;
        }

        if (hit.collider != null)
        {
            enableWallRun = true;
            Debug.Log("AleluyaR");

            normalDebug = hit.normal;
            impactPoint = hit.point;
            crossResult = Vector3.Cross(normalDebug, transform.up); //+1

            if (Vector3.Dot(crossResult, transform.forward) < 0)
            {
                crossResult *= -1;
            }
        }
    }
    private void OnDrawGizmos()
    {
        Gizmos.color = Color.purple;
        Gizmos.DrawRay(transform.position, transform.right * rayLenght);
        Gizmos.color = Color.navyBlue;
        Gizmos.DrawRay(transform.position, -transform.right * rayLenght);

        Gizmos.color = Color.magenta;
        Gizmos.DrawRay(impactPoint, normalDebug * rayLenght);
        Gizmos.DrawSphere(impactPoint, 0.1f);

        Gizmos.color = Color.orange;
        Gizmos.DrawRay(impactPoint, crossResult * rayLenght);


    }
}
