using UnityEngine;
#if UNITY_EDITOR
using UnityEditor;
#endif
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.InputSystem.XR;

[AddComponentMenu("XR/Updated Tracked Pose Driver (Input System)")]
public class UpdatedTrackedPoseDriverInputSystem : MonoBehaviour
{
    [Header("Transfer")]
    [SerializeField] bool deleteOriginal = true;
    [SerializeField] bool copySettingsFromTrackedPoseDriver;

    void OnValidate()
    {
        if (!copySettingsFromTrackedPoseDriver) return;

        copySettingsFromTrackedPoseDriver = false;

        var original = GetComponent<TrackedPoseDriver>();
        if (original == null) return;

        trackingType = (TrackingType)original.trackingType;
        updateType = (UpdateType)original.updateType;

        ignoreTrackingState = original.ignoreTrackingState;

        positionInput = original.positionInput;
        rotationInput = original.rotationInput;
        trackingStateInput = original.trackingStateInput;

        // delay DestroyImmediate to AFTER OnValidate, as unity doesn't allow DestroyImmediate in OnValidate directly
        if (deleteOriginal)
        {
        #if UNITY_EDITOR
            EditorApplication.delayCall += () =>
            {
                if (original != null)
                    DestroyImmediate(original);
            };
        #endif
        }

        Debug.Log("Transfered the values from the original TrackedPoseDriver to the UpdatedTrackedPoseDriver" + (deleteOriginal ? " and removed the original." : "."));
    }

    public enum TrackingType
    {
        RotationAndPosition,
        RotationOnly,
        PositionOnly
    }
    public enum UpdateType
    {
        UpdateAndBeforeRender,
        Update,
        BeforeRender
    }
    [Header("Tracking")]
    [SerializeField] TrackingType trackingType;
    [SerializeField] UpdateType updateType = UpdateType.UpdateAndBeforeRender;
    [SerializeField] bool ignoreTrackingState;

    [Header("InputActions")]
    [SerializeField] InputActionProperty positionInput;
    [SerializeField] InputActionProperty rotationInput;
    [SerializeField] InputActionProperty trackingStateInput;

    [Header("Offsets")]
    [SerializeField] Vector3 positionOffset;
    [SerializeField] Vector3 rotationOffset;

    Vector3 position;
    Quaternion rotation;

    bool positionValid;
    bool rotationValid;
    bool initialized;

    void OnEnable()
    {
        Bind(positionInput, OnPosition);
        Bind(rotationInput, OnRotation);
        Bind(trackingStateInput, OnTrackingState);
        InputSystem.onAfterUpdate += UpdatePose;
        initialized = false;
    }

    void OnDisable()
    {
        Unbind(positionInput, OnPosition);
        Unbind(rotationInput, OnRotation);
        Unbind(trackingStateInput, OnTrackingState);
        InputSystem.onAfterUpdate -= UpdatePose;
    }

    void Bind(InputActionProperty input, System.Action<InputAction.CallbackContext> callback)
    {
        if (input.action == null) return;
        input.action.performed += callback;
        input.action.canceled += callback;
        if (input.reference == null)
            input.action.Enable();
    }

    void Unbind(InputActionProperty input, System.Action<InputAction.CallbackContext> callback)
    {
        if (input.action == null) return;
        input.action.performed -= callback;
        input.action.canceled -= callback;
        if (input.reference == null)
            input.action.Disable();
    }

    void OnPosition(InputAction.CallbackContext context) => position = context.canceled ? Vector3.zero : context.ReadValue<Vector3>();
    
    void OnRotation(InputAction.CallbackContext context) => rotation = context.canceled ? Quaternion.identity : context.ReadValue<Quaternion>();

    void OnTrackingState(InputAction.CallbackContext context)
    {
        int state = context.canceled ? 0 : context.ReadValue<int>();
        positionValid = (state & 1) != 0;
        rotationValid = (state & 2) != 0;
    }

    void UpdatePose()
    {
        bool beforeRender = InputState.currentUpdateType == InputUpdateType.BeforeRender;

        if (updateType == UpdateType.Update && beforeRender) return;
        if (updateType == UpdateType.BeforeRender && !beforeRender) return;

        if (!initialized)
        {
            position = positionInput.action != null && positionInput.action.enabled
                ? positionInput.action.ReadValue<Vector3>()
                : transform.localPosition;
            rotation = rotationInput.action != null && rotationInput.action.enabled
                ? rotationInput.action.ReadValue<Quaternion>()
                : transform.localRotation;
            initialized = true;
        }

        Vector3 finalPosition = position + rotation * positionOffset;
        Quaternion finalRotation = rotation * Quaternion.Euler(rotationOffset);

        if (ignoreTrackingState)
        {
            positionValid = true;
            rotationValid = true;
        }
        else if (trackingStateInput.action == null)
        {
            positionValid = positionInput.action != null && positionInput.action.enabled;
            rotationValid = rotationInput.action != null && rotationInput.action.enabled;
        }

        switch (trackingType)
        {
            case TrackingType.RotationAndPosition:
                if (positionValid && rotationValid) transform.SetLocalPositionAndRotation(finalPosition, finalRotation);
                else
                {
                    if (positionValid) transform.localPosition = finalPosition;
                    if (rotationValid) transform.localRotation = finalRotation;
                }
                break;

            case TrackingType.PositionOnly:
                if (positionValid) transform.localPosition = finalPosition;
                break;

            case TrackingType.RotationOnly:
                if (rotationValid) transform.localRotation = finalRotation;
                break;
        }
    }
}
