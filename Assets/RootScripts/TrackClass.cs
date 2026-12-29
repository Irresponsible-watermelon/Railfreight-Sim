using UnityEngine;
using System.Collections.Generic;
using System.Linq;
using System;
using System.Drawing;

[ExecuteAlways]
public abstract class TrackClass : MonoBehaviour
{
// enums
    public enum TrackDirection
    {
        LEFT,
        RIGHT,
        UP,
        DOWN,
        X_BI, // Left Dir bi-dir
        Y_BI,
    }
    public enum SortMode
    {
        BY_HEIARCHY,
        BY_DIRECTION,
    }
    public enum ListTarget
    {
        CarsOnTrack,
        LeadUnitsOnTrack,
        TrainsOnTrack,
    }
// Events
public static event Action<TrackClass, ListTarget> WhoOnTrack;
public static event Action<TrackClass, float> TrackClicked;
// Consts
private const float DISTANCE_TOLERANCE = 0.0001f;
private const float COLLISION_TOLERANCE = 0.001f;
private const float TIP_MARGIN = 1f;

// Stuff that gets set in inspector
public NodeClass StartNode;
public NodeClass EndNode;
public NodeClass.TrackRelationshipToNode relToStartNode;
public NodeClass.TrackRelationshipToNode relToEndNode;

[SerializeField] private TrackDirection direction;
[SerializeField] private SortMode sortBy = SortMode.BY_HEIARCHY;
[SerializeField] private bool hasPathPoints;
[SerializeField] private GameObject pathPointContainer;
[SerializeField] private TrackVisuals visualScript;
[SerializeField] private EdgeCollider2D collider;

// Public statics
public bool HasPathPoints => hasPathPoints;
public TrackDirection Direction => direction; 
public float SectionLength => sectionLength;
public List<float> SegmentLengths => segmentLengths;
public TrackVisuals VisualScript => visualScript;
public EdgeCollider2D Collider => collider;

// Public variables
public bool hasRouteSet;
public List<CarClass> CarsOnTrackList;
public List<CarClass> LeadUnitsOnTrack;
public List<TrainClass> TrainsOnTrack;

// Private Variables / internally set things
private float sectionLength;
private List<float> segmentLengths;

// Vector points = path points + node points
private List<Transform> PathPoints = new();
public List<Transform> VectorPoints = new();
public Transform PathPointContainer => pathPointContainer.transform;


// Lifecycle functions
protected virtual void OnEnable()
{
    SetPoints();
    GetLengths();

    if (StartNode != null)
        StartNode.ConnectSection(this, relToStartNode);
    
    if (EndNode != null && EndNode != StartNode)
        EndNode.ConnectSection(this, relToEndNode);
}
protected virtual void OnDisable()
{
    if (StartNode != null)
        StartNode.DisConnectSection(this, relToStartNode);
    if (EndNode != null)
        EndNode.DisConnectSection(this, relToEndNode);
}
private void Start()
{
    // Mainly for debug
    try
    {
        Debug.Log($"Section: {this.name}, Start Node: {StartNode.name}, End Node: {EndNode.name}, Path points: {PathPoints.Count}, Vector points: {VectorPoints.Count}");
    }
    catch (NullReferenceException)
        {
            
        }

}

// Vectors handling
public virtual void SetPoints()
    {
        if (PathPointContainer == null) return; 
        PathPoints = new();
        VectorPoints = new();
        for (int i = 0; i < PathPointContainer.childCount; i++)
        {
            PathPoints.Add(PathPointContainer.GetChild(i));
        }
        if (PathPoints.Count == 0)
            hasPathPoints = false;
        else hasPathPoints = true;
        if (hasPathPoints && sortBy == SortMode.BY_DIRECTION)
            SortPoints(PathPoints, this.Direction);
        
        if(StartNode != null)
            VectorPoints.Add(StartNode.transform);

        VectorPoints.AddRange(PathPoints);
        if(EndNode != null)
            VectorPoints.Add(EndNode.transform);
        
        if (VectorPoints != null && VectorPoints.Count >= 2)
        {
            List<Vector2> points = new();
            foreach(Transform thing in VectorPoints)
            {
                points.Add(thing.position);
            }
            
            float lengthFromStart = 0f;
            for (int i = 0; i < points.Count - 1; i++)
            {
                var startDiff = points[i + 1] - points[i];

                lengthFromStart += startDiff.magnitude;
                if (lengthFromStart < TIP_MARGIN && i < points.Count - 1)
                {
                    points.RemoveAt(i); 
                }
                else if (lengthFromStart < TIP_MARGIN && i >= points.Count - 1)
                {
                    points = null;
                    break;
                }
                else if (i > 0 && lengthFromStart >= 1)
                {
                    lengthFromStart -= startDiff.magnitude;
                    var lengthfromI = TIP_MARGIN - lengthFromStart;

                    var nsPoint = Vector2.Lerp(points[i], points[i+1], Mathf.Clamp01(lengthfromI / startDiff.magnitude)); 
                    points[i] = nsPoint;
                    break;
                }
                else
                {
                    var nsPoint = Vector2.Lerp(points[i], points[i+1], Mathf.Clamp01(TIP_MARGIN / startDiff.magnitude));
                    points[i] = nsPoint;
                    break;                    
                }

            }
            
            if (points != null && points.Count > 1)
            {
                lengthFromStart = 0f;
                for (int i = points.Count - 1; i > 1; i--)
                {
                    var endDiff = points[i - 1] - points[i];
                
                    lengthFromStart += Mathf.Abs(endDiff.magnitude);
                    if (lengthFromStart < TIP_MARGIN && i < 1)
                    {
                        points.RemoveAt(i);
                    }
                    else if (lengthFromStart < TIP_MARGIN && i <= 1)
                    {
                        points = null;
                        break;
                    }
                    else if (i < points.Count - 1 && lengthFromStart >= 1)
                    {
                        lengthFromStart -= Mathf.Abs(lengthFromStart);
                        var lengthFromI = TIP_MARGIN - lengthFromStart;

                        var nsPoint = Vector2.Lerp(points[i], points[i - 1], Mathf.Clamp01(-lengthFromI / endDiff.magnitude));
                        points[i] = nsPoint;
                        break;
                    }
                    else
                    {
                        var nsPoint = Vector2.Lerp(points[i], points[i - 1], Mathf.Clamp01(-TIP_MARGIN / endDiff.magnitude));
                        points[i] = nsPoint;
                        break;
                    }
                }
            }

            if (points != null && points.Count > 1)
                Collider.SetPoints(points);
            else
            {
                Collider.enabled = false;
            }
        }
    }
private void SortPoints(List<Transform> list,TrackDirection direction)
    {
        if (sortBy == SortMode.BY_HEIARCHY) return;
        if (direction == TrackDirection.LEFT || direction == TrackDirection.X_BI)
        {
            list.Sort((a, b) => a.position.x.CompareTo(b.position.x));
        }
        else if (direction == TrackDirection.RIGHT)
        {
            list.Sort((a, b) => b.position.x.CompareTo(a.position.x));
        }
        else if (direction == TrackDirection.DOWN || direction == TrackDirection.Y_BI)
        {
            list.Sort((a, b) => a.position.y.CompareTo(b.position.y));
        }
        else if (direction == TrackDirection.UP)
        {
            list.Sort((a, b) => b.position.y.CompareTo(a.position.y));
        }
    }

// Public Utilities
public virtual Vector3 GetPosAtDistance(float Distance, out float remainder)
    {
        Vector3 output = this.transform.position;
        remainder = 0;

        if (VectorPoints == null || VectorPoints.Count < 2)
            return output;
        else output = VectorPoints[^1].position;
        
        if (Distance < 0)
            Distance += this.sectionLength;

        if (Distance > this.sectionLength - DISTANCE_TOLERANCE)
        {
            remainder = Distance - sectionLength;
            Distance = this.sectionLength;
        }
        for (int i = 0; i < VectorPoints.Count - 1; i++)
        {
            Vector3 a = VectorPoints[i].position;
            Vector3 b = VectorPoints[i + 1].position;

            if (segmentLengths[i] <= Mathf.Epsilon)
                continue;

            if (Distance <= segmentLengths[i])
            {
                float t = Distance / segmentLengths[i];
                output = Vector3.Lerp(a,b,t);
                return output;
            }
            else
                Distance -= segmentLengths[i];
        }
        return output;

    }
public virtual Vector3 GetDirectionAtDistance(float distance)
    {
        Vector3 output = Vector3.zero;
        if  (VectorPoints == null || VectorPoints.Count < 2)
            return output;

        distance = Mathf.Clamp(distance, 0f, SectionLength);

        for (int i = 0; i < VectorPoints.Count - 1; i++)
        {
            Vector3 a = VectorPoints[i].position;
            Vector3 b = VectorPoints[i + 1].position;

            if (segmentLengths[i] <= Mathf.Epsilon)
                continue;
            
            if (distance <= segmentLengths[i])
            {
                output = (b - a).normalized;
                return output;
            }
            distance -= segmentLengths[i];
        }
        output = (VectorPoints[^1].position - VectorPoints[^2].position).normalized;
        return output;
    }
public virtual NodeClass GetNextNode(NodeClass prevNode)
    {
        if (prevNode == StartNode)
            return EndNode;
        
        if (prevNode == EndNode)
            return StartNode;
        
        return null;
    }
public virtual NodeClass GetLastNode(NodeClass nextNode)
    {
        return GetNextNode(nextNode);
    }
public virtual bool GetOccupants(ListTarget target)
    {
        switch (target)
        {
            case ListTarget.CarsOnTrack:
                CarsOnTrackList = new();
                WhoOnTrack?.Invoke(this, ListTarget.CarsOnTrack);
                if (CarsOnTrackList.Count > 0 && CarsOnTrackList != null)
                    return true;
                break;
            case ListTarget.LeadUnitsOnTrack:
                LeadUnitsOnTrack = new();
                WhoOnTrack?.Invoke(this, ListTarget.LeadUnitsOnTrack);
                if (LeadUnitsOnTrack.Count > 0 && LeadUnitsOnTrack != null)
                    return true;
                break;
            case ListTarget.TrainsOnTrack:
                TrainsOnTrack = new();
                WhoOnTrack?.Invoke(this, ListTarget.TrainsOnTrack);
                if (TrainsOnTrack.Count > 0 && TrainsOnTrack != null)
                    return true;
                break;

        }
        return false;
    }

// Internal Utilities
private void GetLengths()
    {
        List<float> output = new();

        for (int i = 0; i < VectorPoints.Count - 1; i++)
        {
            Vector3 a = VectorPoints[i].position;
            Vector3 b = VectorPoints[i + 1].position;

            float length = Vector3.Distance(a, b);
            output.Add(length);
        }
        segmentLengths = new List<float>(output);
        sectionLength = segmentLengths.Sum();
    }

// Debug functions
private void OnDrawGizmos()
    {
        if (VectorPoints != null)
        {
            Gizmos.color = UnityEngine.Color.white;

            for (int i = 0; i < VectorPoints.Count - 1; i++)
            {
                if (VectorPoints[i] == null || VectorPoints[i+1] == null)
                    continue;
                
                Gizmos.DrawLine(
                    VectorPoints[i].position,
                    VectorPoints[i+1].position
                );
            }   
        }

        if (PathPoints != null)
        {
            Gizmos.color = UnityEngine.Color.purple;

            foreach (Transform point in PathPoints)
            {
                if (point == null)
                    continue;
                
                Gizmos.DrawSphere(
                    point.position,
                    0.3f
                );
            }
        }

        if (StartNode != null)
        {
            Gizmos.color = UnityEngine.Color.orange;

            Gizmos.DrawSphere(
                StartNode.NodePosition,
                0.3f
            );
        }

        if (EndNode != null)
        {
            Gizmos.color = UnityEngine.Color.red;

            Gizmos.DrawSphere(
                EndNode.NodePosition,
                0.3f
            );
        }
    }

private void OnMouseDown()
    {
        if (TrainsOnTrack.Count < 1 || !GetMousePos(out Vector3 mousePos) || !WorldToTrack(mousePos, out float distance, out Vector3 point))
            return;
        else TrackClicked?.Invoke(this, distance);
    }
private bool GetMousePos(out Vector3 pos)
    {
        var output = false;
        pos = Vector3.zero;
        if (Camera.main == null)
        {
            Debug.LogError("No Main cam set");
        }

        Ray ray = Camera.main.ScreenPointToRay(Input.mousePosition);
        Vector3 planePoint;
        if (VectorPoints.Count > 0)
        {
            planePoint = VectorPoints[0].position;
        }
        else
        {
            planePoint = transform.position;
        }

        Plane trackPlane = new Plane(Vector3.forward, planePoint);
        if (trackPlane.Raycast(ray, out float distance))
        {
            pos = ray.GetPoint(distance);
            Debug.Log($"Click occured @ {pos}");
            output = true;
        }
        return output;
    }
private bool WorldToTrack(Vector3 worldPos, out float distance, out Vector3 closestPoint)
    {
        var success = false;
        distance = 0;
        closestPoint = Vector3.zero;

        if (VectorPoints == null || VectorPoints.Count < 2)
            return success;

        var bestSquareDistance = Mathf.Infinity;
        var distanceBeforeSegment = 0f;

        for (int i = 0; i < VectorPoints.Count - 1; i++)
        {
            var a = VectorPoints[i].position;
            var b = VectorPoints[i + 1].position;
            var segment = b - a;
        
            var lengthSquared = segment.sqrMagnitude;

            if (lengthSquared <=  Mathf.Epsilon)
                continue;
            
            var t = Mathf.Clamp01(Vector3.Dot(worldPos - a, segment) / lengthSquared);
            var candidate = a + t * segment;
            var squareDistance = (worldPos - candidate).sqrMagnitude;

            if (squareDistance < bestSquareDistance)
            {
                bestSquareDistance = squareDistance;
                closestPoint = candidate;
                distance = distanceBeforeSegment + t * SegmentLengths[i];
                success = true;
            }
            distanceBeforeSegment += SegmentLengths[i];
        }
        return success;
    }
}
