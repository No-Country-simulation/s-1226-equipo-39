using UnityEngine;

namespace EcoSurvive
{
    public class CameraFollow2D : MonoBehaviour
    {
        public Transform target;
        [Min(0f)] public float smoothSpeed = 8f;
        public Vector3 offset = new Vector3(0f, 0f, -10f);

        private void LateUpdate()
        {
            if (target == null)
                return;

            Vector3 desiredPosition = target.position + offset;
            transform.position = Vector3.Lerp(
                transform.position,
                desiredPosition,
                1f - Mathf.Exp(-smoothSpeed * Time.deltaTime)
            );
        }
    }
}
