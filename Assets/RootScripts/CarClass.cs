using System;
using UnityEngine;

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

    [SerializeField] private CarType _type;
    [SerializeField] private bool _isLeading;
    [SerializeField] private TrainClass _parentTrain;
    public CarType Type => _type;
    public bool isLeading => _isLeading;
    public TrackClass CarOccupiedTrack;
    public TrainClass ParentTrain => _parentTrain;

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

    public void SetParentTrain(TrainClass train)
    {
        _parentTrain = train;
    }
    void OnEnable()
    {
        TrackClass.WhoOnTrack += OnTrackAsk;        
    }
    void OnDisable()
    {
        TrackClass.WhoOnTrack -= OnTrackAsk;
    }
}
