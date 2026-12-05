using UnityEngine;
using Slot = FamilyPortrait.Environment.RoomDressing.SlotKind;

namespace FamilyPortrait.Editor
{
    internal static partial class ChildhoodInteriorBuilder
    {
        private static void DressRoomStories(string id, Composition c)
        {
            switch (id)
            {
                case "playroom-truck":
                {
                    Transform group = c.Group("Самодельный кукольный театр", 2.98f, 4.94f, -8);
                    c.Put(Slot.Corner, "PuppetBooth", 0, 0, group: group);
                    c.Put(Slot.Surface, "HandmadeMarionettes", -.07f, -.115f, .614f, group: group);
                    break;
                }
                case "televisions-single":
                {
                    Transform group = c.Group("Кассеты с семейными записями", 2.95f, 4.88f, 9);
                    c.Put(Slot.Corner, "TapeEditingConsole", 0, 0, group: group);
                    c.Put(Slot.Surface, "RecordedFamilyTapes", -.19f, -.06f, .922f, 8, group);
                    break;
                }
                case "photo-event":
                {
                    Transform group = c.Group("Вечер семейных слайдов", 2.95f, 4.9f, -6);
                    c.Put(Slot.Corner, "FamilySlideScreen", 0, 0, group: group);
                    c.Put(Slot.Obstacle, "SlideProjectorCart", -.12f, -1.32f, group: group);
                    break;
                }
            }
        }
    }
}
