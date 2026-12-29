using System.Collections.Generic;
using UnityEngine;
[ExecuteAlways]
public class TrackVisuals : MonoBehaviour
{
// Renderers
[SerializeField] private TrackClass parentTrack;
[SerializeField] private LineRenderer bedRenderer;
[SerializeField] private LineRenderer leftRailRenderer;
[SerializeField] private LineRenderer rightRailRenderer;
[SerializeField] private LineRenderer leftRailStartRenderer;
[SerializeField] private LineRenderer rightRailStartRenderer;
[SerializeField] private LineRenderer leftRailEndRenderer;
[SerializeField] private LineRenderer rightRailEndRenderer;
[SerializeField] private LineRenderer juncStartCover;
[SerializeField] private LineRenderer juncEndCover;

private TrackClass ParentTrack => parentTrack;
private LineRenderer BedRenderer => bedRenderer;
private LineRenderer LeftRailRenderer => leftRailRenderer;
private LineRenderer RightRailRenderer => rightRailRenderer;
private LineRenderer LeftRailStartRenderer => leftRailStartRenderer;
private LineRenderer RightRailStartRenderer => rightRailStartRenderer;
private LineRenderer LeftRailEndRenderer => leftRailEndRenderer;
private LineRenderer RightRailEndRenderer => rightRailEndRenderer;
private LineRenderer JuncStartCover => juncStartCover;
private LineRenderer JuncEndCover => juncEndCover;

// consts
private const float RAIL_GAP = 0.24f;
private const float BED_WIDTH = 0.8f;
private const float RAIL_WIDTH = 0.080f;
private const float TIP_LENGTH = 1f;
private const float MITRE_TOLERANCE = 0.001f;

// Tip locations
private Vector3 StartTipEnd;
private Vector3 EndTipEnd;

// Colours
private Color TrackOccupiedCol = new Color(0.129f, 0.129f, 0.129f, 1.000f);
private Color PathSetCol = new Color(1f, 1f, 1f);
private Color PointSetUnlockCol = new Color(0.000f, 1.000f, 0.451f, 1.000f);
private Color PointUnsetUnlockCol = new Color(0.533f, 0.055f, 0.055f, 1.000f);
private Color PointSetLockCol = new Color(0.000f, 0.533f, 1.000f, 1.000f);
private Color PointUnsetLockCol = new Color ( 0.4f, 0.4f, 0.4f);
private Color BedCol = new Color(0.3f, 0.3f, 0.3f);
private Color TrackVoidCol =new Color(0.4f, 0.4f, 0.4f);
private Color TrackUseCol;
    
// LifeCycle
void Start()
    {
        UpdateTrackVisuals();    
    }

// Public Functions
public void UpdateTrackVisuals()
    {
        BedRenderer.widthMultiplier = BED_WIDTH;
        LeftRailRenderer.widthMultiplier = RAIL_WIDTH;
        RightRailRenderer.widthMultiplier = RAIL_WIDTH;
        LeftRailStartRenderer.widthMultiplier = RAIL_WIDTH;
        RightRailStartRenderer.widthMultiplier = RAIL_WIDTH;
        LeftRailEndRenderer.widthMultiplier = RAIL_WIDTH;
        RightRailEndRenderer.widthMultiplier = RAIL_WIDTH;
        

        BedRenderer.startColor = BedRenderer.endColor = BedCol;
        var renderers = new List<LineRenderer> {LeftRailStartRenderer, RightRailStartRenderer, LeftRailEndRenderer, RightRailEndRenderer};
        SetRendererColor(PointUnsetUnlockCol, renderers);

        StartTipEnd = ParentTrack.GetPosAtDistance(TIP_LENGTH, out _);
        EndTipEnd = ParentTrack.GetPosAtDistance(ParentTrack.SectionLength - TIP_LENGTH, out _);

        SetBedRendererPoints();
        SetRailRendererPoints();

        HandleTipAngle(false);
        HandleTipAngle(true);
        
        renderers = new();
        if (ParentTrack.StartNode.Type == NodeClass.NodeType.POINT_IN)
            SetJunctionCover(ParentTrack.StartNode, true);
        else
            renderers.Add(JuncStartCover);
        
        if (ParentTrack.EndNode.Type == NodeClass.NodeType.POINT_OUT)
            SetJunctionCover(ParentTrack.EndNode, true);
        else
            renderers.Add(JuncEndCover);
        
        if (renderers.Count < 0)
            SetRendererColor(Color.clear, renderers);

        CullBloat();

        UpdateColours();
    }
public void UpdateColours()
    {
        SetTrackCol();
        SetNodeCol(ParentTrack.StartNode);
        SetNodeCol(ParentTrack.EndNode);
    }    

//Line Handlers
void SetBedRendererPoints()
    {   
        BedRenderer.positionCount = ParentTrack.VectorPoints.Count;
        var BedPoints = new Vector3[ParentTrack.VectorPoints.Count];  
        for (int i = 0; i < ParentTrack.VectorPoints.Count; i++)
        {
            BedPoints[i] = ParentTrack.VectorPoints[i].position;
        }

        BedRenderer.SetPositions(BedPoints);
    }
void SetRailRendererPoints()
    {   
        LeftRailRenderer.positionCount = ParentTrack.VectorPoints.Count;
        var LeftRailPoints = new Vector3[ParentTrack.VectorPoints.Count];
        
        RightRailRenderer.positionCount = ParentTrack.VectorPoints.Count;
        var RightRailPoints = new Vector3[ParentTrack.VectorPoints.Count];

        for (int i = 0; i < ParentTrack.VectorPoints.Count; i++)
        {
            Vector3 pos = ParentTrack.VectorPoints[i].position;

            pos.y -= RAIL_GAP / 2;
            RightRailPoints[i] = pos;

            pos.y += RAIL_GAP;
            LeftRailPoints[i] = pos;
            NormaliseRails(i, out LeftRailPoints[i], out RightRailPoints[i]);
        }

        LeftRailRenderer.SetPositions(LeftRailPoints);
        RightRailRenderer.SetPositions(RightRailPoints);

        LeftRailStartRenderer.positionCount = 2;
        var LeftRailStartPoints = new Vector3[2];

        RightRailStartRenderer.positionCount = 2;
        var RightRailStartPoints = new Vector3[2];

        NormaliseTips(false, ParentTrack.StartNode.NodePosition, out LeftRailStartPoints[0], out RightRailStartPoints[0]);
        NormaliseTips(false, StartTipEnd, out LeftRailStartPoints[1], out RightRailStartPoints[1]);

        LeftRailStartRenderer.SetPositions(LeftRailStartPoints);
        RightRailStartRenderer.SetPositions(RightRailStartPoints);


        LeftRailEndRenderer.positionCount = 2;
        var LeftRailEndPoints = new Vector3[2];

        RightRailEndRenderer.positionCount = 2;
        var RightRailEndPoints = new Vector3[2];

        NormaliseTips(true, ParentTrack.EndNode.NodePosition, out LeftRailEndPoints[0], out RightRailEndPoints[0]);
        NormaliseTips(true, EndTipEnd, out LeftRailEndPoints[1], out RightRailEndPoints[1]);

        LeftRailEndRenderer.SetPositions(LeftRailEndPoints);
        RightRailEndRenderer.SetPositions(RightRailEndPoints);
    }
void NormaliseTips(bool isEndNode, Vector3 TipEnd, out Vector3 leftTipPos, out Vector3 rightTipPos)
    {
        Vector3 tangent;
        if (isEndNode)
            tangent = ParentTrack.GetDirectionAtDistance(ParentTrack.SectionLength - TIP_LENGTH).normalized;
        else
            tangent = ParentTrack.GetDirectionAtDistance(TIP_LENGTH).normalized;
        
        Vector3 normal = new(-tangent.y, tangent.x, 0f);

        leftTipPos = TipEnd + normal * (RAIL_GAP / 2f);
        rightTipPos = TipEnd - normal * (RAIL_GAP / 2f);    
    }
void NormaliseRails(int VectorPointIndex, out Vector3 leftEndPos, out Vector3 rightEndPos)
    {
        float distance = 0f;
        for (int i = 0; i < VectorPointIndex; i++)
        {
            distance += ParentTrack.SegmentLengths[i];
        }
        
        Vector3 tangent = ParentTrack.GetDirectionAtDistance(distance).normalized;
        Vector3 normal = new Vector3 (-tangent.y, tangent.x, 0f);

        leftEndPos = ParentTrack.VectorPoints[VectorPointIndex].transform.position + normal * (RAIL_GAP / 2f);
        rightEndPos = ParentTrack.VectorPoints[VectorPointIndex].transform.position - normal * (RAIL_GAP / 2f); 
    }
void HandleTipAngle(bool isEndNode)
    {
        Vector3 tangentParent;
        Vector3 tangentOther;
        NodeClass node;
        if (!isEndNode && ParentTrack.relToStartNode == NodeClass.TrackRelationshipToNode.TRACK_DIVERGE)
        {
            node = ParentTrack.StartNode;
            isStartBevel = false;
            tangentParent = ParentTrack.GetDirectionAtDistance(0f).normalized;

            tangentOther = node.InMain.GetDirectionAtDistance(node.InMain.SectionLength).normalized;
        }
        else if (isEndNode && ParentTrack.relToEndNode == NodeClass.TrackRelationshipToNode.TRACK_MERGE)
        {
            node = ParentTrack.EndNode;
            isEndBevel = false;
            tangentParent = ParentTrack.GetDirectionAtDistance(ParentTrack.SectionLength).normalized;

            tangentOther = node.OutMain.GetDirectionAtDistance(0f).normalized;
        }
        else return;

        Vector3 normalParent = new Vector3(-tangentParent.y, tangentParent.x, 0f);
        Vector3 normalOther = new Vector3(-tangentOther.y, tangentOther.x, 0f);

        Vector3 normalAverage = (normalParent + normalOther).normalized;

        float halfGap = RAIL_GAP / 2f;
        float projection = Vector3.Dot(normalAverage, normalOther);
        float maxMiterLength = RAIL_GAP * 2f;

        Vector3 miterOffset;
        
        
        if (Mathf.Abs(projection) > MITRE_TOLERANCE)
        {
            miterOffset = normalAverage * (halfGap / projection);

            if (miterOffset.magnitude <= maxMiterLength)
            {
                Vector3 leftJoinPos = (Vector3)node.NodePosition + miterOffset;
                Vector3 rightJoinPos = (Vector3)node.NodePosition - miterOffset;

                if (isEndNode)
                {
                    LeftRailEndRenderer.SetPosition(0, leftJoinPos);
                    RightRailEndRenderer.SetPosition(0, rightJoinPos);
                }
                else
                {
                    LeftRailStartRenderer.SetPosition(0, leftJoinPos);
                    RightRailStartRenderer.SetPosition(0, rightJoinPos);
                }
            }
            else
            {
                SetBevel(node, normalParent, normalOther);
            }
        }
        else
        {
            SetBevel(node, normalParent, normalOther);
        } 
    }

// Cosmetic Utilities
// need to fix track into a node showing red when its set to reverse
void SetNodeCol(NodeClass node)
    {
        if (node.Type != NodeClass.NodeType.POINT_IN && node.Type != NodeClass.NodeType.POINT_OUT)
            {
                SetTipColour(TrackUseCol, node);
                return;
            }
        // Make sure that the track not set to gets layered behind the one set to
        if (node.Type == NodeClass.NodeType.POINT_IN)
            { 
                if(node == ParentTrack.StartNode && ParentTrack.relToStartNode == NodeClass.TrackRelationshipToNode.TRACK_OUT)
                {
                    switch (node.NodeState)
                    {
                        case NodeClass.PointState.NORMAL_LOCKED:
                            SetTipColour(PointSetLockCol, node);
                            break;
                        case NodeClass.PointState.NORMAL_UNLOCKED:
                            SetTipColour(PointSetUnlockCol, node);
                            break;
                        case NodeClass.PointState.REVERSE_LOCKED:
                            SetTipColour(PointSetLockCol, node);
                            break;
                        case NodeClass.PointState.REVERSE_UNLOCKED:
                            SetTipColour(PointSetUnlockCol, node);
                            break;
                    }
                    SetTipOrderinLayer(true, true);
                }
                else if (node == ParentTrack.EndNode && ParentTrack.relToEndNode == NodeClass.TrackRelationshipToNode.TRACK_IN)
                {
                    switch (node.NodeState)
                    {
                        case NodeClass.PointState.NORMAL_LOCKED:
                            SetTipColour(PointSetLockCol, node);
                            SetTipOrderinLayer(false, true);
                            break;
                        case NodeClass.PointState.NORMAL_UNLOCKED:
                            SetTipColour(PointSetUnlockCol, node);
                            SetTipOrderinLayer(false, true);
                            break;
                        case NodeClass.PointState.REVERSE_LOCKED:
                            SetTipColour(PointUnsetLockCol, node);
                            SetTipOrderinLayer(false, false);
                            break;
                        case NodeClass.PointState.REVERSE_UNLOCKED:
                            SetTipColour(PointUnsetUnlockCol, node);
                            SetTipOrderinLayer(false, false);
                            break;
                    }
                }
                else if (node == ParentTrack.EndNode && ParentTrack.relToEndNode == NodeClass.TrackRelationshipToNode.TRACK_MERGE)
                {
                    switch (node.NodeState)
                    {
                        case NodeClass.PointState.NORMAL_LOCKED:
                            SetTipColour(PointUnsetLockCol, node);
                            SetTipOrderinLayer(false, false);
                            break;
                        case NodeClass.PointState.NORMAL_UNLOCKED:
                            SetTipColour(PointUnsetUnlockCol, node);
                            SetTipOrderinLayer(false, false);
                            break;
                        case NodeClass.PointState.REVERSE_LOCKED:
                            SetTipColour(PointSetLockCol, node);
                            SetTipOrderinLayer(false, true);
                            break;
                        case NodeClass.PointState.REVERSE_UNLOCKED:
                            SetTipColour(PointSetUnlockCol, node);
                            SetTipOrderinLayer(false, true);
                            break;
                    }
                }
            }
        else if (node.Type == NodeClass.NodeType.POINT_OUT)
            {
                if (node == ParentTrack.StartNode && ParentTrack.relToStartNode == NodeClass.TrackRelationshipToNode.TRACK_OUT)
                {
                    switch (node.NodeState)
                    {
                        case NodeClass.PointState.NORMAL_LOCKED:
                            SetTipColour(PointSetLockCol, node);
                            SetTipOrderinLayer(true, true);
                            break;
                        case NodeClass.PointState.NORMAL_UNLOCKED:
                            SetTipColour(PointSetUnlockCol, node);
                            SetTipOrderinLayer(true, true);
                            break;
                        case NodeClass.PointState.REVERSE_LOCKED:
                            SetTipColour(PointUnsetLockCol, node);
                            SetTipOrderinLayer(true, false);
                            break;
                        case NodeClass.PointState.REVERSE_UNLOCKED:
                            SetTipColour(PointUnsetUnlockCol, node);
                            SetTipOrderinLayer(true, false);
                            break;
                    }
                }
                else if (node == ParentTrack.StartNode && ParentTrack.relToStartNode == NodeClass.TrackRelationshipToNode.TRACK_DIVERGE)
                {
                    switch (node.NodeState)
                    {
                        case NodeClass.PointState.NORMAL_LOCKED:
                            SetTipColour(PointUnsetLockCol, node);
                            SetTipOrderinLayer(true, false);
                            break;
                        case NodeClass.PointState.NORMAL_UNLOCKED:
                            SetTipColour(PointUnsetUnlockCol, node);
                            SetTipOrderinLayer(true, false);
                            break;
                        case NodeClass.PointState.REVERSE_LOCKED:
                            SetTipColour(PointSetLockCol, node);
                            SetTipOrderinLayer(true, true);
                            break;
                        case NodeClass.PointState.REVERSE_UNLOCKED:
                            SetTipColour(PointSetUnlockCol, node);
                            SetTipOrderinLayer(true, true);
                            break;
                    }
                }
                else if (node == ParentTrack.EndNode && ParentTrack.relToEndNode == NodeClass.TrackRelationshipToNode.TRACK_IN)
                {
                    switch (node.NodeState)
                    {
                        case NodeClass.PointState.NORMAL_LOCKED:
                            SetTipColour(PointSetLockCol, node);
                            break;
                        case NodeClass.PointState.NORMAL_UNLOCKED:
                            SetTipColour(PointSetUnlockCol, node);
                            break;
                        case NodeClass.PointState.REVERSE_LOCKED:
                            SetTipColour(PointSetLockCol, node);
                            break;
                        case NodeClass.PointState.REVERSE_UNLOCKED:
                            SetTipColour(PointSetUnlockCol, node);
                            break;
                    }
                    SetTipOrderinLayer(false, true);
                }
            }
    }
void SetTrackCol()
    {
        var renderers = new List<LineRenderer> {LeftRailRenderer, rightRailRenderer};
        
        ParentTrack.GetOccupants(TrackClass.ListTarget.CarsOnTrack);
        var occupants = ParentTrack.CarsOnTrackList; 
        if (occupants != null && occupants.Count > 0)
            TrackUseCol = TrackOccupiedCol;
        else if (ParentTrack.hasRouteSet)
            TrackUseCol = PathSetCol;
        else
            TrackUseCol = TrackVoidCol;
        
        SetRendererColor(TrackUseCol, renderers);
    }
bool SetRendererColor(Color color, List<LineRenderer> renderers)
    {
        if (renderers == null || renderers.Count == 0)
            return false;
        else foreach(LineRenderer renderer in renderers)
        {
            renderer.startColor = color;
            renderer.endColor = color;
        }
        return true;
    }
bool SetJunctionCover(NodeClass node, bool isVisible)
    {
        if (node == null || ParentTrack == null || ParentTrack.StartNode == null || ParentTrack.EndNode == null)
            return false;
        List<LineRenderer> renderers = new();
        if (node == ParentTrack.StartNode && node.Type == NodeClass.NodeType.POINT_IN)
        {
            JuncStartCover.widthMultiplier = RAIL_GAP + RAIL_WIDTH;
            JuncStartCover.positionCount = 2;
            JuncStartCover.SetPositions(new[] {(Vector3)node.NodePosition, ParentTrack.GetPosAtDistance(0.5f, out _)});    
            renderers.Add(JuncStartCover);
            if (isVisible)
                SetRendererColor(BedCol, renderers);
            else
                SetRendererColor(Color.clear, renderers);
            return true;
        }
        else if (node == ParentTrack.EndNode && node.Type == NodeClass.NodeType.POINT_OUT)
        {
            JuncEndCover.widthMultiplier = RAIL_GAP + RAIL_WIDTH;
            JuncEndCover.positionCount = 2;
            JuncEndCover.SetPositions(new[] {(Vector3)node.NodePosition, ParentTrack.GetPosAtDistance(ParentTrack.SectionLength - 0.5f, out _)});    
            renderers.Add(JuncEndCover);
            if (isVisible)
                SetRendererColor(BedCol, renderers);
            else
                SetRendererColor(Color.clear, renderers);
            return true;
        }
        else return false;
    }
bool SetTipColour(Color color, NodeClass atNode)
    {
        if (atNode == null)
            return false;
        
        List<LineRenderer> renderers = new();

        if (atNode == ParentTrack.StartNode)
        {
            renderers = new() {leftRailStartRenderer, rightRailStartRenderer};
            
            if (isStartBevel)
            {
                GetBevelRenderers(atNode, out LineRenderer left, out LineRenderer right);

                if (left != null && right != null)
                {
                    renderers.Add(left);
                    renderers.Add(right);
                }
            }
        }
        else if (atNode == ParentTrack.EndNode)
        {
            renderers = new() {leftRailEndRenderer, rightRailEndRenderer};

            if (isEndBevel)
            {
                GetBevelRenderers(atNode, out LineRenderer left, out LineRenderer right);

                if (left != null && right != null)
                {
                    renderers.Add(left);
                    renderers.Add(right);
                }
            }
        }

        bool temp = SetRendererColor(color, renderers);
        if (temp == true)
            return true;
        else return false;
    }
bool SetTipOrderinLayer(bool isStart, bool isAbove)
    {
        int i;
        LineRenderer left;
        LineRenderer right;

        if (isAbove)
            i = 4;
        else
            i = 3;
        
        if (isStart)
        {
            if (LeftRailStartRenderer != null && RightRailStartRenderer != null)
            {
                left = LeftRailStartRenderer;
                right = RightRailStartRenderer;                
            }
            else return false;
        }
        else
        {
            if (LeftRailEndRenderer != null && RightRailEndRenderer != null)
            {
                left = LeftRailEndRenderer;
                right = RightRailEndRenderer;
            }
            else return false;
        }

        left.sortingOrder = right.sortingOrder = i;
        return true;        
    }

//Bevel utilities
private bool isStartBevel;
private bool isEndBevel;   
bool SetBevel(NodeClass node, Vector3 normalParent, Vector3 normalOther)
    {
        Vector3 nodePos = node.NodePosition;
        float halfGap = RAIL_GAP / 2f;

        Vector3 parentLeft = nodePos + normalParent * halfGap;
        Vector3 otherLeft = nodePos + normalOther * halfGap;
        Vector3 parentRight = nodePos - normalParent * halfGap;
        Vector3 otherRight = nodePos - normalOther * halfGap;
        
        LineRenderer leftBevelRenderer;
        LineRenderer rightBevelRenderer;

        GetBevelRenderers(node, out leftBevelRenderer, out rightBevelRenderer);
        if (leftBevelRenderer == null || rightBevelRenderer == null)
            return false;

        leftBevelRenderer.positionCount = 2;
        leftBevelRenderer.SetPositions(new[] { parentLeft, otherLeft});

        rightBevelRenderer.positionCount = 2;
        rightBevelRenderer.SetPositions(new[] {parentRight, otherRight});

        if (node == ParentTrack.StartNode)
            isStartBevel = true;
        else if (node == ParentTrack.EndNode)
            isEndBevel = true;
        
        return true;
    }
bool GetBevelRenderers(NodeClass node, out LineRenderer leftRenderer, out LineRenderer rightRenderer)
    {
        if (node == null)
        {
            Debug.Log($"Invalid node");
            leftRenderer = null;
            rightRenderer = null;
            return false;
        }
        
        Transform leftObject = node.transform.Find("BackupBevels/LeftBevel");
        Transform rightObject = node.transform.Find("BackupBevels/RightBevel");

        if (leftObject == null)
            Debug.Log($"Left Bevel Renderer object not found on {node.name}");
        if (rightObject == null)
            Debug.Log($"Right Bevel Renderer object not found on {node.name}");
        if (leftObject == null || rightObject == null)
        {
            leftRenderer = rightRenderer = null;
            return false;
        }

        leftRenderer = leftObject.GetComponent<LineRenderer>();
        rightRenderer = rightObject.GetComponent<LineRenderer>();

        if (leftRenderer == null)
            Debug.Log($"No Left Bevel Renderer found on {node.name}");
        if (rightRenderer == null)
            Debug.Log($"No Right Bevel Renderer found on {node.name}");
        if (leftRenderer == null || rightRenderer == null)
            return false;
        else return true;
    }

// Other
void CullBloat()
    {
        if (ParentTrack.StartNode.Type != NodeClass.NodeType.POINT_IN)
        {
            Destroy(JuncStartCover.gameObject);
        }
        if (ParentTrack.EndNode.Type != NodeClass.NodeType.POINT_OUT)
        {
            Destroy(JuncEndCover.gameObject);
        }
    }
}
