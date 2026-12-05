using ByteDance.PICO.SpatialAdapter;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.EnhancedTouch;
using Touch = UnityEngine.InputSystem.EnhancedTouch.Touch;
using TouchPhase = UnityEngine.InputSystem.TouchPhase;

namespace SpatialStudyRoom
{
    public sealed class StudyPointer : MonoBehaviour
    {
        public StudyRoomView Room;
        public Camera PreviewCamera;
        private StudyHit selected;
        private int pointer;
        private Vector3 startHit;
        private Vector3 startLocal;
        private bool dragged;

        private void OnEnable() => EnhancedTouchSupport.Enable();

        private void OnDisable()
        {
            EnhancedTouchSupport.Disable();
            selected = null;
        }

        private void Update()
        {
            var touches = Touch.activeTouches;
            var receivedCurrent = false;
            for (var i = 0; i < touches.Count; i++)
            {
                var touch = touches[i];
                var state = SpatialInputSupport.GetInputState(touch);
                if (state.phase == TouchPhase.Began && selected == null)
                {
                    var target = state.targetObject;
                    if (target != null && target.TryGetComponent(out StudyHit hit))
                    {
                        Begin(hit, state.interactionId, state.currentPosition);
                        receivedCurrent = true;
                    }
                }
                else if (selected != null && pointer == state.interactionId)
                {
                    receivedCurrent = true;
                    if (state.phase == TouchPhase.Canceled || state.phase == TouchPhase.None) selected = null;
                    else if (state.phase == TouchPhase.Ended) Finish();
                    else if (state.phase == TouchPhase.Moved) Move(state.currentPosition);
                }
            }
            if (selected != null && pointer >= 0 && !receivedCurrent) selected = null;

#if UNITY_EDITOR
            if (touches.Count == 0 && PreviewCamera != null && PreviewCamera.isActiveAndEnabled)
                MousePreview();
#endif
        }

        private void Begin(StudyHit hit, int id, Vector3 point)
        {
            selected = hit;
            pointer = id;
            startHit = point;
            dragged = false;
            if (hit.MoveTarget != null) startLocal = hit.MoveTarget.localPosition;
        }

        private void Move(Vector3 point)
        {
            var displacement = point - startHit;
            if (!dragged && displacement.sqrMagnitude < 0.000144f) return;
            dragged = true;
            var target = selected.MoveTarget;
            if (target == null) return;
            var local = startLocal + target.parent.InverseTransformVector(displacement);
            local.x = Mathf.Clamp(local.x, -0.75f, 0.75f);
            local.y = Mathf.Clamp(local.y, -0.39f, 0.29f);
            var depth = selected.Action == StudyAction.Card ? 0.12f : 0.22f;
            local.z = Mathf.Clamp(local.z, -depth, depth);
            target.localPosition = local;
        }

        private void Finish()
        {
            var hit = selected;
            selected = null;
            if (!dragged) Room.Act(hit.Action, hit.Index);
        }

#if UNITY_EDITOR
        private void MousePreview()
        {
            var mouse = Mouse.current;
            if (mouse == null) return;
            var ray = PreviewCamera.ScreenPointToRay(mouse.position.ReadValue());
            if (selected == null && mouse.leftButton.wasPressedThisFrame &&
                Physics.Raycast(ray, out var impact) && impact.collider.TryGetComponent(out StudyHit hit))
                Begin(hit, -1, impact.point);
            if (selected == null || pointer != -1) return;
            if (mouse.leftButton.wasReleasedThisFrame) Finish();
            else if (mouse.leftButton.isPressed)
            {
                var plane = new Plane(PreviewCamera.transform.forward, startHit);
                if (plane.Raycast(ray, out var distance)) Move(ray.GetPoint(distance));
            }
        }
#endif
    }
}
