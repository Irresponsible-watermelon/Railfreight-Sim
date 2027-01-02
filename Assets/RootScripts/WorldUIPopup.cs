using System;
using UnityEngine;
using UnityEngine.UIElements;

public class WorldUIPopup : MonoBehaviour
{
    public enum PopupType
    {
        ROUTE_CONFIRM,
        ROUTE_ERROR
    }
    public enum EventOut
    {
        TICK,
        CROSS,
        SHUTDOWN
    }
    private Button tickButton;
    private Button crossButton;
    private StyleColor tickButtonCol
    {
        set
        {
            if (tickButton != null)
                tickButton.style.unityBackgroundImageTintColor = value;
        }
    }
    private StyleColor crossButtonCol
    {
        set
        {
            if (crossButton != null)
                crossButton.style.unityBackgroundImageTintColor = value;
        }
    }
    private int uiVersion;
    [SerializeField] public PanelRenderer renderer;
    public event Action<EventOut, WorldUIPopup> TransmitResponse;
    private Color TickDefCol = new (1f, 0.5607843f, 0.1647059f);
    private Color CrossDefCol = new (0.6156863f, 0f, 0.03529412f);
    private Color BothHovCol = new (0.9294118f, 0.727f, 0.08364704f);
    public PopupType Type;

    public void RegisterRenderer()
    {
        renderer.RegisterUIReloadCallback(OnUIReload);
    } 
    void OnDestroy()
    {
        TransmitResponse?.Invoke(EventOut.SHUTDOWN, this);

        if (renderer != null)
            renderer.UnregisterUIReloadCallback(OnUIReload);
    }    
    void OnUIReload(PanelRenderer renderer, VisualElement root, int version)
    {
        if (uiVersion == version)
            return;
            uiVersion = version;

        if (crossButton != null)
        {
            crossButton.clicked -= OnCrossClick;
            crossButton.UnregisterAllRemovableCallbacks();
        }
        crossButton = root.Q<Button>("CrossButton");
        
        if (crossButton != null)
        {
            crossButton.clicked += OnCrossClick;
            crossButton.RegisterCallback<MouseEnterEvent>(OnCrossMouseEnter);
            crossButton.RegisterCallback<MouseLeaveEvent>(OnCrossMouseExit);
        }



        if (Type == PopupType.ROUTE_ERROR)
        {
            if (tickButton != null)
            {
                tickButton.clicked -= OnTickClick;
                tickButton.UnregisterAllRemovableCallbacks();
            }
            tickButton = root.Q<Button>("TickButton");

            if (tickButton != null)
            {
                tickButton.clicked += OnTickClick;
                tickButton.RegisterCallback<MouseEnterEvent>(OnTickMouseEnter);
                tickButton.RegisterCallback<MouseLeaveEvent>(OnTickMouseExit);
            }
        }
        
    }

    void OnTickClick()
    {
        TransmitResponse?.Invoke(EventOut.TICK, this);
    }
    void OnTickMouseEnter(MouseEnterEvent evt)
    {
        tickButtonCol = BothHovCol;
    }
    void OnTickMouseExit(MouseLeaveEvent evt)
    {
        tickButtonCol = TickDefCol;
    } 
    void OnCrossClick()
    {
        TransmitResponse?.Invoke(EventOut.CROSS, this);
    }
    void OnCrossMouseEnter(MouseEnterEvent evt)
    {
        crossButtonCol = BothHovCol;
    }
    void OnCrossMouseExit(MouseLeaveEvent evt)
    {
        crossButtonCol = CrossDefCol;
    }

}
