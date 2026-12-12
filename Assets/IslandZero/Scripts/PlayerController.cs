using UnityEngine;
using UnityEngine.InputSystem;

namespace IslandZero
{
    [RequireComponent(typeof(CharacterController))]
    [RequireComponent(typeof(PlayerInput))]
    public class PlayerController : MonoBehaviour
    {
        [Header("Movement")]
        [SerializeField] float walkSpeed = 5f;
        [SerializeField] float sprintSpeed = 9f;
        [SerializeField] float jumpHeight = 1.8f;
        [SerializeField] float gravity = -20f;
        [SerializeField] float groundCheckDistance = 0.1f;
        [SerializeField] LayerMask groundMask;

        [Header("Mouse Look")]
        [SerializeField] float mouseSensitivity = 1.5f;
        [SerializeField] float minLookAngle = -85f;
        [SerializeField] float maxLookAngle = 85f;

        [Header("References")]
        [SerializeField] Transform cameraTransform;

        CharacterController controller;

        Vector2 moveInput,lookInput;
        bool isSprinting, jumpPressed, interactPressed, isGrounded;
        Vector3 velocity;
        float pitch;
        void Awake(){
            controller=GetComponent<CharacterController>();
            if(!cameraTransform)cameraTransform=GetComponentInChildren<Camera>().transform;
        }
        void Update(){
            if(Time.timeScale==0)return;
            var k=Keyboard.current;
            if(k==null)return;
            moveInput=new Vector2((k.dKey.isPressed?1:0)-(k.aKey.isPressed?1:0),(k.wKey.isPressed?1:0)-(k.sKey.isPressed?1:0));
            lookInput=(Mouse.current?.delta.ReadValue()??Vector2.zero)*.055f;
            isSprinting=k.leftShiftKey.isPressed;
            jumpPressed=k.spaceKey.wasPressedThisFrame;
            interactPressed=k.eKey.wasPressedThisFrame;
            HandleMouseLook();HandleMovement();HandleInteract();
        }
        void HandleMouseLook()
        {
            float yaw = lookInput.x * mouseSensitivity;
            float pitchDelta = -lookInput.y * mouseSensitivity;

            transform.Rotate(0f, yaw, 0f);

            pitch += pitchDelta;
            pitch = Mathf.Clamp(pitch, minLookAngle, maxLookAngle);
            cameraTransform.localRotation = Quaternion.Euler(pitch, 0f, 0f);
        }

        void HandleMovement()
        {
            isGrounded = controller.isGrounded;

            if (isGrounded && velocity.y < 0f)
                velocity.y = -2f;

            float currentSpeed = isSprinting ? sprintSpeed : walkSpeed;
            Vector3 moveDir = transform.right * moveInput.x + transform.forward * moveInput.y;
            moveDir = Vector3.ClampMagnitude(moveDir, 1f);

            

            if (jumpPressed && isGrounded)
            {
                velocity.y = Mathf.Sqrt(jumpHeight * -2f * gravity);
                jumpPressed = false;
            }

            velocity.y += gravity * Time.deltaTime;
            controller.Move((moveDir*currentSpeed + velocity) * Time.deltaTime);
        }

        void HandleInteract()
        {
            if (interactPressed)
            {
                Ray ray = new Ray(cameraTransform.position, cameraTransform.forward);
                if (Physics.Raycast(ray, out RaycastHit hit, 3f))
                {
                    var interactable = hit.collider.GetComponent<IInteractable>();
                    if (interactable != null)
                        interactable.Interact(this);
                }
                interactPressed = false;
            }
        }

        public bool IsGrounded => isGrounded;
        public Transform CameraTransform => cameraTransform;
    }
}
