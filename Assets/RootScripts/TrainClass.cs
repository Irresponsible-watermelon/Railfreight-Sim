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
public const float COUPLING_TOLERANCE = 0.2f;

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
public event Action<TrainClass> OnMovement;
public CarClass LeadingCar
    {
        get
        {
            if (Consist == null || Consist.Count == 0)
                return null;

            if (Consist[0] != null && Consist[0].isLeading)
                return Consist[0];
            else if (Consist[^1] != null && Consist[^1].isLeading)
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
public virtual bool InsertCar(CarClass Car, int indexPos, bool nullCheckOverride = false)
    {
        if (Car == null)
        {
            Debug.LogError("Cannot insert a null car", this);
            return false;
        }
        if (indexPos < 0 || indexPos > Consist.Count)
        {
            Debug.LogError($"Invalid consist index: {indexPos}", this);
            return false;
        }
        if (!nullCheckOverride && IsCarInTrain(Car))
            return false;

        if (indexPos == 0 && Consist.Count > 0 && Consist[0] != null)
            Consist[0].SetLeadingState(false);

        _consist.Insert(indexPos, Car);
        if (indexPos == 0)
            Car.SetLeadingState(true);

        RefreshConsistCarLinks();
        return Consist[indexPos] == Car;
    }
public virtual bool RemoveCar(CarClass Car, out int indexPos)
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
            RefreshConsistCarLinks();
            NotifyMovement();
            return success;        
        }
        return success;
    }
public virtual bool JoinTrain(TrainClass trainToAdd, bool atRear)
    {
        var success = false;

        if (trainToAdd != null && trainToAdd.Consist != null && trainToAdd.Consist.Count > 0)
        {
            if (atRear)
            {
                trainToAdd.Consist[0].SetLeadingState(false);
                _consist.AddRange(trainToAdd.Consist);
                RefreshConsistCarLinks();
                Destroy(trainToAdd.gameObject);
                success = true;
            }
            else
            {
                Consist[0].SetLeadingState(false);
                _consist.InsertRange(0, trainToAdd.Consist);
                Consist[0].SetLeadingState(true);
                RefreshConsistCarLinks();
                Destroy(trainToAdd.gameObject);
                success = true;
            }

            if (success)
                NotifyMovement();
        }
        return success;
    }
