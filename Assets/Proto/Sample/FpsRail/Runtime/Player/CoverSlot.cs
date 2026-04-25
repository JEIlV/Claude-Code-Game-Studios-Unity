using System.Collections.Generic;
using UnityEngine;

namespace Proto.FpsRail
{
    public class CoverSlot : MonoBehaviour
    {
        [SerializeField] private List<CoverSlot> neighbors = new();

        public IReadOnlyList<CoverSlot> Neighbors => neighbors;
        public Vector3 CameraPosition => transform.position;
        public Quaternion CameraRotation => transform.rotation;

        public void AddNeighborIfMissing(CoverSlot other)
        {
            if (other == null || other == this) return;
            if (neighbors.Contains(other)) return;
            neighbors.Add(other);
        }

        private void OnDrawGizmos()
        {
            Gizmos.color = new Color(0.4f, 0.7f, 1f, 0.9f);
            Gizmos.DrawWireSphere(transform.position, 0.25f);
            Gizmos.DrawRay(transform.position, transform.forward * 0.6f);

            Gizmos.color = new Color(0.4f, 0.7f, 1f, 0.4f);
            foreach (var n in neighbors)
            {
                if (n == null) continue;
                Gizmos.DrawLine(transform.position, n.transform.position);
            }
        }
    }
}
