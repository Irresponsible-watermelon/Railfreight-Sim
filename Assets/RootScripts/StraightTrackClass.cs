using UnityEngine;
using System.Collections.Generic;
using System.Linq;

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

[SerializeField] private NodeClass StartNode;
[SerializeField] private NodeClass EndNode;
[SerializeField] private TrackDirection Direction;

public TrackDirection direction => Direction; 
public List<Transform> setPathPoints = new();
private List<Transform> truePathPoints = new();

public virtual float GetPathLength()
    {
        float length = 0f;
        
        for (int i = 0; i < setPathPoints.Count; i++)
        {
            length += Vector3.Distance(setPathPoints[i].transform.position, setPathPoints[i + 1].transform.position);
        }

        return length;
    }

public void Points()
    {
        setPathPoints = new();
        for (int i = 0; i < transform.childCount; i++)
        {
            setPathPoints.Add(transform.GetChild(i));
        }
        setPathPoints.Add(StartNode.transform);
        setPathPoints.Add(EndNode.transform);

        SortPoints(this.Direction);
    }
private void SortPoints(TrackDirection direction)
    {
        if (direction == TrackDirection.LEFT || direction == TrackDirection.X_BI)
        {
            setPathPoints.Sort((a, b) => a.position.x.CompareTo(b.position.x));
        }
        else if (direction == TrackDirection.RIGHT)
        {
            setPathPoints.Sort((a, b) => b.position.x.CompareTo(a.position.x));
        }
        else if (direction == TrackDirection.DOWN || direction == TrackDirection.Y_BI)
        {
            setPathPoints.Sort((a, b) => a.position.y.CompareTo(b.position.y));
        }
        else if (direction == TrackDirection.UP)
        {
            setPathPoints.Sort((a, b) => b.position.y.CompareTo(a.position.y));
        }
    }
}