public virtual bool JoinTrainAtRearAsNewLead(TrainClass trainToAdd)
    {
        if (trainToAdd == null || trainToAdd == this || Consist.Count == 0 ||
            trainToAdd.Consist == null || trainToAdd.Consist.Count != 1)
        {
            Debug.LogError("A runaround join requires a non-empty train and a single-car incoming train.", this);
            return false;
        }

        CarClass joiningLead = trainToAdd.LeadingCar;
        if (LeadingCar == null || LeadingCar != Consist[0] ||
            joiningLead == null || joiningLead != trainToAdd.Consist[0])
        {
            Debug.LogError("The runaround join requires both trains to have their leading car at consist index zero.", this);
            return false;
        }

        float couplingDistance = Consist.Count * (CAR_LENGTH + COUPLER_SIZE);
        if (!TryGetPosBehind(
                couplingDistance,
                out TrackClass couplingTrack,
                out float couplingPosition,
                out int couplingHistoryIndex))
        {
            Debug.LogError("Not enough movement history to rebuild the consist after the runaround.", this);
            return false;
        }

        if (trainToAdd.LeadOccupiedTrack == null)
        {
            Debug.LogError(
                $"Runaround unit {joiningLead.name} has no occupied track.",
                joiningLead);
            return false;
        }

        Vector3 expectedCouplingPosition = couplingTrack.GetPosAtDistance(couplingPosition, out _);
        Vector3 actualCouplingPosition = trainToAdd.LeadOccupiedTrack.GetPosAtDistance(
            trainToAdd.LeadDistanceFromStart,
            out _);
        float couplingGap = Vector3.Distance(expectedCouplingPosition, actualCouplingPosition);
        if (couplingGap > COUPLING_TOLERANCE)
        {
            Debug.LogError(
                $"Runaround unit {joiningLead.name} is not positioned at the rear coupling point of train {name}. " +
                $"Expected {couplingTrack.name} at {couplingPosition:F3} " +
                $"({expectedCouplingPosition}); actual {trainToAdd.LeadOccupiedTrack.name} " +
                $"at {trainToAdd.LeadDistanceFromStart:F3} ({actualCouplingPosition}), " +
                $"gap {couplingGap:F3} exceeds the {COUPLING_TOLERANCE:F3} coupling tolerance.",
                joiningLead);
            return false;
        }

        var reversedHistory = new List<MovementRecord>();
        for (int i = _movementsList.Count - 1; i >= couplingHistoryIndex; i--)
        {
            MovementRecord record = _movementsList[i];
            float startDistance = i == couplingHistoryIndex
                ? couplingPosition
                : record.startDistance;
            if (Mathf.Abs(record.endDistance - startDistance) <= DISTANCE_TOLERANCE)
                continue;

            reversedHistory.Add(new MovementRecord
            {
                track = record.track,
                startDistance = record.endDistance,
                endDistance = startDistance
            });
        }

        if (reversedHistory.Count == 0)
        {
            Debug.LogError("Movement history does not contain a usable path for the runaround consist.", this);
            return false;
        }

        foreach (CarClass car in _consist)
        {
            if (car != null)
                car.SetLeadingState(false);
        }

        _consist.Add(joiningLead);
        joiningLead.SetLeadingState(true);
        _leadOccupiedTrack = couplingTrack;
        _leadDistanceFromStart = couplingPosition;
        _lastLeadOccupiedTrack = _leadOccupiedTrack;
        _movementsList.Clear();
        _movementsList.AddRange(reversedHistory);

        RefreshConsistCarLinks();
        TrimMovementHistory();
        NotifyMovement();
        Destroy(trainToAdd.gameObject);
        return true;
    }
