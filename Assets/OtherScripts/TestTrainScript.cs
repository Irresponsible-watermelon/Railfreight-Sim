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
private float bin;
[SerializeField] private float interval;
[SerializeField] private bool HasNewTarget = false;

private float DistanceFromStart
    {
        get => distanceFromStart;
        set
        {
            if (value < 0)
                distanceFromStart = 0;
            else if (value > TargetPosition)
                distanceFromStart = TargetPosition;
            else 
                distanceFromStart = value;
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
        
    
    if (trainDirection == TrainDirection.FORWARDS)
        MoveForwards();
    else if (trainDirection == TrainDirection.REVERSE)
        MoveReverse();
    }
    private void MoveForwards()
    {
        SpeedSet();
        RotationSet();
        float stepDistance = speed * Time.deltaTime;
        DistanceLeft -= stepDistance;
        DistanceFromStart += stepDistance;

        transform.position = OccupiedTrack.GetNewPos(DistanceFromStart, out bin);

    }
    private void MoveReverse()
    {
        SpeedSet();
        RotationSet();
        float stepDistance = speed * Time.deltaTime;
        DistanceLeft -= stepDistance;
        DistanceFromStart -= stepDistance;

        transform.position = OccupiedTrack.GetNewPos(DistanceFromStart, out bin);
    }
    private void OnNewTargetSet()
    {
        DistanceLeft = (OccupiedTrack.SectionLength - TrainDistance) - TargetPosition;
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
    private void SpeedSet()
    {
        speed = 2f;
    }
}
