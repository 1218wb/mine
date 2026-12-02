using UnityEngine;
using System.Collections;

public class NotificationTest : MonoBehaviour
{
    void Awake()
    {
        Framework.Platform.LocalNotification.ClearNotifications();
    }

    public void OneTime()
    {
		Framework.Platform.LocalNotification.SendNotification(1, 5000, "Title", "Long message text", new Color32(0xff, 0x44, 0x44, 255));
    }

    public void OneTimeBigIcon()
    {
		Framework.Platform.LocalNotification.SendNotification(1, 5000, "Title", "Long message text with big icon", new Color32(0xff, 0x44, 0x44, 255), true, true, true, "app_icon");
    }

    public void OneTimeWithActions()
    {
		Framework.Platform.LocalNotification.Action action1 = new Framework.Platform.LocalNotification.Action("background", "In Background", this);
        action1.Foreground = false;
		Framework.Platform.LocalNotification.Action action2 = new Framework.Platform.LocalNotification.Action("foreground", "In Foreground", this);
		Framework.Platform.LocalNotification.SendNotification(1, 5000, "Title", "Long message text with actions", new Color32(0xff, 0x44, 0x44, 255), true, true, true, null, "boing", "default", action1, action2);
    }

    public void Repeating()
    {
		Framework.Platform.LocalNotification.SendRepeatingNotification(1, 5000, 60000, "Title", "Long message text", new Color32(0xff, 0x44, 0x44, 255));
    }

    public void Stop()
    {
		Framework.Platform.LocalNotification.CancelNotification(1);
    }

    public void OnAction(string identifier)
    {
        Debug.Log("Got action " + identifier);
    }
}
