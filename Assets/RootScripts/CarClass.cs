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

    public CarType Type => _type;
}