public virtual bool SeparateTrains(bool fromStart, int carsToSeperate, ref TrainClass newTrain)
    {
        var success = false;
        if (carsToSeperate < Consist.Count)
        {
            if (!fromStart)
            {
                float distanceBehind = (Consist.Count - carsToSeperate) * (CAR_LENGTH + COUPLER_SIZE);
                if (!TryGetPosBehind(distanceBehind, out TrackClass newTrainTrack, out float newTrainDistance, out int historyIndex))
                {
                    Debug.LogError("Not enough movement history to separate the trailing cars.", this);
                    return false;
                }

                if (newTrain != null)
                    Destroy(newTrain.gameObject);
                newTrain = Instantiate(trainPrefab);
                newTrain._leadOccupiedTrack = newTrainTrack;
                newTrain._leadDistanceFromStart = newTrainDistance;
                CopyMovementHistoryTo(newTrain, historyIndex, newTrainDistance);
                var iteration = 0;
                for (int x = Consist.Count - carsToSeperate; x > 0; x--)
                {
                    newTrain.InsertCar(Consist[x], iteration, true);
                    iteration++;
                }
                _consist.RemoveRange(Consist.Count - carsToSeperate, carsToSeperate);
                newTrain.Consist[0].SetLeadingState(true);
                RefreshConsistCarLinks();
                newTrain.RefreshConsistCarLinks();
                newTrain.TrimMovementHistory();
                NotifyMovement();
                newTrain.NotifyMovement();
                success = true;
            }
            else
            {
                float distanceBehind = carsToSeperate * (CAR_LENGTH + COUPLER_SIZE);
                if (!TryGetPosBehind(distanceBehind, out TrackClass remainingTrainTrack, out float remainingTrainDistance, out int historyIndex))
                {
                    Debug.LogError("Not enough movement history to update the remaining train after separation.", this);
                    return false;
                }

                if (newTrain != null)
                    Destroy(newTrain.gameObject);
                newTrain = Instantiate(trainPrefab);
                newTrain._leadOccupiedTrack = LeadOccupiedTrack;
                newTrain._leadDistanceFromStart = LeadDistanceFromStart;
                CopyMovementHistoryTo(newTrain, _movementsList.Count - 1, LeadDistanceFromStart);
                for (int i = 0; i < carsToSeperate; i++)
                {
                    if (Consist[i] == null)
                        return false;
                    newTrain.InsertCar(Consist[i], i, true);
                }
                _consist.RemoveRange(0, carsToSeperate);
                Consist[0].SetLeadingState(true);
                _leadOccupiedTrack = remainingTrainTrack;
                _leadDistanceFromStart = remainingTrainDistance;
                LeadingCar.transform.position = LeadOccupiedTrack.GetPosAtDistance(LeadDistanceFromStart, out _);
                TruncateMovementHistoryAt(historyIndex, remainingTrainDistance);
                RefreshConsistCarLinks();
                newTrain.RefreshConsistCarLinks();
                TrimMovementHistory();
                newTrain.TrimMovementHistory();
                NotifyMovement();
                newTrain.NotifyMovement();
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
public virtual void MoveLeadingUnit()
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
            TrackClass movementTrack = LeadOccupiedTrack;
            float movementStartDistance = LeadDistanceFromStart;

            LeadDistanceFromStart = LeadOccupiedTrack.SectionLength;
            LeadingCar.transform.position = LeadOccupiedTrack.GetPosAtDistance(LeadDistanceFromStart, out _);
            RecordMovement(movementTrack, movementStartDistance, LeadDistanceFromStart);

            OnNextNodeReached(remainder);
            NotifyMovement();
            return;
        }

        if (NewDistance <= DISTANCE_TOLERANCE)
        {
            float remainder = Mathf.Max(-NewDistance);
            TrackClass movementTrack = LeadOccupiedTrack;
            float movementStartDistance = LeadDistanceFromStart;

            LeadDistanceFromStart = 0f;
            LeadingCar.transform.position = LeadOccupiedTrack.GetPosAtDistance(LeadDistanceFromStart, out _);
            RecordMovement(movementTrack, movementStartDistance, LeadDistanceFromStart);

            OnNextNodeReached(remainder);
            NotifyMovement();
            return;
        }

        float prevDistance = LeadDistanceFromStart;
        LeadDistanceFromStart = NewDistance;
        LeadingCar.transform.position = LeadOccupiedTrack.GetPosAtDistance(LeadDistanceFromStart, out _);
        LeadOccupiedTrack.VisualScript.UpdateColours();
        RecordMovement(LeadOccupiedTrack, prevDistance, LeadDistanceFromStart);

        NotifyMovement();

    }

private void OnNextNodeReached(float remainder)
    {
        NodeClass reachedNode = null;

        if (TrainDirection == Direction.REVERSE)
            {
                reachedNode = LeadOccupiedTrack.StartNode;
            }

        else
        {
            reachedNode = LeadOccupiedTrack.EndNode;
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
                IReadOnlyList<TrackClass> connectedTracks = reachedNode.ConnectedTracks;
                if (connectedTracks == null)
                {
                    Debug.LogError($"Node {reachedNode.name} has no connected-track list.", reachedNode);
                }
                else
                {
                    foreach (TrackClass track in connectedTracks)
                    {
                        if (track == null)
                        {
                            Debug.LogError($"Node {reachedNode.name} has a null connected track.", reachedNode);
                            continue;
                        }

                        if (track.VisualScript == null)
                        {
                            Debug.LogError($"Track {track.name} has no TrackVisuals component assigned.", track);
                            continue;
                        }

                        track.VisualScript.UpdateColours();
                    }
                }
            }
        }
        else
            checkAgainst = reachedNode.NodeState;

        bool useReverseRoute =
            checkAgainst == NodeClass.PointState.REVERSE_LOCKED ||
            checkAgainst == NodeClass.PointState.REVERSE_UNLOCKED;

        nextTrack = useReverseRoute && nextSections.Count >= 2
            ? nextSections[1]
            : nextSections[0];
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
        float entryDistance;
        if (entryNode == nextTrack.StartNode)
        {
            _trainDirection = Direction.FORWARDS;
            entryDistance = 0f;
            _leadDistanceFromStart = remainder;
        }
        else if (entryNode == nextTrack.EndNode)
        {
            _trainDirection = Direction.REVERSE;
            entryDistance = nextTrack.SectionLength;
            _leadDistanceFromStart = nextTrack.SectionLength - remainder;
        } 
        else
        {
            Debug.LogError($"Entry node {entryNode.name} is not connected to track {nextTrack.name}.", this);
            return;
        }

        LeadingCar.transform.position = LeadOccupiedTrack.GetPosAtDistance(LeadDistanceFromStart, out _);
        RecordMovement(LeadOccupiedTrack, entryDistance, LeadDistanceFromStart);

    }
