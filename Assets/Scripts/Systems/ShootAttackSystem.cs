using Unity.Burst;
using Unity.Entities;
partial struct ShootAttackSystem : ISystem
{
    [BurstCompile]
    public void OnUpdate(ref SystemState state)
    {
        foreach (
            var (shootAttack, target)
            in SystemAPI.Query<
                RefRW<ShootAttack>,
                RefRO<Target>>())
        {
            shootAttack.ValueRW.timer -= SystemAPI.Time.DeltaTime;
            if (target.ValueRO.targetEntity == Entity.Null)
            {
                continue;
            }

            if (shootAttack.ValueRO.timer > 0f)
            {
                continue;
            }

            shootAttack.ValueRW.timer = shootAttack.ValueRO.timerMax;

            RefRW<Health> targetHealth = SystemAPI.GetComponentRW<Health>(target.ValueRO.targetEntity);
            int damageAmount = 1;
            targetHealth.ValueRW.healthAmount -= damageAmount;
        }
    }
}
