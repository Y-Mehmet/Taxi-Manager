using System.Collections.Generic;
using UnityEngine;

// Spawn order is stable even when two checkpoint tweens cross.
public sealed class GiftBeltView : MonoBehaviour
{
    readonly List<CargoGlide> gifts = new();
    public void Register(CargoGlide gift) => gifts.Add(gift);

    void LateUpdate()
    {
        float limit = float.PositiveInfinity;
        for (int i = 0; i < gifts.Count; i++)
        {
            var gift = gifts[i];
            if (!gift) { gifts.RemoveAt(i--); continue; }
            if (gift.isActiveAndEnabled) limit = gift.Present(limit);
        }
    }
}