private void SpeedSet()
    {
        if (Speed > 0.5f && DistanceLeft <= 8)
            Speed -= 0.01f;
        else if (Speed < 3 && DistanceLeft >5)
            Speed += 0.01f;

        Speed = Mathf.Clamp(Speed, 0.5f, 3f);
    }
void RecordMovement(TrackClass Track, float StartDistance, float EndDistance)
    {
        if (Track == null)
        {
            Debug.LogError("Cannot record movement on a null track.", this);
            return;
        }

        if (Mathf.Abs(EndDistance - StartDistance) <= DISTANCE_TOLERANCE)
            return;

        _movementsList.Add(new MovementRecord
        {
           track = Track,
           startDistance = StartDistance,
           endDistance = EndDistance 
        });
        TrimMovementHistory();
    }
public bool SeedInitialMovementHistory()
{
    if (LeadOccupiedTrack == null || Consist.Count == 0)
    {
        Debug.LogError("Cannot seed movement history without a track and consist.", this);
        return false;
    }

    float spacing = CAR_LENGTH + COUPLER_SIZE;
    float tailToLeadDistance = (Consist.Count - 1) * spacing;
    float direction = TrainDirection == Direction.FORWARDS ? 1f : -1f;
    float tailDistance = LeadDistanceFromStart - direction * tailToLeadDistance;

    if (tailDistance < 0f || tailDistance > LeadOccupiedTrack.SectionLength)
    {
        Debug.LogError(
            "The initial consist extends beyond this track; seed history across its track sections.",
            this);
        return false;
    }

    _movementsList.Clear();

    if (tailToLeadDistance > DISTANCE_TOLERANCE)
        RecordMovement(LeadOccupiedTrack, tailDistance, LeadDistanceFromStart);

    NotifyMovement();
    return true;
}
public bool GetPosBehind(float DistanceBehind, out TrackClass Track, out float DistanceFromTrackStart)
    {
        return TryGetPosBehind(DistanceBehind, out Track, out DistanceFromTrackStart, out _);
    }
private bool TryGetPosBehind(
    float distanceBehind,
    out TrackClass track,
    out float distanceFromTrackStart,
    out int historyIndex)
    {
        track = null;
        distanceFromTrackStart = 0f;
        historyIndex = -1;

        if (distanceBehind < -DISTANCE_TOLERANCE)
        {
            Debug.LogError("Distance behind cannot be negative.", this);
            return false;
        }

        if (distanceBehind <= DISTANCE_TOLERANCE)
        {
            track = LeadOccupiedTrack;
            distanceFromTrackStart = LeadDistanceFromStart;
            historyIndex = _movementsList.Count - 1;
            return track != null;
        }

        float remainingDistance = distanceBehind;
        for (int i = _movementsList.Count - 1; i >= 0; i--)
        {
            MovementRecord record = _movementsList[i];
            float segmentLength = Mathf.Abs(record.endDistance - record.startDistance);
            if (segmentLength <= DISTANCE_TOLERANCE)
                continue;

            if (remainingDistance <= segmentLength + DISTANCE_TOLERANCE)
            {
                if (record.track == null)
                    return false;

                float direction = Mathf.Sign(record.endDistance - record.startDistance);
                track = record.track;
                distanceFromTrackStart = Mathf.Clamp(
                    record.endDistance - direction * remainingDistance,
                    0f,
                    record.track.SectionLength);
                historyIndex = i;
                return true;
            }

            remainingDistance -= segmentLength;
        }

        return false;
    }
