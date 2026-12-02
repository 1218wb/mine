using UnityEngine;
using System.Collections;

public enum GuiEventType
{
	EscapeKey = 1,
}

public class GuiEvent
{
	public GuiEventType type;
	public GuiEvent(GuiEventType type)
	{
		this.type = type;
	}
}

public class EscapeKeyEvent : GuiEvent {
	public EscapeKeyEvent() : base(GuiEventType.EscapeKey)
	{
	}
}

