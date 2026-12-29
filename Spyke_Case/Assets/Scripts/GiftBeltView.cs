using System.Collections.Generic;
using UnityEngine;

// Spawn order is stable even when two checkpoint tweens cross.
public sealed class GiftBeltView : MonoBehaviour
{
    readonly List<CargoGlide> gifts = new();
    public void Register(CargoGlide gift) => gifts.Add(gift);

    void LateUpdate()
    {
        var metro=MetroManager.Instance;
        bool checkCenter=metro && metro.OpeningBoost;
        bool crossed=false;
        float limit = float.PositiveInfinity;
        for (int i = 0; i < gifts.Count; i++)
        {
            var gift = gifts[i];
            if (!gift) { gifts.RemoveAt(i--); continue; }
            if (!gift.isActiveAndEnabled) continue;
            limit = gift.Present(limit);
            if(checkCenter && !crossed && gift.BeltX<=0f) crossed=true;
        }
        // Speed changes can trigger boarding, so notify only after laying out the belt.
        if(crossed)metro.GiftReachedCenter();
    }
}