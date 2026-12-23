using System;
using UnityEngine;
[Serializable]
public class Stat
{
    [SerializeField] private float baseValue;

    internal float PhoenixBonus { get; set; }

    public float GetValue()
    {
        return baseValue + PhoenixBonus;
    }
}