private void CopyMovementHistoryTo(TrainClass destination, int lastRecordIndex, float finalDistance)
    {
        destination._movementsList.Clear();
        for (int i = 0; i <= lastRecordIndex; i++)
        {
            MovementRecord record = _movementsList[i];
            destination._movementsList.Add(new MovementRecord
            {
                track = record.track,
                startDistance = record.startDistance,
                endDistance = record.endDistance
            });
        }

        if (destination._movementsList.Count > 0)
            destination._movementsList[^1].endDistance = finalDistance;
    }
private void TruncateMovementHistoryAt(int lastRecordIndex, float finalDistance)
    {
        if (lastRecordIndex < 0)
        {
            _movementsList.Clear();
            return;
        }

        int firstRemovedIndex = lastRecordIndex + 1;
        if (firstRemovedIndex < _movementsList.Count)
            _movementsList.RemoveRange(firstRemovedIndex, _movementsList.Count - firstRemovedIndex);

        _movementsList[lastRecordIndex].endDistance = finalDistance;
    }
private void TrimMovementHistory()
    {
        if (Consist.Count == 0)
            return;

        float maxHistoryDistance = Consist.Count * (CAR_LENGTH + COUPLER_SIZE);
        float retainedDistance = 0f;
        int firstRetainedIndex = _movementsList.Count - 1;

        for (int i = firstRetainedIndex; i >= 0; i--)
        {
            MovementRecord record = _movementsList[i];
            retainedDistance += Mathf.Abs(record.endDistance - record.startDistance);
            firstRetainedIndex = i;
            if (retainedDistance >= maxHistoryDistance)
                break;
        }

        if (firstRetainedIndex > 0)
            _movementsList.RemoveRange(0, firstRetainedIndex);
    }
private void RefreshConsistCarLinks()
    {
        foreach (CarClass car in _consist)
        {
            if (car == null)
            {
                Debug.LogError("Train consist contains a null car.", this);
                continue;
            }

            car.SetParentTrain(this);
        }
    }
private void NotifyMovement()
    {
        OnMovement?.Invoke(this);
        RefreshTrailingOccupiedTracks();
    }
private void RefreshTrailingOccupiedTracks()
    {
        if (_trailingOccupiedTracks == null)
            _trailingOccupiedTracks = new List<TrackClass>();
        else
            _trailingOccupiedTracks.Clear();

        CarClass leadingCar = LeadingCar;
        foreach (CarClass car in _consist)
        {
            if (car == null || car == leadingCar || car.CarOccupiedTrack == null ||
                car.CarOccupiedTrack == LeadOccupiedTrack)
                continue;

            if (!_trailingOccupiedTracks.Contains(car.CarOccupiedTrack))
                _trailingOccupiedTracks.Add(car.CarOccupiedTrack);
        }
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

public virtual void SetExpectedPointState(NodeClass.PointState state)
    {
        _expectedPointState = state;
    }
public virtual bool GetIndexInConsist(CarClass Car, out int index)
    {
        index = 0;
        if (Car == null)
            return false;

        for (int i = 0; i < Consist.Count; i++)
        {
            if (Consist[i] == Car)
            {
                index = i;
                return true;
            }
        }
        return false;
    }
// LifeCycle

protected virtual void Awake()
    {
        if (Consist.Count > 0 && LeadingCar == null)
        {
            Debug.LogError($"Train {name} has cars but no leading car.", this);
            return;
        }

        RefreshConsistCarLinks();
    }
protected virtual void Update()
    {
        if (DistanceLeft > DISTANCE_TOLERANCE)
            MoveLeadingUnit();
    }
void OnEnable()
    {
        TrackClass.WhoOnTrack += OnTrackAskforOccupants;
    }
void OnDisable()
    {
        TrackClass.WhoOnTrack -= OnTrackAskforOccupants;
    }
}
