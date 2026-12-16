using Deepfall.Core;
using Deepfall.Enemies;
using UnityEngine;

namespace Deepfall.Net
{
    /// <summary>
    /// The solid body of another player's figure (5.2), so enemies can see it, chase it and strike it. A blow lands
    /// on the host's copy of the figure, where the enemies are run; the host passes it on to that player, whose game
    /// applies it to them (blocking and bleeding included). Anything else that strikes the figure (traps, fire,
    /// other players) is left to that player's own game, which sees it too.
    /// </summary>
    public sealed class RemoteBody : MonoBehaviour, IDamageable
    {
        private CoopAvatar _avatar;

        public bool IsDead => _avatar == null || _avatar.IsDown;

        public void Bind(CoopAvatar avatar) => _avatar = avatar;

        public float ApplyDamage(in DamageInfo info)
        {
            if (_avatar == null || _avatar.IsDown || info.Amount <= 0f || !CoopSession.IsHost || info.Source == null)
            {
                return 0f;
            }

            EnemyController enemy = info.Source.GetComponentInParent<EnemyController>();
            CoopWorld world = CoopWorld.Current;
            if (enemy == null || world == null || !world.TryGetId(enemy, out ushort id))
            {
                return 0f;
            }

            world.SendHit(_avatar.OwnerClientId, id, info);
            return info.Amount;
        }
    }
}
