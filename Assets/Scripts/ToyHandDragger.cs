using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR;
using UnityEngine.XR.Hands;

/// <summary>Lets the user pinch an opened toy and drag it around the snow house.</summary>
public class ToyHandDragger : MonoBehaviour
{
    private const float PinchDistance = 0.050f;
    private const float MaxGrabDistance = 0.45f;

    private XRHandSubsystem _subsystem;
    private readonly List<XRHandSubsystem> _subsystems = new List<XRHandSubsystem>();
    private bool _dragging;
    private Handedness _dragHand;
    private Transform _toy;
    private bool _controllerDrag;
    private XRNode _controllerNode;
    private bool _prevGripLeft;
    private bool _prevGripRight;
    private Vector3 _grabOffset;
    private Quaternion _grabHandRotation = Quaternion.identity;
    private Quaternion _grabToyRotation = Quaternion.identity;

    public bool IsDragging => _dragging;

    private void Update()
    {
        UpdateControllerDrag();
    }

    private void Start()
    {
        SubsystemManager.GetSubsystems(_subsystems);
        foreach (var subsystem in _subsystems)
        {
            if (!subsystem.running) continue;
            _subsystem = subsystem;
            _subsystem.updatedHands += OnUpdatedHands;
            Debug.Log("HAND_DRAG_READY");
            break;
        }
        if (_subsystem == null) Debug.Log("HAND_DRAG_NO_SUBSYSTEM");
    }

    private void OnDestroy()
    {
        if (_subsystem != null) _subsystem.updatedHands -= OnUpdatedHands;
    }

    private void OnUpdatedHands(XRHandSubsystem subsystem,
        XRHandSubsystem.UpdateSuccessFlags flags, XRHandSubsystem.UpdateType type)
    {
        if (type != XRHandSubsystem.UpdateType.Dynamic) return;

        TryHandleHand(subsystem.leftHand, Handedness.Left);
        TryHandleHand(subsystem.rightHand, Handedness.Right);
    }

    private void TryHandleHand(XRHand hand, Handedness handedness)
    {
        if (_controllerDrag) return;
        if (!hand.isTracked) return;
        if (_dragging && handedness != _dragHand) return;

        var thumb = hand.GetJoint(XRHandJointID.ThumbTip);
        var index = hand.GetJoint(XRHandJointID.IndexTip);
        if (!thumb.TryGetPose(out Pose thumbPose) || !index.TryGetPose(out Pose indexPose)) return;

        Vector3 pinchPoint = (thumbPose.position + indexPose.position) * 0.5f;
        bool pinching = Vector3.Distance(thumbPose.position, indexPose.position) < PinchDistance;

        if (!pinching)
        {
            if (_dragging && handedness == _dragHand) EndDrag();
            return;
        }

        if (_dragging)
        {
            _toy.position = ClampToComfort(pinchPoint + _grabOffset);
            _toy.rotation = Quaternion.Inverse(_grabHandRotation) * indexPose.rotation * _grabToyRotation;
            return;
        }

        var nearest = FindNearestOpenToy(pinchPoint, MaxGrabDistance);
        if (nearest == null) return;

        _dragging = true;
        _dragHand = handedness;
        _toy = nearest;
        _grabOffset = _toy.position - pinchPoint;
        _grabHandRotation = indexPose.rotation;
        _grabToyRotation = _toy.rotation;
        SetHeld(true);
        _toy.position = ClampToComfort(pinchPoint + _grabOffset);
        Debug.Log($"HAND_DRAG_START {_toy.name} hand={handedness}");
    }

