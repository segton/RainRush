using UnityEngine;
using UnityEngine.InputSystem;
using Unity.Cinemachine;

public class RearViewCameraSwitcher : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private CinemachineCamera playerCamera;
    [SerializeField] private CinemachineCamera rearCamera;

    [Header("Input System")]
    [SerializeField] private InputActionReference backCamAction;

    [Header("Priority")]
    [SerializeField] private int playerPriority = 10;
    [SerializeField] private int rearInactivePriority = 5;
    [SerializeField] private int rearActivePriority = 15;

    private InputAction action;
    private bool rearHeld;

    private void Awake()
    {
        action = backCamAction != null ? backCamAction.action : null;
    }

    private void OnEnable()
    {
        if (action != null)
        {
            action.Enable();
            action.started += OnBackCamStarted;
            action.canceled += OnBackCamCanceled;
        }
    }

    private void Start()
    {
        rearHeld = false;
        ApplyPriorities();
    }

    private void OnDisable()
    {
        if (action != null)
        {
            action.started -= OnBackCamStarted;
            action.canceled -= OnBackCamCanceled;
            action.Disable();
        }

        rearHeld = false;
        ApplyPriorities();
    }

    private void OnBackCamStarted(InputAction.CallbackContext context)
    {
        rearHeld = true;
        ApplyPriorities();
    }

    private void OnBackCamCanceled(InputAction.CallbackContext context)
    {
        rearHeld = false;
        ApplyPriorities();
    }

    private void ApplyPriorities()
    {
        if (playerCamera != null)
            playerCamera.Priority = playerPriority;

        if (rearCamera != null)
            rearCamera.Priority = rearHeld ? rearActivePriority : rearInactivePriority;
    }
}