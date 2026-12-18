using System;
using System.Collections;
using System.Collections.Generic;
using Unity.Hierarchy;
using Unity.VisualScripting;
using UnityEngine;

public class TestTrainScript : MonoBehaviour
{


private const float DISTANCE_TOLERANCE = 0.0001f;
private const float COLLISION_TOLERANCE = 0.001f;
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

// unity units per second
[SerializeField] float speed = 2f;
[SerializeField] float distanceFromStart;
[SerializeField] private float _targetPos;
[SerializeField] TrainDirection trainDirection;
[SerializeField] LocoOrientation locoOrientation;
[SerializeField] private bool HasNewTarget = false;
[SerializeField] private NodeClass.PointState expectedPoint;
[SerializeField] private TrackClass occupiedTrack;

private NodeClass _lastNode;
private NodeClass _nextNode;
public NodeClass LastNode => _lastNode;
public NodeClass NextNode => _nextNode;

public TrackClass OccupiedTrack => occupiedTrack;
private TrackClass lastTrack;
public TrackClass LastTrack => lastTrack;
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
            if (value <= DISTANCE_TOLERANCE)
                _distanceLeft = 0f;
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
private void Update()
    {
        if (OccupiedTrack == null)
            return;
        
        if (HasNewTarget)
            OnNewTargetSet();
        
    
    MoveTrain();
    }
    void OnEnable()
    {
        TrackClass.WhoOnTrack += OnTrackAskforOccupants;
    }
    void OnDisable()
    {
        TrackClass.WhoOnTrack -= OnTrackAskforOccupants;       
    }
    private void Start()
    {
        StartCoroutine(DemoSequence());
    }
private void MoveTrain()
    {
        SpeedSet();

        if (DistanceLeft <= DISTANCE_TOLERANCE) return;

        float direction = trainDirection == TrainDirection.REVERSE ? -1f : 1f;

        float stepDistance = Mathf.Min(speed * Time.deltaTime, DistanceLeft);
        float NewDistance = DistanceFromStart + (stepDistance * direction);
        DistanceLeft -= stepDistance;

        if (NewDistance >= OccupiedTrack.SectionLength - DISTANCE_TOLERANCE)
        {
            float remainder = Mathf.Max(0f, NewDistance - OccupiedTrack.SectionLength);

            DistanceFromStart = OccupiedTrack.SectionLength;
            transform.position = OccupiedTrack.GetPosAtDistance(DistanceFromStart, out _);
            RotationSet();

            OnNextNodeReached(remainder);
            return;
        }

        if (NewDistance <= DISTANCE_TOLERANCE)
        {
            float remainder = Mathf.Max(-NewDistance);

            DistanceFromStart = 0f;
            transform.position = OccupiedTrack.GetPosAtDistance(DistanceFromStart, out _);
            RotationSet();

            OnNextNodeReached(remainder);
            return;
        }

        DistanceFromStart = NewDistance;
        transform.position = OccupiedTrack.GetPosAtDistance(DistanceFromStart, out _);
        RotationSet();
        OccupiedTrack.VisualScript.UpdateColours();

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
        Vector3 rotationVect = OccupiedTrack.GetDirectionAtDistance(DistanceFromStart);

        if (locoOrientation == LocoOrientation.REVERSE)
            this.GetComponent<SpriteRenderer>().flipX = true;
        else
            this.GetComponent<SpriteRenderer>().flipX = false;
        
        float angle = Mathf.Atan2(rotationVect.y, rotationVect.x) * Mathf.Rad2Deg;

        transform.rotation = Quaternion.Euler(0f, 0f, angle);
    }
private void OnNextNodeReached(float remainder)
    {
        NodeClass reachedNode = null;
        bool hasRev = false;

        if (trainDirection == TrainDirection.REVERSE)
            {
                reachedNode = OccupiedTrack.StartNode;

                if (reachedNode.Type == NodeClass.NodeType.POINT_IN)
                    hasRev = true;
            }

        else
        {
            reachedNode = OccupiedTrack.EndNode;
            
            if (reachedNode.Type == NodeClass.NodeType.POINT_OUT)
                hasRev = true;
        }
        if (reachedNode == null)
        {
            Debug.Log($"Reached Node on track {OccupiedTrack.name} null");
            DistanceLeft = 0;
            return;
        }

        Debug.Log($"OccupiedTrack: {OccupiedTrack.name}");

        List<TrackClass> nextSections = reachedNode.GetNextSections(OccupiedTrack);

        if (nextSections == null || nextSections.Count == 0)
        {
            Debug.Log($"Node {reachedNode.name} has no available sections");
            DistanceLeft = 0f;
            return;
        }

        Debug.Log($"Reached Node {reachedNode.name}, which has {nextSections.Count} tracks available");

        TrackClass nextTrack = null;

        NodeClass.PointState checkAgainst;

        if (reachedNode.NodeMOO == NodeClass.NodusOperandi.TRAIN_SET_POINT)
            {   
                checkAgainst = expectedPoint;
                if (reachedNode.SetPointState(expectedPoint))
            {
                foreach (TrackClass track in reachedNode.ConnectedTracks)
                {
                    track.VisualScript.UpdateColours();
                }
            }
            }      
        else
            checkAgainst = reachedNode.NodeState;
        
        if (!hasRev || checkAgainst == NodeClass.PointState.NORMAL_LOCKED || checkAgainst == NodeClass.PointState.NORMAL_UNLOCKED)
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
                foreach(TrackClass item in nextSections)
                {
                    print ($"{item.name} available");
                }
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
        lastTrack = OccupiedTrack;
        occupiedTrack = nextTrack;
        lastTrack.VisualScript.UpdateColours();
        occupiedTrack.VisualScript.UpdateColours();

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

        transform.position = OccupiedTrack.GetPosAtDistance(distanceFromStart, out _);
        RotationSet();

    }
private void SpeedSet()
    {
        if (speed > 0.5f && DistanceLeft <= 8)
            speed -= 0.01f;
        else if (speed < 3 && DistanceLeft >5)
            speed += 0.01f;

        speed = Mathf.Clamp(speed, 0.5f, 3f);
    }
private void OnTrackAskforOccupants(TrackClass track)
    {
        if (track != OccupiedTrack)
            return;
        else
            track.VehicleList.Add(this.gameObject);
    }
IEnumerator DemoSequence()
    {
        expectedPoint = NodeClass.PointState.NORMAL_LOCKED;
        TargetPosition = 30;
        locoOrientation = LocoOrientation.NORMAL;
        HasNewTarget = true;

        yield return new WaitUntil(() => (DistanceLeft <= DISTANCE_TOLERANCE));

        TargetPosition = -25;
        locoOrientation = LocoOrientation.REVERSE;
        HasNewTarget = true;

        yield return new WaitUntil(() => (DistanceLeft <= DISTANCE_TOLERANCE));

        expectedPoint = NodeClass.PointState.REVERSE_LOCKED;
        TargetPosition = 30;
        locoOrientation = LocoOrientation.NORMAL;
        HasNewTarget = true;

        yield return new WaitUntil(() => (DistanceLeft <= DISTANCE_TOLERANCE));

        TargetPosition = -25;
        locoOrientation = LocoOrientation.REVERSE;
        HasNewTarget = true;
    }
}
