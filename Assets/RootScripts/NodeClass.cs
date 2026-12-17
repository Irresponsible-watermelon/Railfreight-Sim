using UnityEngine;
using System.Collections.Generic;
using System;
using Unity.VisualScripting;
public class NodeClass : MonoBehaviour
{
    public enum NodeType
    {
        BUFFER,
        POINT_IN,
        POINT_OUT,
        SEC_DIV,
        SHUNT_POINT,
        LINE_PORTAL,
        FLAT_CROSS
    }
    public enum TrackRelationshipToNode
    {
        TRACK_IN,
        TRACK_OUT,
        TRACK_MERGE,
        TRACK_DIVERGE
    }
    public enum NodusOperandi
    {
        NODE_SET_POINT,
        TRAIN_SET_POINT
    }
    public enum PointState
    {
        NORMAL_LOCKED,
        REVERSE_LOCKED,
        NORMAL_UNLOCKED,
        REVERSE_UNLOCKED
    }
[SerializeField] private List<TrackClass> connectedTracks = new();
[SerializeField] private NodeType type;
[SerializeField] private NodusOperandi nodusOperandi;
[SerializeField] private PointState _pointState;

public NodusOperandi NodeMOO => nodusOperandi;
public PointState NodeState => _pointState; 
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
        else if (connectedTracks.Count == 3 && (kind == NodeType.POINT_IN || kind == NodeType.POINT_OUT))
            this.type = kind;
        else if (connectedTracks.Count >= 3 && kind == NodeType.SHUNT_POINT)
            this.type = kind;
        else if (connectedTracks.Count == 4 && kind == NodeType.FLAT_CROSS)
            this.type = kind;
    }

public bool SetPointState(PointState newState)
    {
        if (nodusOperandi == NodusOperandi.NODE_SET_POINT || Type == NodeType.FLAT_CROSS)
            return false;
        
        _pointState = newState;

        return true;
    }

public List<TrackClass> GetNextSections(TrackClass caller)
{
    Debug.Log($"Caller: {caller.name}");

    if (InMain != null)
        Debug.Log($"InMain: {InMain.name}");
    
    if (OutMain != null)
        Debug.Log($"OutMain: {OutMain.name}");
    if (InMerge != null)
        Debug.Log($"InMerge: {InMerge.name}");
    if (OutDiverge != null)
        Debug.Log($"OutDiverge: {OutDiverge.name}");

    
    List<TrackClass> output = new();
    if (caller == null)
        return output;
    
    if (Type != NodeType.FLAT_CROSS)
        {
            if (caller == InMain || caller == InMerge)
                {
                    if (OutMain != null)
                        output.Add(OutMain);

                    if (OutDiverge != null)
                        output.Add(OutDiverge);
                }
            else if (caller == OutMain || caller == OutDiverge)
                {
                    if (InMain != null)
                        output.Add(InMain);

                    if (InMerge != null)
                        output.Add(InMerge);
                }
        }
    else if (Type == NodeType.FLAT_CROSS)
        {
            if (caller == InMain && OutMain != null)
                output.Add(OutMain);
            else if (caller == OutMain && InMain != null)
                output.Add(InMain);
            else if (caller == InMerge && OutDiverge != null)
                output.Add(OutDiverge);
            else if (caller == OutDiverge && InMerge != null)
                output.Add(InMerge);
        }

    return output;
}
private bool IsTrackSectionsUnique()
    {
        bool output = true; 

        while (output == true)
        {
            if (InMain != null)
            {
                if (InMain == InMerge)
                    output = false;
                if (InMain == OutMain)
                    output = false;
                if (InMain == OutDiverge)
                    output = false;
            }
            if (InMerge != null)
            {
                if (InMerge == InMain)
                    output = false;
                if (InMerge == OutMain)
                    output = false;
                if (InMerge == OutDiverge)
                    output = false;
            }
            if (OutMain != null)
            {
                if (OutMain == InMain)
                    output = false;
                if (OutMain == InMerge)
                    output = false;
                if (OutMain == OutDiverge)
                    output = false;
            }
            if (OutDiverge != null)
            {
                if (OutDiverge == InMain)
                    output = false;
                if (OutDiverge == InMerge)
                    output = false;
                if (OutDiverge == OutMain)
                    output = false;
            }
            break;
        }
        return output;
    }

}