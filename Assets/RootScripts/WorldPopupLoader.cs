using UnityEngine;
using System;
using System.Collections.Generic;

public class WorldPopupLoader : MonoBehaviour
{
    [SerializeField] private WorldUIPopup confirmPrefab;
    [SerializeField] private WorldUIPopup errorPrefab;
    private List<MonoBehaviour> SubscribedScripts = new();
    private List <WorldUIPopup> PopupInstances = new();
    private List<Action<WorldUIPopup.EventOut, WorldUIPopup>> popupCallbacks = new();
    private static int loaders;
    private bool loaded = false;

    private void Awake()
    {
        if (loaders > 0)
            Destroy(this);
        else
        {
            loaders += 1;
            loaded = true;
        }
    }
    private void OnDestroy()
    {
        for (int i = PopupInstances.Count - 1; i > 0; i--)
        {
            PopupInstances[i].TransmitResponse -= popupCallbacks[i];
            PopupInstances[i].TransmitResponse -= OnPopupDestroyed;

            Destroy(PopupInstances[i]);
            PopupInstances.RemoveAt(i);
            SubscribedScripts.RemoveAt(i);
            popupCallbacks.RemoveAt(i);
        }
        if (loaded)
            loaders -= 1;
    }
    public WorldUIPopup Create(MonoBehaviour source, WorldUIPopup.PopupType type, Vector2 pos, Action<WorldUIPopup.EventOut, WorldUIPopup> callback)
    {
        GameObject newPopup;
        Vector3 pos3;
        if (type == WorldUIPopup.PopupType.ROUTE_CONFIRM)
        {
            newPopup = Instantiate(confirmPrefab.gameObject);
            pos3 = new (pos.x, pos.y, confirmPrefab.transform.position.z);
        }
        else
        {
            newPopup = Instantiate(errorPrefab.gameObject);
            pos3 = new (pos.x, pos.y, errorPrefab.transform.position.z); 
        }
        WorldUIPopup script = newPopup.GetComponent<WorldUIPopup>();

        script.Type = type;
        script.transform.position = pos3;
        script.RegisterRenderer();

        SubscribedScripts.Add(source);
        PopupInstances.Add(script);
        popupCallbacks.Add(callback);

        script.TransmitResponse += callback;
        script.TransmitResponse += OnPopupDestroyed;
        return script;
    
    }

    private void OnPopupDestroyed(WorldUIPopup.EventOut eventOut, WorldUIPopup source)
    {
        if (eventOut == WorldUIPopup.EventOut.SHUTDOWN)
        {
            int i;
            for (i = 0; i < PopupInstances.Count; i++)
            {
                if (PopupInstances[i] == source)
                    break;
                if (i == PopupInstances.Count)
                    return;
            }
            source.TransmitResponse -= popupCallbacks[i];
            source.TransmitResponse -= OnPopupDestroyed;

            SubscribedScripts.RemoveAt(i);
            popupCallbacks.RemoveAt(i);
            PopupInstances.RemoveAt(i);
        }
    }
}
