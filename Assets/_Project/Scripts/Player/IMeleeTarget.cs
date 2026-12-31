using UnityEngine;

namespace DoNumberi.Player
{
    public interface IMeleeTarget
    {
        bool ApplyLightMeleeHit(float damage, Vector3 hitPoint, Vector3 impulse);
    }
}
