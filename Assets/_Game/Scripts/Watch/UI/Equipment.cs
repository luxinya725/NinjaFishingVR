using UnityEngine;
using System.Collections.Generic;
using System;

[Serializable]
public class Equipment
{
    public string name;
    public int price;
    public bool purchasedBefore = false;
    public GameObject fishingRod; 
    public GameObject fishingRodUI;
}