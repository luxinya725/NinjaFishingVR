using UnityEngine;

public interface IBaitRaceTarget
{
    Transform BaitTransform { get; }
    float BiteRadius { get; }
    void DeclareWinner(FishCompetitor winner);
}
