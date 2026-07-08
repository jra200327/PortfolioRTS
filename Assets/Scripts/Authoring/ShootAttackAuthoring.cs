using Unity.Entities;
using Unity.Mathematics;
using UnityEngine;

class ShootAttackAuthoring : MonoBehaviour
{
    public float timerMax;
    public int damageAmount;
    public float attackDistance;
    public float bulletSpeed;
    public Transform bulletSpawnPositionTransform;

    public class Baker : Baker<ShootAttackAuthoring>
    {
        public override void Bake(ShootAttackAuthoring authoring)
        {
            Entity entity = GetEntity(TransformUsageFlags.Dynamic);
            AddComponent(entity, new ShootAttack
            {
                timerMax = authoring.timerMax,
                damageAmount = authoring.damageAmount,
                attackDistance = authoring.attackDistance,
                bulletSpeed = authoring.bulletSpeed,
                bulletSpawnLocalPosition = authoring.bulletSpawnPositionTransform.localPosition,
            });
        }
    }
}

public struct ShootAttack : IComponentData
{
    public float timer;
    public float timerMax;
    public int damageAmount;
    public float attackDistance;
    public float bulletSpeed;
    public float3 bulletSpawnLocalPosition;
    public onShootEvent onShoot;

    public struct onShootEvent
    {
        public bool isTriggered;
        public float3 shootFromPosition;
    }
}