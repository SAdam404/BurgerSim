using BurgerSim.Core.Events;
using UnityEngine;
using UnityEngine.EventSystems;

namespace BurgerSim.Game.UI.Xml
{
    public sealed class KitchenDropZone : MonoBehaviour, IDropHandler
    {
        public string ZoneId { get; set; } = "unknown";

        public void OnDrop(PointerEventData eventData)
        {
            var dragObject = eventData.pointerDrag;
            if (dragObject == null)
                return;

            var dragItem = dragObject.GetComponent<KitchenDragItem>();
            if (dragItem == null)
                return;

            var arg = new AppEventArg()
                .Add("zone", ZoneId)
                .Add("bunType", dragItem.BunType);

            AppEvents.Publish("ui.kitchen.buns.drop", arg);
        }
    }
}
