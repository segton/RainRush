using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerArcadeCarController : ArcadeCarControllerBase
{
    private CarInputActions actions;

    protected override void Awake()
    {
        base.Awake();
        actions = new CarInputActions();
        actions.Driving.Enable(); // Enable here, guaranteed after creation
    }

    private void OnEnable()
    {
        // Re-enable only if Awake has already run (e.g. after SetActive(true) calls)
        actions?.Driving.Enable();
    }

    private void OnDisable()
    {
        actions?.Driving.Disable();
    }

    protected override ArcadeCarInput GetInput()
    {
        return new ArcadeCarInput
        {
            throttle = actions.Driving.Throttle.ReadValue<float>(),
            brake = actions.Driving.Brake.ReadValue<float>(),
            steer = actions.Driving.Steer.ReadValue<float>(),
            boost = actions.Driving.Boost.IsPressed(),
            drift = actions.Driving.Drift.IsPressed(),
            trick = false
        };
    }
}