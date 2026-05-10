using UnityEngine;
using System.Collections.Generic;
using System;

[Serializable]
public class Equipment
{
    public string name;
    public int price;
    public string type;
    public float minigameEnhancer = 1;
    public bool purchasedBefore = false;
    public GameObject inGameModel; 
    public GameObject uiModel;
}