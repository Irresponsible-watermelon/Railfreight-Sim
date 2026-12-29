using System;
using System.Collections;
using System.Drawing;
using Unity.VisualScripting;
using UnityEngine;

public class NewTrainScript : TrainClass
{
    [SerializeField] NodeClass M1_3;
    [SerializeField] NodeClass A1_3;
    [SerializeField] NodeClass A3_5;
    [SerializeField] NodeClass A5_7;
    [SerializeField] NodeClass B1_3;
    void Start()
    {
        StartCoroutine(DemoSequence());
    }
    IEnumerator DemoSequence()
    {
        if (!SetDemoNodePointState(M1_3, NodeClass.PointState.REVERSE_LOCKED) ||
            !SetDemoNodePointState(A1_3, NodeClass.PointState.REVERSE_LOCKED) ||
            !SetDemoNodePointState(A3_5, NodeClass.PointState.NORMAL_LOCKED) ||
            !SetDemoNodePointState(A5_7, NodeClass.PointState.NORMAL_LOCKED))
            yield break;

        SetExpectedPointState(NodeClass.PointState.REVERSE_LOCKED);
        LeadDistanceFromStart = 13;

        TargetPos = 33;
        if (!SeedInitialMovementHistory())
            yield break;

        yield return new WaitUntil(() => (DistanceLeft <= DISTANCE_TOLERANCE));

        yield return new WaitUntil(() => (DistanceLeft <= DISTANCE_TOLERANCE));

        TrainClass newTrain = null; 
        if (!SeparateTrains(true, 1, ref newTrain) || newTrain == null)
        {
            Debug.LogError("Could not separate the train for the demo sequence.", this);
            yield break;
        }

        newTrain.SetExpectedPointState(NodeClass.PointState.NORMAL_LOCKED);
        newTrain.TargetPos = 9;

        yield return new WaitUntil(() => (newTrain.DistanceLeft <= DISTANCE_TOLERANCE));
        if (!SetDemoNodePointState(A5_7, NodeClass.PointState.REVERSE_LOCKED) ||
            !SetDemoNodePointState(B1_3, NodeClass.PointState.REVERSE_LOCKED) ||
            !SetDemoNodePointState(A3_5, NodeClass.PointState.REVERSE_LOCKED) ||
            !SetDemoNodePointState(A1_3, NodeClass.PointState.NORMAL_LOCKED))
            yield break;

        newTrain.SetExpectedPointState(NodeClass.PointState.REVERSE_LOCKED);
        newTrain.TargetPos = -35;

        yield return new WaitUntil(() => (newTrain.DistanceLeft <= DISTANCE_TOLERANCE));
        if (!SetDemoNodePointState(A5_7, NodeClass.PointState.NORMAL_LOCKED) ||
            !SetDemoNodePointState(B1_3, NodeClass.PointState.NORMAL_LOCKED) ||
            !SetDemoNodePointState(A3_5, NodeClass.PointState.NORMAL_LOCKED) ||
            !SetDemoNodePointState(A1_3, NodeClass.PointState.NORMAL_LOCKED))
            yield break;
        
        newTrain.TargetPos = 9;

        yield return new WaitUntil(() => (newTrain.DistanceLeft <= DISTANCE_TOLERANCE));
        if (!SetDemoNodePointState(A5_7, NodeClass.PointState.NORMAL_LOCKED) ||
            !SetDemoNodePointState(M1_3, NodeClass.PointState.REVERSE_LOCKED) ||
            !SetDemoNodePointState(A3_5, NodeClass.PointState.NORMAL_LOCKED) ||
            !SetDemoNodePointState(A1_3, NodeClass.PointState.REVERSE_LOCKED))
            yield break;
        
        if (!JoinTrainAtRearAsNewLead(newTrain))
            yield break;

        TargetPos = -30;

        yield return new WaitUntil(() => (DistanceLeft <= DISTANCE_TOLERANCE));

        SetDemoNodePointState(A1_3, NodeClass.PointState.NORMAL_UNLOCKED);
        SetDemoNodePointState(A3_5, NodeClass.PointState.NORMAL_UNLOCKED);
        SetDemoNodePointState(A5_7, NodeClass.PointState.NORMAL_UNLOCKED);
        SetDemoNodePointState(B1_3, NodeClass.PointState.NORMAL_UNLOCKED);
        SetDemoNodePointState(M1_3, NodeClass.PointState.NORMAL_UNLOCKED);

    }

    private bool SetDemoNodePointState(NodeClass node, NodeClass.PointState state)
    {
        if (node == null)
        {
            Debug.LogError("A point reference is missing from the demo setup.", this);
            return false;
        }

        if (!node.SetNodePointState(state))
        {
            Debug.LogError(
                $"Cannot set {node.name} from the demo. It must be configured as NODE_SET_POINT and not be a flat crossing.",
                node);
            return false;
        }

        return true;
    }
}
