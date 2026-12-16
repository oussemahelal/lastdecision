using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace LastDecision.Controls
{
    /// <summary>
    /// An invisible screen area that turns a finger drag into camera look input. It follows only the
    /// pointer that started on it, so a second finger on the move stick does not disturb it.
    /// It draws nothing, so it adds no overdraw.
    /// </summary>
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class TouchLookZone : Graphic, IPointerDownHandler, IDragHandler, IPointerUpHandler
    {
        private const int NoPointer = int.MinValue;

        private int activePointerId = NoPointer;
        private Vector2 pendingDelta;

        public bool IsDragging => activePointerId != NoPointer;

        /// <summary>Returns the drag in screen pixels since the last call and clears it.</summary>
        public Vector2 ConsumeDelta()
        {
            Vector2 delta = pendingDelta;
            pendingDelta = Vector2.zero;
            return delta;
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            // Touches arrive as the left button. Ignoring other mouse buttons keeps a right-drag in the
            // editor (already handled by the Look action) from turning the camera twice.
            if (IsDragging || eventData.button != PointerEventData.InputButton.Left)
                return;

            activePointerId = eventData.pointerId;
            pendingDelta = Vector2.zero;
        }

        public void OnDrag(PointerEventData eventData)
        {
            if (eventData.pointerId == activePointerId)
                pendingDelta += eventData.delta;
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            if (eventData.pointerId == activePointerId)
                activePointerId = NoPointer;
        }

        protected override void OnDisable()
        {
            activePointerId = NoPointer;
            pendingDelta = Vector2.zero;
            base.OnDisable();
        }

        protected override void OnPopulateMesh(VertexHelper vh) => vh.Clear();
    }
}
