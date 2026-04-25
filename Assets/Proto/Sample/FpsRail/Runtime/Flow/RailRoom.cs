using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

namespace Proto.FpsRail
{
    public class RailRoom : MonoBehaviour
    {
        [SerializeField] private string roomId = "Room_01";
        [SerializeField] private List<RailEnemy> enemies = new();

        public UnityEvent OnRoomClear;

        private bool _cleared;
        public bool IsCleared => _cleared;
        public string RoomId => roomId;

        private void Awake()
        {
            foreach (var e in enemies)
            {
                if (e != null) e.OnDeath.AddListener(CheckClear);
            }
        }

        private void CheckClear()
        {
            if (_cleared) return;
            foreach (var e in enemies)
            {
                if (e != null && e.IsAlive) return;
            }
            _cleared = true;
            Debug.Log($"[RailRoom] {roomId} cleared.");
            OnRoomClear?.Invoke();
        }

        public int RemainingCount
        {
            get
            {
                int count = 0;
                foreach (var e in enemies)
                {
                    if (e != null && e.IsAlive) count++;
                }
                return count;
            }
        }
    }
}
