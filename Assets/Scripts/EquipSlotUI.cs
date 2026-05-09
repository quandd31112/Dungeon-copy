// using UnityEngine;
// using UnityEngine.UI;

// public class EquipSlotUI : MonoBehaviour
// {
//     public EquipmentSlot slotType;
//     public Button button;

//     private GameFlowController controller;

//     public void Init(GameFlowController ctrl)
//     {
//         controller = ctrl;
//         button.onClick.RemoveAllListeners();
//         button.onClick.AddListener(OnClick);
//     }

//     private void OnClick()
//     {
//         if (controller != null)
//         {
//             controller.UnequipSlot(slotType);
//         }
//     }
// }