using Unity.Burst;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Transforms;
using Unity.Collections;

partial struct BulletMoverSystem : ISystem
{
    [BurstCompile]
    public void OnUpdate(ref SystemState state)
    {
        EntityCommandBuffer entityCommandBuffer = SystemAPI.GetSingleton<EndSimulationEntityCommandBufferSystem.Singleton>().CreateCommandBuffer(state.WorldUnmanaged);

        BulletMoverJob bulletMoverJob = new BulletMoverJob 
        { 
            deltaTime = SystemAPI.Time.DeltaTime,
            entityCommandBuffer = entityCommandBuffer.AsParallelWriter(),
            localToWorldLookup = SystemAPI.GetComponentLookup<LocalToWorld>(true),
            shootVictimLookup = SystemAPI.GetComponentLookup<ShootVictim>(true),
            healthLookup = SystemAPI.GetComponentLookup<Health>(false),
        };

        bulletMoverJob.ScheduleParallel();

        /*
        foreach (var (localTransform, bullet, target, entity)
            in SystemAPI.Query<
                RefRW<LocalTransform>,
                RefRO<Bullet>,
                RefRO<Target>>().WithEntityAccess())
        {
            if (target.ValueRO.targetEntity == Entity.Null)
            {
                entityCommandBuffer.DestroyEntity(entity);
                continue;
            }

            LocalTransform targetLocalTransform = SystemAPI.GetComponent<LocalTransform>(target.ValueRO.targetEntity);
            ShootVictim targetShootVictim = SystemAPI.GetComponent<ShootVictim>(target.ValueRO.targetEntity);
            float3 targetPosition = targetLocalTransform.TransformPoint(targetShootVictim.hitLocalPosition);

            float distanceBeforeSq = math.distancesq(localTransform.ValueRO.Position, targetPosition);

            float3 moveDirection = targetPosition - localTransform.ValueRO.Position;
            moveDirection = math.normalize(moveDirection);

            localTransform.ValueRW.Position += moveDirection * bullet.ValueRO.speed * SystemAPI.Time.DeltaTime;

            float distanceAfterSq = math.distancesq(localTransform.ValueRO.Position, targetPosition);

            if (distanceAfterSq > distanceBeforeSq)
            {
                //Overshoot
                localTransform.ValueRW.Position = targetPosition;
            }

            float destroyDistanceSq = .2f;
            if (math.distancesq(localTransform.ValueRO.Position, targetPosition) < destroyDistanceSq)
            {
                //Close enough
                RefRW<Health> targetHealth = SystemAPI.GetComponentRW<Health>(target.ValueRO.targetEntity);
                targetHealth.ValueRW.healthAmount -= bullet.ValueRO.damageAmount;

                entityCommandBuffer.DestroyEntity(entity);
            }
        }
         */
    }

}

[BurstCompile]
public partial struct BulletMoverJob : IJobEntity
{
    public float deltaTime;
    public EntityCommandBuffer.ParallelWriter entityCommandBuffer;

    [ReadOnly] public ComponentLookup<LocalToWorld> localToWorldLookup;
    [ReadOnly] public ComponentLookup<ShootVictim> shootVictimLookup;
    [ReadOnly] public ComponentLookup<Health> healthLookup;

    public void Execute(ref LocalTransform localTransform, in Bullet bullet, in Target target, Entity entity, [ChunkIndexInQuery] int sortKey)
    {
        if (target.targetEntity == Entity.Null)
        {
            entityCommandBuffer.DestroyEntity(sortKey, entity);
            return;
        }

        float3 targetPosition = localToWorldLookup[target.targetEntity].Position + shootVictimLookup[target.targetEntity].hitLocalPosition;

        float distanceBeforeSq = math.distancesq(localTransform.Position, targetPosition);

        float3 moveDirection = targetPosition - localTransform.Position;
        moveDirection = math.normalize(moveDirection);

        localTransform.Position += moveDirection * bullet.speed * deltaTime;

        float distanceAfterSq = math.distancesq(localTransform.Position, targetPosition);

        if (distanceAfterSq > distanceBeforeSq)
        {
            //Overshoot
            localTransform.Position = targetPosition;
        }

        float destroyDistanceSq = .2f;
        if (math.distancesq(localTransform.Position, targetPosition) < destroyDistanceSq)
        {
            //Close enough
            Health targetHealth = healthLookup[target.targetEntity];
            targetHealth.healthAmount -= bullet.damageAmount;
            targetHealth.onHealthChanged = true;

            entityCommandBuffer.SetComponent(sortKey, target.targetEntity, targetHealth);

            entityCommandBuffer.DestroyEntity(sortKey, entity);
        }
    }
}
