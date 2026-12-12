using UnityEngine;
using System.Collections.Generic;
using System;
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
    public enum TrackRelationshipToNode
    {
        TRACK_IN,
        TRACK_OUT,
        TRACK_MERGE,
        TRACK_DIVERGE
    }
[SerializeField] private List<TrackClass> connectedTracks = new();
[SerializeField] private NodeType type;

public IReadOnlyList<TrackClass> ConnectedTracks => connectedTracks;
public NodeType Type => type;
public Transform NodeTransform => this.transform;
public Vector2 NodePosition => this.transform.position;
public TrackClass InMain;
public TrackClass InMerge;
public TrackClass OutMain;
public TrackClass OutDiverge;

public void ConnectSection(TrackClass trackSection, TrackRelationshipToNode relationship)
    {
        if (trackSection != null && !connectedTracks.Contains(trackSection))
            connectedTracks.Add(trackSection); 
        
        switch (relationship)
        {
            case TrackRelationshipToNode.TRACK_IN:
                InMain = trackSection;
                break;
            case TrackRelationshipToNode.TRACK_MERGE:
                InMerge = trackSection;
                break;
            case TrackRelationshipToNode.TRACK_OUT:
                OutMain = trackSection;
                break;
            case TrackRelationshipToNode.TRACK_DIVERGE:
                OutDiverge = trackSection;
                break;
        }
    }
public void DisConnectSection(TrackClass trackSection, TrackRelationshipToNode relationship)
    {
        connectedTracks.Remove(trackSection);

        switch (relationship)
        {
            case TrackRelationshipToNode.TRACK_IN:
                InMain = null;
                break;
            case TrackRelationshipToNode.TRACK_MERGE:
                InMerge = null;
                break;
            case TrackRelationshipToNode.TRACK_OUT:
                OutMain = null;
                break;
            case TrackRelationshipToNode.TRACK_DIVERGE:
                OutDiverge = null;
                break;
        }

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
