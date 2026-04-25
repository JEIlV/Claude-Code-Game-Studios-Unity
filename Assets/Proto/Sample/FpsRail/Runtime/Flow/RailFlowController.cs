using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

namespace Proto.FpsRail
{
    public class RailFlowController : MonoBehaviour
    {
        [SerializeField] private List<RailRoom> rooms = new();
        [SerializeField] private CoverSlotController slotController;
        [SerializeField] private RailCameraMover railMover;
        [SerializeField] private float postClearDelay = 0.5f;
        [SerializeField] private bool autoFillRooms = true;

        public UnityEvent OnAllRoomsCleared;
        public UnityEvent<RailRoom> OnRoomEntered;

        private RailRoom _currentRoom;
        private bool _moving;

        public RailRoom CurrentRoom => _currentRoom;

        private void Awake()
        {
            if (slotController == null) slotController = FindFirstObjectByType<CoverSlotController>();
            if (railMover == null) railMover = FindFirstObjectByType<RailCameraMover>();
            
            if (railMover == null && UnityEngine.Camera.main != null)
            {
                Debug.LogWarning("[RailFlow] RailCameraMover가 씬에 없어 메인 카메라에 자동 추가합니다.");
                railMover = UnityEngine.Camera.main.gameObject.AddComponent<RailCameraMover>();
            }
            if (autoFillRooms && (rooms == null || rooms.Count == 0 || rooms.Contains(null)))
            {
                rooms = new List<RailRoom>(FindObjectsByType<RailRoom>(FindObjectsSortMode.InstanceID));
            }
        }

        private void Start()
        {
            if (rooms.Count > 0)
            {
                _currentRoom = rooms[0]; // 시작 룸 설정
            }

            for (int i = 0; i < rooms.Count; i++)
            {
                if (rooms[i] == null) continue;
                RailRoom r = rooms[i];
                r.OnRoomClear.AddListener(() => OnRoomCleared(r));
                
                // 첫 번째 룸 외의 적들은 시작 시 비활성화
                r.SetEnemiesActive(r == _currentRoom);
            }

            Debug.Log($"[RailFlow] 초기화 완료 — 룸 {rooms.Count}개");
        }

        private void OnRoomCleared(RailRoom room)
        {
            if (_moving) return;
            if (room != _currentRoom) return;

            var nexts = _currentRoom.NextRooms;

            if (nexts == null || nexts.Count == 0)
            {
                Debug.Log("[RailFlow] 모든 룸 클리어 — 스테이지 종료");
                OnAllRoomsCleared?.Invoke();
                return;
            }

            if (nexts.Count == 1)
            {
                StartCoroutine(MoveToNextRoom(nexts[0]));
            }
            else
            {
                var picker = FindFirstObjectByType<BranchPicker>();
                if (picker == null)
                {
                    Debug.LogWarning("[RailFlow] BranchPicker가 씬에 없어 임시로 생성합니다.");
                    picker = new GameObject("BranchPicker").AddComponent<BranchPicker>();
                }
                
                picker.Show(new List<RailRoom>(nexts), selectedRoom => 
                {
                    StartCoroutine(MoveToNextRoom(selectedRoom));
                });
            }
        }

        private IEnumerator MoveToNextRoom(RailRoom nextRoom)
        {
            _moving = true;
            yield return new WaitForSeconds(postClearDelay);

            if (nextRoom == null || nextRoom.EntrySlot == null)
            {
                Debug.LogWarning("[RailFlow] 다음 룸 / entrySlot 비어있음 — 진행 중단");
                _moving = false;
                yield break;
            }

            if (slotController != null) slotController.PauseFollow();

            // Room 전환(이동) 시작 시점에 다음 룸 적 활성화
            nextRoom.SetEnemiesActive(true);

            if (railMover != null)
            {
                _currentRoom = nextRoom;
                railMover.OnArrive.AddListener(OnArrive);
                railMover.MoveTo(nextRoom.EntrySlot.CameraPosition, nextRoom.EntrySlot.CameraRotation);
            }
            else
            {
                _currentRoom = nextRoom;
                OnArrive();
            }
        }

        private void OnArrive()
        {
            if (railMover != null) railMover.OnArrive.RemoveListener(OnArrive);

            if (slotController != null && _currentRoom != null)
            {
                slotController.SetCurrentSlotImmediate(_currentRoom.EntrySlot);
                slotController.ResumeFollow();
            }

            _moving = false;
            Debug.Log($"[RailFlow] 진입 → {_currentRoom?.RoomId}");
            OnRoomEntered?.Invoke(_currentRoom);
        }
    }
}
