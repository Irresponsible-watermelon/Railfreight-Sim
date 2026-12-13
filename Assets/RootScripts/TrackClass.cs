using UnityEngine;
using System.Collections.Generic;
using System.Linq;

[ExecuteAlways]
public abstract class TrackClass : MonoBehaviour
{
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
    [SerializeField] public NodeClass StartNode;
    [SerializeField] public NodeClass EndNode;
    [SerializeField] private TrackDirection Direction;
    [SerializeField] private SortMode sortBy = SortMode.BY_DIRECTION;
    [SerializeField] private bool hasPathPoints;
    [SerializeField] private GameObject pathPointContainer;
    [SerializeField] private NodeClass.TrackRelationshipToNode relToStartNode;
    [SerializeField] private NodeClass.TrackRelationshipToNode relToEndNode; 
    private float sectionLength;

    public bool HasPathPoints => hasPathPoints;
    public TrackDirection direction => Direction; 
    public float SectionLength => sectionLength;
    public List<float> SegmentLengths = new();

    // Vector points = path points + node points
    public List<Transform> PathPoints = new();
    private List<Transform> VectorPoints = new();
    public Transform PathPointContainer => pathPointContainer.transform;

    //Utility methods
    public virtual Vector3 GetNewPos(float travelDistance, out float remainder)
    {
        Vector3 output = VectorPoints[^1].position;
        remainder = 0;

        if (travelDistance < 0)
            travelDistance += this.sectionLength;

        if (travelDistance > this.sectionLength)
        {
            remainder = travelDistance - sectionLength;
            travelDistance = this.sectionLength;
        }
        if (VectorPoints == null || VectorPoints.Count < 2)
            return output;
        
        for (int i = 0; i < VectorPoints.Count - 1; i++)
        {
            Vector3 a = VectorPoints[i].position;
            Vector3 b = VectorPoints[i + 1].position;

            if (SegmentLengths[i] <= Mathf.Epsilon)
                continue;

            if (travelDistance <= SegmentLengths[i])
            {
                float t = travelDistance / SegmentLengths[i];
                output = Vector3.Lerp(a,b,t);
                return output;
            }
            else
                travelDistance -= SegmentLengths[i];
        }
        return output;

    }
    public virtual float FindTrainDistance(Vector3 trainPosition)
    {
        return Vector3.Distance(StartNode.NodePosition, trainPosition);
    }
    public Vector3 GetDirectionAtDistance(float distance)
    {
        Vector3 output = Vector3.zero;
        if  (VectorPoints == null || VectorPoints.Count < 2)
            return output;

        distance = Mathf.Clamp(distance, 0f, SectionLength);

        for (int i = 0; i < VectorPoints.Count - 1; i++)
        {
            Vector3 a = VectorPoints[i].position;
            Vector3 b = VectorPoints[i + 1].position;

            if (SegmentLengths[i] <= Mathf.Epsilon)
                continue;
            
            if (distance <= SegmentLengths[i])
            {
                output = (b - a).normalized;
                return output;
            }
            distance -= SegmentLengths[i];
        }
        output = (VectorPoints[^1].position - VectorPoints[^2].position).normalized;
        return output;

    }
    public NodeClass GetNextNode(NodeClass prevNode)
    {
        if (prevNode == StartNode)
            return EndNode;
        
        if (prevNode == EndNode)
            return StartNode;
        
        return null;
    }
    public NodeClass GetLastNode(NodeClass nextNode)
    {
        return GetNextNode(nextNode);
    }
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
        SegmentLengths = new List<float>(output);
        sectionLength = SegmentLengths.Sum();
    }
    public void GetPoints()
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
        
        if(StartNode != null)
            VectorPoints.Add(StartNode.transform);
        VectorPoints.AddRange(PathPoints);
        if(EndNode != null)
            VectorPoints.Add(EndNode.transform);
        
        if (sortBy == SortMode.BY_DIRECTION)
        {
            SortPoints(PathPoints, this.Direction);
            SortPoints(VectorPoints, this.Direction);            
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
    private void OnDrawGizmos()
    {
        if (VectorPoints != null)
        {
            Gizmos.color = Color.white;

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
            Gizmos.color = Color.purple;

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
            Gizmos.color = Color.orange;

            Gizmos.DrawSphere(
                StartNode.NodePosition,
                0.3f
            );
        }

        if (EndNode != null)
        {
            Gizmos.color = Color.red;

            Gizmos.DrawSphere(
                EndNode.NodePosition,
                0.3f
            );
        }
    }
    // Lifecycle functions
    protected virtual void OnEnable()
    {
        GetPoints();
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
        Debug.Log($"Section: {this.name}, Start Node: {StartNode.name}, End Node: {EndNode.name}, Path points: {PathPoints.Count}, Vector points: {VectorPoints.Count}");
    }
}
