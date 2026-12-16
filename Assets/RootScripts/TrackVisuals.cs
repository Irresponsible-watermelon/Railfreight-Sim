using System;
using System.Collections.Generic;
using System.Text.Encodings.Web;
using Unity.VisualScripting;
using UnityEngine;
[ExecuteAlways]
public class TrackVisuals : MonoBehaviour
{

[SerializeField] private TrackClass parentTrack;
[SerializeField] private LineRenderer bedRenderer;
[SerializeField] private LineRenderer leftRailRenderer;
[SerializeField] private LineRenderer rightRailRenderer;
[SerializeField] private LineRenderer leftRailStartRenderer;
[SerializeField] private LineRenderer rightRailStartRenderer;
[SerializeField] private LineRenderer leftRailEndRenderer;
[SerializeField] private LineRenderer rightRailEndRenderer;

private TrackClass ParentTrack => parentTrack;
private LineRenderer BedRenderer => bedRenderer;
private LineRenderer LeftRailRenderer => leftRailRenderer;
private LineRenderer RightRailRenderer => rightRailRenderer;
private LineRenderer LeftRailStartRenderer => leftRailStartRenderer;
private LineRenderer RightRailStartRenderer => rightRailStartRenderer;
private LineRenderer LeftRailEndRenderer => leftRailEndRenderer;
private LineRenderer RightRailEndRenderer => rightRailEndRenderer;

private const float RAIL_GAP = 0.24f;
private const float BED_WIDTH = 0.8f;
private const float RAIL_WIDTH = 0.060f;
private const float TIP_LENGTH = 1f;

private Vector3 StartTipEnd;
private Vector3 EndTipEnd;

private Color TrackOccupiedCol = new Color(0.129f, 0.129f, 0.129f, 1.000f);
private Color PathSetCol = new Color(1f, 1f, 1f);
private Color PointSetCol = new Color(0.000f, 1.000f, 0.451f, 1.000f);
private Color PointUnsetCol = new Color(0.533f, 0.055f, 0.055f, 1.000f);
private Color BedCol = new Color(0.3f, 0.3f, 0.3f);
private Color TrackVoidCol =new Color (0.4f, 0.4f, 0.4f);

private NodeClass.NodeType StartNodeType;
private NodeClass.NodeType EndNodeType;
    void Start()
    {
        BedRenderer.widthMultiplier = BED_WIDTH;
        LeftRailRenderer.widthMultiplier = RAIL_WIDTH;
        RightRailRenderer.widthMultiplier = RAIL_WIDTH;
        LeftRailStartRenderer.widthMultiplier = RAIL_WIDTH;
        RightRailStartRenderer.widthMultiplier = RAIL_WIDTH;
        LeftRailEndRenderer.widthMultiplier = RAIL_WIDTH;
        RightRailEndRenderer.widthMultiplier = RAIL_WIDTH;
        

        BedRenderer.startColor = BedRenderer.endColor = BedCol;
        LeftRailStartRenderer.startColor = LeftRailStartRenderer.endColor = Color.red;
        RightRailStartRenderer.startColor = RightRailStartRenderer.endColor = Color.red;
        LeftRailEndRenderer.startColor = LeftRailEndRenderer.endColor = Color.red;
        RightRailEndRenderer.startColor = RightRailEndRenderer.endColor = Color.red;


        StartNodeType = ParentTrack.StartNode.Type;
        EndNodeType = ParentTrack.EndNode.Type;

        StartTipEnd = ParentTrack.GetPosAtDistance(TIP_LENGTH, out _);
        EndTipEnd = ParentTrack.GetPosAtDistance(ParentTrack.SectionLength - TIP_LENGTH, out _);
    
    UpdateTrackVisuals();    
    }
    public void UpdateTrackVisuals()
    {
        SetBedRendererPoints();

        SetRailRendererPoints();
        
    }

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
        /// Need to add the mitre joint thingy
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

    void SetPointsCol()
    {
        
    }
    void SetTrackCol()
    {
        /// if track is occupied
        ///     track colour = TrackOccupiedCol
        /// else if track has path set
        ///     track colour = PathSetCol
        /// else
        ///     track colour = PathVoidCol
    }

    void NormaliseTips(bool isEndNode, Vector3 TipEnd, out Vector3 leftTipPos, out Vector3 rightTipPos)
    {
        Vector3 tangent;
        if (isEndNode)
            tangent = ParentTrack.GetDirectionAtDistance(ParentTrack.SectionLength - TIP_LENGTH).normalized;
        else
            tangent = ParentTrack.GetDirectionAtDistance(TIP_LENGTH).normalized;
        
        Vector3 normal = new Vector3(-tangent.y, tangent.x, 0f);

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
}
