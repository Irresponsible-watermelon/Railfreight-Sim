using UnityEngine;
using System.Collections.Generic;
using System;
using Unity.VisualScripting;

public class TrainClass : MonoBehaviour
{
// Enums

// Consts

public const float CAR_LENGTH = 3f;
public const float CAR_WIDTH = 0.7f;
public const float COUPLER_SIZE = 0.1f;
// Serialized Fields

[SerializeField] private List<CarClass> _consist = new();

// public static variables 
public IReadOnlyList<CarClass> Consist => _consist;

bool InsertCar(CarClass Car, int indexPos, bool nullCheckOverride = false)
    {
        var success = false;
        if (!IsCarInTrain(Car, nullCheckOverride) && ((Consist[indexPos] != null) || nullCheckOverride))
        {
            _consist.Insert(indexPos, Car);
            if (Consist[indexPos] == Car)
                success = true;
        }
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
        return success;
    }
bool JoinTrain(TrainClass trainToAdd, bool atRear)
    {
        var success = false;

        if (trainToAdd != null && trainToAdd.Consist != null && trainToAdd.Consist.Count > 0)
        {
            if (atRear)
            {
                _consist.AddRange(trainToAdd.Consist);
                Destroy(trainToAdd.gameObject);
                if (trainToAdd == null)
                    success = true;
            }
            else
            {
                _consist.InsertRange(0, trainToAdd.Consist);
                Destroy(trainToAdd.gameObject);
                if (trainToAdd == null)
                    success = true;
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
                Destroy(newTrain.gameObject);
                newTrain = new();
                var iteration = 0;
                for (int x = Consist.Count - carsToSeperate; x > 0; x--)
                {
                    newTrain.InsertCar(Consist[x], iteration, true);
                    iteration++;
                }
                _consist.RemoveRange(Consist.Count - carsToSeperate, carsToSeperate);
                success = true;
            }
            else
            {
                Destroy(newTrain);
                newTrain = new();
                for (int i = 0; i < carsToSeperate; i++)
                {
                    newTrain.InsertCar(Consist[i], i, true);
                }
                _consist.RemoveRange(0, carsToSeperate);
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
                break;
            }
        }
    }
    return output;
}
}
