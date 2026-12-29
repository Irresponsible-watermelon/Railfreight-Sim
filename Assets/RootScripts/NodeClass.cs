using UnityEngine;
using System.Collections.Generic;
using System;
public class NodeClass : MonoBehaviour
{
    // Node property enums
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

// Serialized fields
[SerializeField] private List<TrackClass> connectedTracks = new();
[SerializeField] private NodeType type;
[SerializeField] private NodusOperandi nodusOperandi;
[SerializeField] private PointState _pointState;
[SerializeField] private BoxCollider2D collider;

// Private fields
private TrackClass _inMain;
private TrackClass _inMerge;
private TrackClass _outMain;
private TrackClass _outDiverge;

// Public statics
public NodusOperandi NodeMOO => nodusOperandi;
public PointState NodeState => _pointState; 
public IReadOnlyList<TrackClass> ConnectedTracks => connectedTracks;
public NodeType Type => type;
public static event Action<NodeClass> NodeClickedForRoute;
public static int NodeClickedSubscriptionCount => NodeClickedForRoute?. GetInvocationList().Length ?? 0;

public TrackClass InMain => _inMain;
public TrackClass InMerge => _inMerge;
public TrackClass OutMain => _outMain;
public TrackClass OutDiverge => _outDiverge;

//handy things
public Transform NodeTransform => this.transform;
public Vector2 NodePosition => this.transform.position;

// LifeCycle Functions
void Awake()
    {
        if (!IsTrackSectionsUnique())
        {
            Debug.Log($"{this.name}'s track sections are improperly set.");
        }
    }

// Public Utilites
public void ConnectSection(TrackClass trackSection, TrackRelationshipToNode relationship)
    {
        if (trackSection != null && !connectedTracks.Contains(trackSection))
            connectedTracks.Add(trackSection);
        
        switch (relationship)
        {
            case TrackRelationshipToNode.TRACK_IN:
                _inMain = trackSection;
                break;
            case TrackRelationshipToNode.TRACK_MERGE:
                _inMerge = trackSection;
                break;
            case TrackRelationshipToNode.TRACK_OUT:
                _outMain = trackSection;
                break;
            case TrackRelationshipToNode.TRACK_DIVERGE:
                _outDiverge = trackSection;
                break;
        }
    }
public void DisConnectSection(TrackClass trackSection, TrackRelationshipToNode relationship)
    {
        connectedTracks.Remove(trackSection);

        switch (relationship)
        {
            case TrackRelationshipToNode.TRACK_IN:
                _inMain = null;
                break;
            case TrackRelationshipToNode.TRACK_MERGE:
                _inMerge = null;
                break;
            case TrackRelationshipToNode.TRACK_OUT:
                _outMain = null;
                break;
            case TrackRelationshipToNode.TRACK_DIVERGE:
                _outDiverge = null;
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
public bool SetNodePointState(PointState newState)
    {
        if (nodusOperandi != NodusOperandi.NODE_SET_POINT || Type == NodeType.FLAT_CROSS)
            return false;

        _pointState = newState;

        if (connectedTracks == null)
        {
            Debug.LogError($"Node {name} has no connected-track list.", this);
            return true;
        }

        foreach (TrackClass track in connectedTracks)
        {
            if (track == null)
            {
                Debug.LogError($"Node {name} has a null connected track.", this);
                continue;
            }

            if (track.VisualScript == null)
            {
                Debug.LogError($"Track {track.name} has no TrackVisuals component assigned.", track);
                continue;
            }

            track.VisualScript.UpdateColours();
        }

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

public List<PointState> GetStateNeededForConnection (TrackClass TrackIn, TrackClass TrackOut)
    {
        List<PointState> output = new();

        var normal = new List<PointState>
        {
            PointState.NORMAL_LOCKED,
            PointState.NORMAL_UNLOCKED,
        };
        var reverse = new List<PointState>
        {
            PointState.REVERSE_LOCKED,
            PointState.REVERSE_UNLOCKED,
        };
        var any = new List<PointState>();
        any.AddRange(normal);
        any.AddRange(reverse);



        if (Type == NodeType.POINT_IN)
        {
            if (TrackIn == InMain)
            {
                output = normal;
            }
            else if (TrackIn == InMerge)
            {
                output = reverse;
            }
            else if (TrackIn == OutMain && TrackOut == InMain)
            {
                output = normal;
            }
            else if (TrackIn == OutMain && TrackOut == InMerge)
            {
                output = reverse;
            }
        }
        else if (Type == NodeType.POINT_OUT)
        {
            if (TrackIn == InMain && TrackOut == OutMain)
            {
                output = normal;
            }
            else if (TrackIn == InMain && TrackOut == OutDiverge)
            {
                output = reverse;
            }
            else if (TrackIn == OutMain)
            {
                output = normal;
            }
            else if (TrackIn == OutDiverge)
            {
                output = reverse;
            }
            else if (Type == NodeType.FLAT_CROSS || Type == NodeType.SEC_DIV || Type == NodeType.BUFFER || Type == NodeType.LINE_PORTAL)
            {
                output.Add(PointState.NORMAL_LOCKED);
            }
            

        }
        return output;
    }
    void OnMouseDown()
    {
        if (NodeClickedSubscriptionCount > 0)
        {
            NodeClickedForRoute?.Invoke(this);
            Debug.Log($"{name} clicked as rotute dest");
        }
        else
        {
            Debug.Log($"{name} clicked to switch point");
            switch (NodeState)
            {
                case PointState.NORMAL_LOCKED:
                    break;
                case PointState.REVERSE_LOCKED:
                    break;
                case PointState.NORMAL_UNLOCKED:
                    SetNodePointState(PointState.REVERSE_UNLOCKED);
                    break;
                case PointState.REVERSE_UNLOCKED:
                    SetNodePointState(PointState.NORMAL_UNLOCKED);
                    break;
            } 
        }
    
    }
}