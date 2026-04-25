using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

namespace Proto.FpsRail
{
    public class RailRoom : MonoBehaviour
    {
        [SerializeField] private string roomId = "Room_01";
        [SerializeField] private CoverSlot entrySlot;
        [SerializeField] private List<RailEnemy> enemies = new();
        [SerializeField] private List<CoverSlot> slots = new();
        [SerializeField] private bool autoFillFromChildren = true;
        [SerializeField] private bool autoLinkSlotsAsNeighbors = true;

        public UnityEvent OnRoomClear;

        private bool _cleared;
        public bool IsCleared => _cleared;
        public string RoomId => roomId;
        public CoverSlot EntrySlot => entrySlot;

        private void Awake()
        {
            if (autoFillFromChildren)
            {
                if (NeedsAutoFill(enemies))
                {
                    enemies.Clear();
                    enemies.AddRange(GetComponentsInChildren<RailEnemy>(true));
                }
                if (NeedsAutoFill(slots))
                {
                    slots.Clear();
                    slots.AddRange(GetComponentsInChildren<CoverSlot>(true));
                }
            }

            if (entrySlot == null && slots.Count > 0) entrySlot = slots[0];

            if (entrySlot == null)
            {
                Debug.LogWarning($"[RailRoom] {roomId}에 CoverSlot이 없습니다! 자동 생성합니다.");
                GameObject slotGo = new GameObject($"{roomId}_AutoSlot");
                slotGo.transform.SetParent(this.transform);
                slotGo.transform.localPosition = new Vector3(0, 1.6f, -3f); // 기본 오프셋
                slotGo.transform.localRotation = Quaternion.identity;
                entrySlot = slotGo.AddComponent<CoverSlot>();
                slots.Add(entrySlot);
            }
            if (autoLinkSlotsAsNeighbors)
            {
                foreach (var slot in slots)
                {
                    if (slot == null) continue;
                    foreach (var other in slots)
                    {
                        if (other == null || other == slot) continue;
                        slot.AddNeighborIfMissing(other);
                    }
                }
            }

            foreach (var e in enemies)
            {
                if (e != null) e.OnDeath.AddListener(CheckClear);
            }

            Debug.Log($"[RailRoom] {roomId} init — enemies:{enemies.Count}, slots:{slots.Count}, entry:{(entrySlot != null ? entrySlot.name : "null")}");
        }

        private static bool NeedsAutoFill<T>(List<T> list) where T : Object
        {
            if (list == null || list.Count == 0) return true;
            foreach (var item in list)
            {
                if (item == null) return true;
            }
            return false;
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