    private void UpdateControllerDrag()
    {
        bool leftGrip = false;
        bool rightGrip = false;
        bool leftTrigger = false;
        bool rightTrigger = false;
        var leftDevice = InputDevices.GetDeviceAtXRNode(XRNode.LeftHand);
        var rightDevice = InputDevices.GetDeviceAtXRNode(XRNode.RightHand);
        if (leftDevice.isValid)
        {
            leftDevice.TryGetFeatureValue(CommonUsages.gripButton, out leftGrip);
            leftDevice.TryGetFeatureValue(CommonUsages.triggerButton, out leftTrigger);
        }
        if (rightDevice.isValid)
        {
            rightDevice.TryGetFeatureValue(CommonUsages.gripButton, out rightGrip);
            rightDevice.TryGetFeatureValue(CommonUsages.triggerButton, out rightTrigger);
        }
        bool left = leftGrip || leftTrigger;
        bool right = rightGrip || rightTrigger;

        if (_controllerDrag)
        {
            var device = InputDevices.GetDeviceAtXRNode(_controllerNode);
            if (device.isValid && device.TryGetFeatureValue(UnityEngine.XR.CommonUsages.devicePosition, out Vector3 pos) && _toy != null)
            {
                _toy.position = ClampToComfort(pos + _grabOffset);
                if (device.TryGetFeatureValue(UnityEngine.XR.CommonUsages.deviceRotation, out Quaternion rot))
                {
                    _toy.rotation = Quaternion.Inverse(_grabHandRotation) * rot * _grabToyRotation;
                }
            }
            bool held = _controllerNode == XRNode.LeftHand ? left : right;
            if (!held)
            {
                _controllerDrag = false;
                EndDrag();
            }
            _prevGripLeft = left;
            _prevGripRight = right;
            return;
        }

        if (_dragging)
        {
            _prevGripLeft = left;
            _prevGripRight = right;
            return;
        }

        bool leftPressed = left && !_prevGripLeft;
        bool rightPressed = right && !_prevGripRight;
        _prevGripLeft = left;
        _prevGripRight = right;
        if (!leftPressed && !rightPressed) return;

        var node = leftPressed ? XRNode.LeftHand : XRNode.RightHand;
        var controller = InputDevices.GetDeviceAtXRNode(node);
        if (!controller.isValid || !controller.TryGetFeatureValue(UnityEngine.XR.CommonUsages.devicePosition, out Vector3 controllerPos)) return;
        var nearest = FindNearestOpenToy(controllerPos, MaxGrabDistance);
        if (nearest == null) return;

        _controllerDrag = true;
        _controllerNode = node;
        _dragHand = leftPressed ? Handedness.Left : Handedness.Right;
        _dragging = true;
        _toy = nearest;
        _grabOffset = _toy.position - controllerPos;
        _grabHandRotation = controller.TryGetFeatureValue(UnityEngine.XR.CommonUsages.deviceRotation, out Quaternion grabRot)
            ? grabRot
            : Quaternion.identity;
        _grabToyRotation = _toy.rotation;
        SetHeld(true);
        _toy.position = ClampToComfort(controllerPos + _grabOffset);
        Debug.Log($"HAND_DRAG_START {_toy.name} hand=Controller_{_dragHand}");
    }

    private void EndDrag()
    {
        if (!_dragging) return;
        _dragging = false;
        _controllerDrag = false;
        ParkReleasedToy();
        SetHeld(false);
        _toy = null;
        Debug.Log("HAND_DRAG_END");
    }

    /// <summary>
    /// If the toy was dropped right in front of the eyes, move it out of the
    /// gaze line so it cannot hide the tree or the menu behind it.
    /// </summary>
    private void ParkReleasedToy()
    {
        if (_toy == null) return;
        var camera = Camera.main;
        var world = FindFirstObjectByType<ChristmasWorld>();
        if (world != null && world.EyeCamera != null) camera = world.EyeCamera;
        if (camera == null) return;

        var eye = camera.transform.position;
        var offset = _toy.position - eye;
        float distance = offset.magnitude;
        bool tooClose = distance < 0.45f;
        bool blockingGaze = distance < 0.9f && _toy.position.y > eye.y - 0.22f;
        if (!tooClose && !blockingGaze) return;

        var flat = new Vector3(offset.x, 0f, offset.z);
        if (flat.sqrMagnitude < 0.0001f) flat = camera.transform.forward;
        flat.y = 0f;
        flat.Normalize();
        var parked = eye + flat * 0.52f;
        parked.y = eye.y - 0.38f;
        _toy.position = parked;
    }

    /// <summary>Stops the owning gift from re-driving the toy transform while it is held.</summary>
    private void SetHeld(bool held)
    {
        if (_toy == null) return;
        foreach (var gift in Gift.All)
        {
            if (gift.Toy == _toy.gameObject) gift.Held = held;
        }
    }

    private static Transform FindNearestOpenToy(Vector3 point, float maxDistance)
    {
        Transform nearest = null;
        float best = maxDistance;
        foreach (var gift in Gift.All)
        {
            if (!gift.Opened || gift.Toy == null || !gift.Toy.activeInHierarchy) continue;
            float distance = Vector3.Distance(gift.Toy.transform.position, point);
            if (distance < best)
            {
                best = distance;
                nearest = gift.Toy.transform;
            }
        }
        return nearest;
    }

    private static Vector3 ClampToComfort(Vector3 p)
    {
        p.x = Mathf.Clamp(p.x, -0.60f, 0.60f);
        p.y = Mathf.Clamp(p.y, 0.60f, 1.60f);
        p.z = Mathf.Clamp(p.z, 0.20f, 2.00f);
        return p;
    }
}
