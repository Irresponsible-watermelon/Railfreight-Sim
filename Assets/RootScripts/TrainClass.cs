using UnityEngine;
using System.Collections.Generic;
using System;
using Unity.VisualScripting;


[System.Serializable]
public class MovementRecord
{
    public TrackClass track;
    public float startDistance;
    public float endDistance;
}
public class TrainClass : MonoBehaviour
{
// Enums

public enum Direction
    {
        FORWARDS,
        REVERSE
    }

// Consts
public const float DISTANCE_TOLERANCE = 0.0001f;
public const float COLLISION_TOLERANCE = 0.001f;

public const float CAR_LENGTH = 3f;
public const float CAR_WIDTH = 0.7f;
public const float COUPLER_SIZE = 0.1f;

// Serialized Fields 
[SerializeField] private List<CarClass> _consist = new();
[SerializeField] private TrackClass _leadOccupiedTrack;
[SerializeField] private List<TrackClass> _trailingOccupiedTracks;
[SerializeField] private bool HasNewTarget;
[SerializeField] private NodeClass.PointState _expectedPointState;
[SerializeField] private CarClass carPrefab;
[SerializeField] private TrainClass trainPrefab;
private float _distanceLeft;
private float _targetPos;
private Direction _trainDirection;
private float _leadDistanceFromStart;
private TrackClass _lastLeadOccupiedTrack;
private List<MovementRecord> _movementsList = new();

// public static variables 
public IReadOnlyList<CarClass> Consist => _consist;
// LeadOccupiedTrack, previousDistanceLeft, newDistanceLeft
public static event Action<TrackClass, float, float> OnMovement;
public CarClass LeadingCar
    {
        get
        {
            if (Consist[0].isLeading)
                return Consist[0];
            else if (Consist[^1].isLeading)
                return Consist[^1];
            else return null;
        }
    }
public TrackClass LeadOccupiedTrack => _leadOccupiedTrack;
public List<TrackClass> TrailingOccupiedTracks => _trailingOccupiedTracks;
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
public float TargetPos
    {
        get => _targetPos;
        set
        {
            _targetPos = value;
            OnNewTargetSet();
        }
    }
public Direction TrainDirection => _trainDirection;
public float LeadDistanceFromStart
    {
        get => _leadDistanceFromStart;
        set
        {
        _leadDistanceFromStart = Mathf.Clamp(
            value,
            0f,
            LeadOccupiedTrack.SectionLength);
        }
    }
public NodeClass.PointState ExpectedPointState => _expectedPointState;

// private fields
private float Speed;
private TrackClass LastLeadOccupiedTrack => _lastLeadOccupiedTrack;


// Consist management
bool InsertCar(CarClass Car, int indexPos, bool nullCheckOverride = false)
    {
        var success = false;
        if (indexPos == 0)
            Consist[0].SetLeadingState(false);
        if (!IsCarInTrain(Car, nullCheckOverride) && ((Consist[indexPos] != null) || nullCheckOverride))
        {
            _consist.Insert(indexPos, Car);
            Car.SetParentTrain(this);
            if (Consist[indexPos] == Car)
                success = true;
        }
        if (indexPos == 0)
            Consist[0].SetLeadingState(true);
        return success;
    }
bool RemoveCar(CarClass Car, out int indexPos)
    {
        var success = false;
        indexPos = 0;
        if (Car != null && IsCarInTrain(Car) && Consist != null && Consist.Count > 0)
        {
            for (int i = 0; i < Consist.Count; i++)
            {
                if (Consist[i] == Car)
                {
                    indexPos = i;
                    success = true;
                    break;
                }
            }
        }
        if (success)
        {
            _consist.Remove(Car);
            Car.SetParentTrain(null);
            if (indexPos == 0)
                Consist[0].SetLeadingState(true);
            return success;        
        }
        return success;
    }
bool JoinTrain(TrainClass trainToAdd, bool atRear)
    {
        var success = false;

        if (trainToAdd != null && trainToAdd.Consist != null && trainToAdd.Consist.Count > 0)
        {
            if (atRear)
            {
                trainToAdd.Consist[0].SetLeadingState(false);
                foreach (CarClass Car in trainToAdd.Consist)
                {
                    Car.SetParentTrain(this);
                }
                _consist.AddRange(trainToAdd.Consist);
                Destroy(trainToAdd.gameObject);
                success = true;
            }
            else
            {
                Consist[0].SetLeadingState(false);
                foreach (CarClass Car in trainToAdd.Consist)
                {
                    Car.SetParentTrain(this);
                }
                _consist.InsertRange(0, trainToAdd.Consist);
                Destroy(trainToAdd.gameObject);
                success = true;
                Consist[0].SetLeadingState(true);
                
            }
        }
        return success;
    }
bool SeparateTrains(bool fromStart, int carsToSeperate, ref TrainClass newTrain)
    {
        var success = false;
        if (carsToSeperate < Consist.Count)
        {
            if (!fromStart)
            {
                if (newTrain != null)
                    Destroy(newTrain.gameObject);
                newTrain = Instantiate(trainPrefab);
                var iteration = 0;
                for (int x = Consist.Count - carsToSeperate; x > 0; x--)
                {
                    Consist[x].SetParentTrain(newTrain);
                    newTrain.InsertCar(Consist[x], iteration, true);
                    iteration++;
                }
                _consist.RemoveRange(Consist.Count - carsToSeperate, carsToSeperate);
                newTrain.Consist[0].SetLeadingState(true);
                success = true;
            }
            else
            {
                if (newTrain != null)
                    Destroy(newTrain);
                newTrain = Instantiate(trainPrefab);
                for (int i = 0; i < carsToSeperate; i++)
                {
                    Consist[i].SetParentTrain(newTrain);
                    newTrain.InsertCar(Consist[i], i, true);
                }
                _consist.RemoveRange(0, carsToSeperate);
                Consist[0].SetLeadingState(true);
                success = true;
            }
        }
        return success;
    }
bool IsCarInTrain(CarClass car, bool Override = false)
{
    if (Override)
        return true;
    var output = false;

    if (car != null && Consist != null && Consist.Count > 0)
    {
        foreach (CarClass CheckCar in Consist)
        {
            if (CheckCar == car)
            {
                output = true;
                if (CheckCar.ParentTrain != this)
                    CheckCar.SetParentTrain(this);
                break;
            }
        }
    }
    return output;
}

// Movement Management

private void OnNewTargetSet()
    {
        if (LeadOccupiedTrack == null) return;
        
        DistanceLeft = Mathf.Abs(TargetPos);

        if (TargetPos < 0)
            _trainDirection = Direction.REVERSE;
        else _trainDirection = Direction.FORWARDS;

        HasNewTarget = false;
    }
private void MoveLeadingUnit()
    {
        SpeedSet();

        if (DistanceLeft <= DISTANCE_TOLERANCE) return;

        float direction = TrainDirection == Direction.REVERSE ? -1f : 1f;

        float stepDistance = Mathf.Min(Speed * Time.deltaTime, DistanceLeft);
        float NewDistance = LeadDistanceFromStart + (stepDistance * direction);
        DistanceLeft -= stepDistance;

        if (NewDistance >= LeadOccupiedTrack.SectionLength - DISTANCE_TOLERANCE)
        {
            float remainder = Mathf.Max(0f, NewDistance - LeadOccupiedTrack.SectionLength);

            LeadDistanceFromStart = LeadOccupiedTrack.SectionLength;
            LeadingCar.transform.position = LeadOccupiedTrack.GetPosAtDistance(LeadDistanceFromStart, out _);

            OnNextNodeReached(remainder);
            return;
        }

        if (NewDistance <= DISTANCE_TOLERANCE)
        {
            float remainder = Mathf.Max(-NewDistance);

            LeadDistanceFromStart = 0f;
            LeadingCar.transform.position = LeadOccupiedTrack.GetPosAtDistance(LeadDistanceFromStart, out _);

            OnNextNodeReached(remainder);
            return;
        }

        float prevDistance = LeadDistanceFromStart;
        LeadDistanceFromStart = NewDistance;
        LeadingCar.transform.position = LeadOccupiedTrack.GetPosAtDistance(LeadDistanceFromStart, out _);
        LeadOccupiedTrack.VisualScript.UpdateColours();

        OnMovement?.Invoke(LeadOccupiedTrack, prevDistance, LeadDistanceFromStart);

    }

private void OnNextNodeReached(float remainder)
    {
        NodeClass reachedNode = null;
        bool hasRev = false;

        if (TrainDirection == Direction.REVERSE)
            {
                reachedNode = LeadOccupiedTrack.StartNode;

                if (reachedNode != null && reachedNode.Type == NodeClass.NodeType.POINT_IN)
                    hasRev = true;
            }

        else
        {
            reachedNode = LeadOccupiedTrack.EndNode;
            
            if (reachedNode != null && reachedNode.Type == NodeClass.NodeType.POINT_OUT)
                hasRev = true;
        }
        if (reachedNode == null)
        {
            Debug.Log($"Reached Node on track {LeadOccupiedTrack.name} null");
            DistanceLeft = 0;
            return;
        }

        Debug.Log($"OccupiedTrack: {LeadOccupiedTrack.name}");

        List<TrackClass> nextSections = reachedNode.GetNextSections(LeadOccupiedTrack);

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
                checkAgainst = ExpectedPointState;
                if (reachedNode.SetPointState(ExpectedPointState))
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
        {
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
        _lastLeadOccupiedTrack = LeadOccupiedTrack;
        _leadOccupiedTrack = nextTrack;
        LastLeadOccupiedTrack.VisualScript.UpdateColours();
        LeadOccupiedTrack.VisualScript.UpdateColours();

        if (entryNode == nextTrack.StartNode)
        {
            _trainDirection = Direction.FORWARDS;
            _leadDistanceFromStart = remainder;
        }
        else if (entryNode == nextTrack.EndNode)
        {
            _trainDirection = Direction.REVERSE;
            _leadDistanceFromStart = nextTrack.SectionLength - remainder;
        } 

        LeadingCar.transform.position = LeadOccupiedTrack.GetPosAtDistance(LeadDistanceFromStart, out _);

    }
void SpeedSet()
{}
void RecordMovement(TrackClass Track, float StartDistance, float EndDistance)
    {
        _movementsList.Add(new MovementRecord
        {
           track = Track,
           startDistance = StartDistance,
           endDistance = EndDistance 
        });
        Debug.Log($"Movement recorded: {_movementsList[^1]}");
    
    }
public bool GetPosBehind(float DistanceBehind, out TrackClass Track, out float DistanceFromTrackStart)
    {
        float remainingDistance = 0;
        float distanceTravelled = 0;
        MovementRecord prevRecord = null;
        MovementRecord latestRecord = null;
        int direction;

        if (_movementsList == null || _movementsList.Count == 0)
        {
            Track = null;
            DistanceFromTrackStart = 0;
            return false;
        }

        for (int i = _movementsList.Count; i < _movementsList.Count; i--)
        {
            if (latestRecord != null)
                prevRecord = latestRecord;
            latestRecord = _movementsList[i];

            distanceTravelled = _movementsList[i].startDistance - _movementsList[i].endDistance;
            remainingDistance += Mathf.Abs(distanceTravelled);
            if (remainingDistance >= DistanceBehind)
                break;

        }
        Track = latestRecord.track;
        if (distanceTravelled < 0)
            direction = 1;
        else
            direction = -1;
        Track = latestRecord.track;
        DistanceFromTrackStart = latestRecord.endDistance - (remainingDistance * direction);
        
        if (_movementsList.Count > Consist.Count)
        {
            _movementsList.RemoveRange(0,_movementsList.Count - Consist.Count);
        }
        
        if (Track != null)
            return true;
        else return false;
                
    }
void DisseminateMovement()
    {
    }

void OnTrackAskforOccupants(TrackClass track, TrackClass.ListTarget target)
    {
        if (track != null && target ==  TrackClass.ListTarget.TrainsOnTrack)
        {
            foreach (TrackClass compTrack in TrailingOccupiedTracks)
            {
                if (compTrack == track)
                {
                    track.TrainsOnTrack.Add(this);
                    return;
                }
            }
        }
    }

// LifeCycle

void OnEnable()
    {
        TrackClass.WhoOnTrack += OnTrackAskforOccupants;
    }
void OnDisable()
    {
        TrackClass.WhoOnTrack -= OnTrackAskforOccupants;
    }
}
