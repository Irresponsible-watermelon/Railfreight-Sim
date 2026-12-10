using UnityEngine;
using System.Collections.Generic;
public class NodeClass : MonoBehaviour
{
    public enum NodeType
    {
        BUFFER,
        POINT,
        SEC_DIV,
        SHUNT_POINT,
        LINE_PORTAL
    }
[SerializeField] private List<TrackClass> connectedTracks = new();
[SerializeField] private NodeType type;

public IReadOnlyList<TrackClass> ConnectedTracks => connectedTracks;
public NodeType Type => type;
public Transform NodeTransform => this.transform;
public Vector2 NodePosition => this.transform.position;


public void ConnectSection(TrackClass trackSection)
    {
        if (trackSection != null && !connectedTracks.Contains(trackSection))
            connectedTracks.Add(trackSection); 
    }
public void DisConnectSection(TrackClass trackSection)
    {
        connectedTracks.Remove(trackSection);
    }
public void SetType(NodeType kind)
    {
        if (connectedTracks.Count == 1 && kind == NodeType.BUFFER)
            this.type = kind;
        else if (connectedTracks.Count == 1 && kind == NodeType.LINE_PORTAL)
            this.type = kind;
        else if (connectedTracks.Count == 2 && kind == NodeType.SEC_DIV)
            this.type = kind;
        else if (connectedTracks.Count == 3 && kind == NodeType.POINT)
            this.type = kind;
        else if (connectedTracks.Count >= 4 && kind == NodeType.SHUNT_POINT)
            this.type = kind;
    }
}
