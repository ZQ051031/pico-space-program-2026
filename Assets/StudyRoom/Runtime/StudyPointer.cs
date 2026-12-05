using ByteDance.PICO.SpatialAdapter;
using SpatialStudyRoom.Core;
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
        public Transform[] Movable;
        private StudyHit selected;
        private int pointer;
        private bool mouseGesture;
        private Vector3 startHit;
        private Vector3 startLocal;
        private Vector3[] home;
        private bool dragged;

        private void Awake()
        {
            home = new Vector3[Movable.Length];
            for (var i = 0; i < Movable.Length; i++) home[i] = Movable[i].localPosition;
        }

        private void OnEnable() => EnhancedTouchSupport.Enable();

        private void OnDisable()
        {
            EnhancedTouchSupport.Disable();
            Cancel();
        }

        private void Update()
        {
            var touches = Touch.activeTouches;
            if (mouseGesture && touches.Count != 0) Cancel();
            var receivedCurrent = false;
            for (var i = 0; i < touches.Count; i++)
            {
                var touch = touches[i];
                var state = SpatialInputSupport.GetInputState(touch);
                if (state.phase == TouchPhase.Began && selected == null)
                {
                    var target = state.targetObject;
                    if (target != null && target.TryGetComponent(out StudyHit hit) && Room.Allows(hit.Action, hit.Index))
                    {
                        Begin(hit, state.interactionId, state.currentPosition, false);
                        receivedCurrent = true;
                    }
                }
                else if (selected != null && pointer == state.interactionId)
                {
                    receivedCurrent = true;
                    if (state.phase == TouchPhase.Canceled || state.phase == TouchPhase.None) Cancel();
                    else if (state.phase == TouchPhase.Ended) Finish(state.currentPosition);
                    else if (state.phase == TouchPhase.Moved) Move(state.currentPosition);
                }
            }
            if (selected != null && !mouseGesture && !receivedCurrent) Cancel();

#if UNITY_EDITOR
            if (touches.Count == 0 && PreviewCamera != null && PreviewCamera.isActiveAndEnabled)
                MousePreview();
            else if (mouseGesture) Cancel();
#endif
        }

        private void Begin(StudyHit hit, int id, Vector3 point, bool fromMouse)
        {
            selected = hit;
            pointer = id;
            mouseGesture = fromMouse;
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
            var card = selected.Action == StudyAction.Card;
            local.y = StudyLayout.ClampDragHeight(local.y, card);
            var depth = card ? 0.12f : 0.22f;
            local.z = Mathf.Clamp(local.z, -depth, depth);
            target.localPosition = local;
        }

        private void Cancel()
        {
            if (selected != null && dragged && selected.MoveTarget != null)
                selected.MoveTarget.localPosition = startLocal;
            selected = null;
            mouseGesture = false;
        }

        private void Finish(Vector3 point)
        {
            Move(point);
            var hit = selected;
            selected = null;
            mouseGesture = false;
            if (dragged) return;
            if (hit.Action == StudyAction.ResetLayout)
            {
                for (var i = 0; i < Movable.Length; i++) Movable[i].localPosition = home[i];
            }
            else if (hit.Action != StudyAction.None) Room.Act(hit.Action, hit.Index);
        }

#if UNITY_EDITOR
        private void MousePreview()
        {
            var mouse = Mouse.current;
            if (mouse == null)
            {
                if (mouseGesture) Cancel();
                return;
            }
            var ray = PreviewCamera.ScreenPointToRay(mouse.position.ReadValue());
            if (selected == null && mouse.leftButton.wasPressedThisFrame &&
                Physics.Raycast(ray, out var impact) && impact.collider.TryGetComponent(out StudyHit hit) &&
                Room.Allows(hit.Action, hit.Index))
                Begin(hit, 0, impact.point, true);
            if (!mouseGesture) return;
            var plane = new Plane(PreviewCamera.transform.forward, startHit);
            if (!plane.Raycast(ray, out var distance)) { Cancel(); return; }
            if (mouse.leftButton.wasReleasedThisFrame) Finish(ray.GetPoint(distance));
            else if (mouse.leftButton.isPressed) Move(ray.GetPoint(distance));
            else Cancel();
        }
#endif
    }
}
