using System.Collections.Generic;
using Unity.VisualScripting;
using UnityEngine;

public class TestTrainScript : MonoBehaviour
{

public enum TrainDirection
    {
        FORWARDS,
        REVERSE,
    }
public enum LocoOrientation
    {
        NORMAL,
        REVERSE,
    }
[SerializeField] TrackClass OccupiedTrack;
// unity units per second
[SerializeField] float speed = 2f;
[SerializeField] float distanceFromStart;
[SerializeField] private float _targetPos;
[SerializeField] TrainDirection trainDirection;
[SerializeField] LocoOrientation locoOrientation;
[SerializeField] private bool HasNewTarget = false;
[SerializeField] private NodeClass.PointState expectedPoint;

private NodeClass _lastNode;
private NodeClass _nextNode;
public NodeClass LastNode => _lastNode;
public NodeClass NextNode => _nextNode;
private float DistanceFromStart
    {
        get => distanceFromStart;
        set
        {
        distanceFromStart = Mathf.Clamp(
            value,
            0f,
            OccupiedTrack.SectionLength);
        }
    }
    
private float _distanceLeft;
public float DistanceLeft
    {
        get => _distanceLeft;
        set
        {
            if (value < 0)
                _distanceLeft = 0;
            else _distanceLeft = value;
        }

    }
public float TargetPosition
    {
        get => _targetPos;
        set
        {
            _targetPos = value;
            OnNewTargetSet();
        }
    }
private float TrainDistance => OccupiedTrack.FindTrainDistance(this.transform.position);
private void Update()
    {
        if (OccupiedTrack == null)
            return;
        
        if (HasNewTarget)
            OnNewTargetSet();
        
    
    MoveTrain();
    }
private void MoveTrain()
    {
        SpeedSet();

        if (DistanceLeft <= 0f) return;

        float direction = trainDirection == TrainDirection.REVERSE ? -1f : 1f;

        float stepDistance = Mathf.Min(speed * Time.deltaTime * direction, DistanceLeft);
        float NewDistance = DistanceFromStart + (stepDistance * direction);
        DistanceLeft -= stepDistance;

        if (NewDistance >= OccupiedTrack.SectionLength)
        {
            float remainder = NewDistance - OccupiedTrack.SectionLength;

            DistanceFromStart = OccupiedTrack.SectionLength;
            transform.position = OccupiedTrack.GetNewPos(DistanceFromStart, out _);
            RotationSet();

            OnNextNodeReached(remainder);
            return;
        }

        if (NewDistance <= 0f)
        {
            float remainder = -NewDistance;

            DistanceFromStart = 0f;
            transform.position = OccupiedTrack.GetNewPos(DistanceFromStart, out _);
            RotationSet();

            OnNextNodeReached(remainder);
            return;
        }

        DistanceFromStart = NewDistance;
        transform.position = OccupiedTrack.GetNewPos(DistanceFromStart, out _);
        RotationSet();

    }
private void OnNewTargetSet()
    {
        if (OccupiedTrack == null) return;
        
        DistanceLeft = Mathf.Abs(TargetPosition);

        if (TargetPosition < 0)
            trainDirection = TrainDirection.REVERSE;
        else trainDirection = TrainDirection.FORWARDS;

        HasNewTarget = false;
    }
private void RotationSet()
    {
        Vector3 rotationVect = OccupiedTrack.GetDirectionAtDistance(TrainDistance);

        if ((trainDirection == TrainDirection.REVERSE && locoOrientation == LocoOrientation.NORMAL) || (trainDirection == TrainDirection.FORWARDS && locoOrientation == LocoOrientation.REVERSE))
            rotationVect *= -1;
        
        float angle = Mathf.Atan2(rotationVect.y, rotationVect.x) * Mathf.Rad2Deg;

        transform.rotation = Quaternion.Euler(0f, 0f, angle);
    }
private void SetLastNode()
    {
        if (OccupiedTrack == null) return;

        _lastNode = OccupiedTrack.GetLastNode(NextNode);
    }
private void SetNextNode()
    {
        if (OccupiedTrack == null) return;

        _nextNode = OccupiedTrack.GetNextNode(LastNode);
    }
private void OnNextNodeReached(float remainder)
    {
        NodeClass reachedNode;

        if (trainDirection == TrainDirection.REVERSE)
            reachedNode = OccupiedTrack.StartNode;
        else
            reachedNode = OccupiedTrack.EndNode;

        List<TrackClass> nextSections = reachedNode.GetNextSections(OccupiedTrack);

        Debug.Log($"Reached Node {reachedNode.name}, which has {nextSections.Count} tracks available");

        TrackClass nextTrack = null;

        NodeClass.PointState checkAgainst;

        if (reachedNode.NodeMOO == NodeClass.NodusOperandi.TRAIN_SET_POINT)
            checkAgainst = expectedPoint;
        else
            checkAgainst = reachedNode.NodeState;
        
        if (checkAgainst == NodeClass.PointState.NORMAL_LOCKED || checkAgainst == NodeClass.PointState.NORMAL_UNLOCKED)
        {
            nextTrack = nextSections[0];
        }
        else if (checkAgainst == NodeClass.PointState.REVERSE_LOCKED || checkAgainst == NodeClass.PointState.REVERSE_UNLOCKED)
            if (nextSections.Count >= 2)
            {
                nextTrack = nextSections[1];
            }
            else
            {
                Debug.Log("Reverse route unavailable");
                DistanceLeft = 0;
                return;
            }
        
        if (nextTrack == null)
        {
            DistanceLeft = 0;
            return;
        }

        EnterNextSection(nextTrack, reachedNode, remainder);
    }
private void EnterNextSection(TrackClass nextTrack, NodeClass entryNode, float remainder)
    {
        OccupiedTrack = nextTrack;

        if (entryNode == nextTrack.StartNode)
        {
            trainDirection = TrainDirection.FORWARDS;
            DistanceFromStart = remainder;
        }
        else if (entryNode == nextTrack.EndNode)
        {
            trainDirection = TrainDirection.REVERSE;
            DistanceFromStart = nextTrack.SectionLength - remainder;
        } 

    }
private void SpeedSet()
    {
        return;
    }
}
