using System;
using System.Collections;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.UIElements;
public class CarClass : MonoBehaviour
{
    public enum CarType
    {
        LOCO,
        OIL,
        WHEAT,
        COAL,
        FLAT_EMPTY
    }
    public enum carOrientation
    {
        NORMAL,
        REVERSE
    }
    [SerializeField] private CarType _type;
    [SerializeField] private bool _isLeading;
    [SerializeField] private TrainClass _parentTrain;
    [SerializeField] private BoxCollider2D collider;
    [SerializeField] private SpriteRenderer renderer;
    private int consistIndex;
    private bool _isSubscribedToMovement;
    private bool hasSecondClickHappened;
    private bool isClickInfoReady;

    public CarType Type => _type;
    public bool isLeading => _isLeading;
    public TrackClass CarOccupiedTrack;
    public float DistanceOnTrack;
    public float Offset;
    public carOrientation Orientation;
    public TrainClass ParentTrain
    {
        get => _parentTrain;
        set
        {
            if (_parentTrain != value)
                UnsubscribeFromMovement();

            _parentTrain = value;
            if (_parentTrain == null)
            {
                consistIndex = -1;
                Offset = 0f;
                return;
            }

            if (!_parentTrain.GetIndexInConsist(this, out consistIndex))
            {
                Debug.LogError($"Car {name} is not in its assigned train's consist.", this);
                return;
            }

            Offset = CalculateOffset();
            SubscribeToMovement();
        }
    }

    public void SetLeadingState(bool state)
    {
        _isLeading = state;
        // make sure other stuff updates or something            
    }

    void OnTrackAsk(TrackClass track, TrackClass.ListTarget target)
    {
        if (track != null && track == CarOccupiedTrack)
        {
            switch (target)
            {
                case TrackClass.ListTarget.CarsOnTrack:
                    track.CarsOnTrackList.Add(this);
                    return;
                case TrackClass.ListTarget.LeadUnitsOnTrack:
                    if (isLeading)
                        track.LeadUnitsOnTrack.Add(this);
                    return;
            }
        }
    }

    void OnMovementOrder(TrainClass movingTrain)
    {
        if (movingTrain != _parentTrain)
            return;

        if (!movingTrain.GetPosBehind(Offset, out TrackClass track, out float distance))
        {
            Debug.LogError($"Could not find a position for car {name} behind its train's leading car.", this);
            return;
        }

        DistanceOnTrack = distance;
        CarOccupiedTrack = track;
        transform.position = track.GetPosAtDistance(distance, out _);
        SetRotation();
    }
    public void SetParentTrain(TrainClass train)
    {
        ParentTrain = train;
    }
    void OnEnable()
    {
        TrackClass.WhoOnTrack += OnTrackAsk;
        EstablishCollider();
        if (_parentTrain != null)
            ParentTrain = _parentTrain;
    }
    void OnDisable()
    {
        TrackClass.WhoOnTrack -= OnTrackAsk;
        UnsubscribeFromMovement();
    }
    private void SubscribeToMovement()
    {
        if (!_isSubscribedToMovement && isActiveAndEnabled && _parentTrain != null)
        {
            _parentTrain.OnMovement += OnMovementOrder;
            _isSubscribedToMovement = true;
        }
    }
    private void UnsubscribeFromMovement()
    {
        if (_isSubscribedToMovement && _parentTrain != null)
            _parentTrain.OnMovement -= OnMovementOrder;

        _isSubscribedToMovement = false;
        collider = null;
    }
    private float CalculateOffset()
    {
        CarClass leadingCar = _parentTrain.LeadingCar;
        if (leadingCar == null || !_parentTrain.GetIndexInConsist(leadingCar, out int leadingIndex))
        {
            Debug.LogError($"Train {_parentTrain.name} has no leading car.", this);
            return 0f;
        }

        return Mathf.Abs(consistIndex - leadingIndex) *
            (TrainClass.CAR_LENGTH + TrainClass.COUPLER_SIZE);
    }
    private bool SetRotation()
    {
        var dirVect = CarOccupiedTrack.GetDirectionAtDistance(DistanceOnTrack);
        var output = true;

        if (Orientation == carOrientation.REVERSE)
        {
            renderer.flipX = true;
        }
        else
        {
            renderer.flipX = false;
        }

        var angle = Mathf.Atan2(dirVect.y, dirVect.x) * Mathf.Rad2Deg;

        transform.rotation = Quaternion.Euler(0f, 0f, angle);

        return output;
    }
    void EstablishCollider()
    {
        var spriteBounds = renderer.sprite.bounds;
        collider.size = spriteBounds.size;
        collider.offset = spriteBounds.center;
    }
    void OnMouseDown()
    {
        StartCoroutine(WaitForClick());
    }
    private IEnumerator WaitForClick()
    {
        hasSecondClickHappened = false;
        TrackClass.TrackClicked += OnTrackClicked;
        NodeClass.NodeClickedForRoute += OnNodeClicked;
        
        yield return new WaitUntil(() => (hasSecondClickHappened && isClickInfoReady));
    }
    void FindRouteToTrackPoint(TrackClass track, float distanceAlongTrack)
    {}
    void FindRouteToNode(NodeClass node)
    {}
    void CheckRouteAgainstPoints()
    {}
    void OnTrackClicked(TrackClass track, float distanceAlongTrack)
    {
        NodeClass.NodeClickedForRoute -= OnNodeClicked;
        TrackClass.TrackClicked -= OnTrackClicked;
        hasSecondClickHappened = true;

        FindRouteToTrackPoint(track, distanceAlongTrack);
    }
    void OnNodeClicked(NodeClass node)
    {
        TrackClass.TrackClicked -= OnTrackClicked;
        NodeClass.NodeClickedForRoute -= OnNodeClicked;
        hasSecondClickHappened = true;

        FindRouteToNode(node);
    }

}
