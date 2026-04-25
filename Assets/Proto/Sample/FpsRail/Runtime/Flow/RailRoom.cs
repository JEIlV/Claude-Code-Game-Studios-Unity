using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

namespace Proto.FpsRail
{
    public class RailRoom : MonoBehaviour
    {
        [SerializeField] private string roomId = "Room_01";
        [SerializeField] private CoverSlot entrySlot;
        [SerializeField] private List<RailRoom> nextRooms = new();
        [SerializeField] private List<RailEnemy> enemies = new();
        [SerializeField] private List<CoverSlot> slots = new();
        [SerializeField] private bool autoFillFromChildren = true;
        [SerializeField] private bool autoLinkSlotsAsNeighbors = true;

        public UnityEvent OnRoomClear;

        private bool _cleared;
        public bool IsCleared => _cleared;
        public string RoomId => roomId;
        public CoverSlot EntrySlot => entrySlot;
        public IReadOnlyList<RailRoom> NextRooms => nextRooms;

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
                Debug.LogWarning($"[RailRoom] {roomId}에 CoverSlot이 없습니다! A, C, B 3개의 슬롯을 임시로 자동 생성합니다.");
                
                // C (중앙)
                GameObject cGo = new GameObject("CoverSlot_C"); cGo.transform.SetParent(this.transform);
                cGo.transform.localPosition = new Vector3(0, 1.6f, -3f); cGo.transform.localRotation = Quaternion.identity;
                CoverSlot slotC = cGo.AddComponent<CoverSlot>(); slots.Add(slotC);
                
                // A (좌측)
                GameObject aGo = new GameObject("CoverSlot_A"); aGo.transform.SetParent(this.transform);
                aGo.transform.localPosition = new Vector3(-3f, 1.6f, -3f); aGo.transform.localRotation = Quaternion.identity;
                CoverSlot slotA = aGo.AddComponent<CoverSlot>(); slots.Add(slotA);
                
                // B (우측)
                GameObject bGo = new GameObject("CoverSlot_B"); bGo.transform.SetParent(this.transform);
                bGo.transform.localPosition = new Vector3(3f, 1.6f, -3f); bGo.transform.localRotation = Quaternion.identity;
                CoverSlot slotB = bGo.AddComponent<CoverSlot>(); slots.Add(slotB);
                
                entrySlot = slotC; // 기본 진입점은 중앙의 C
            }            if (autoLinkSlotsAsNeighbors)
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

        public void SetEnemiesActive(bool active)
        {
            foreach (var e in enemies)
            {
                if (e != null && e.IsAlive)
                {
                    e.gameObject.SetActive(active);
                }
            }
        }
    }
}
