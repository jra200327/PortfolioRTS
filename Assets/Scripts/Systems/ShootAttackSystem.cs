using Unity.Burst;
using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Transforms;
partial struct ShootAttackSystem : ISystem
{
    [BurstCompile]
    public void OnUpdate(ref SystemState state)
    {
        EntitiesReferences entitiesReferences = SystemAPI.GetSingleton<EntitiesReferences>();
        EntityCommandBuffer entityCommandBuffer = SystemAPI.GetSingleton<EndSimulationEntityCommandBufferSystem.Singleton>().CreateCommandBuffer(state.WorldUnmanaged);

        ShootAttackJob shootAttackJob = new ShootAttackJob
        {
            deltaTime = SystemAPI.Time.DeltaTime,
            bulletPrefab = entitiesReferences.bulletPrefabEntity,
            shootLightPrefab = entitiesReferences.shootLightPrefabEntity,
            entityCommandBuffer = entityCommandBuffer.AsParallelWriter(),
            localToWorldLookup = SystemAPI.GetComponentLookup<LocalToWorld>(true),
        };

        shootAttackJob.ScheduleParallel();

        /*
        foreach (
            var (localTransform, shootAttack, target, unitMover)
            in SystemAPI.Query<
                RefRW<LocalTransform>,
                RefRW<ShootAttack>,
                RefRO<Target>,
                RefRW<UnitMover>>())
        {
            if (target.ValueRO.targetEntity == Entity.Null)
            {
                continue;
            }

            LocalTransform targetLocalTransform = SystemAPI.GetComponent<LocalTransform>(target.ValueRO.targetEntity);

            if (math.distance(localTransform.ValueRO.Position, targetLocalTransform.Position) > shootAttack.ValueRO.attackDistance)
            {
                //Too far, move closer
                unitMover.ValueRW.targetPosition = targetLocalTransform.Position;
                continue;
            }
            else
            {
                //Close enough, stop moving, shoot
                unitMover.ValueRW.targetPosition = localTransform.ValueRO.Position;
            }

            float3 aimDirection = targetLocalTransform.Position - localTransform.ValueRO.Position;
            aimDirection = math.normalize(aimDirection);

            quaternion targetRotation = quaternion.LookRotation(aimDirection, math.up());
            localTransform.ValueRW.Rotation = math.slerp(localTransform.ValueRO.Rotation, targetRotation, SystemAPI.Time.DeltaTime * unitMover.ValueRO.rotationSpeed);

            shootAttack.ValueRW.timer -= SystemAPI.Time.DeltaTime;
            if (shootAttack.ValueRO.timer > 0f)
            {
                continue;
            }

            shootAttack.ValueRW.timer = shootAttack.ValueRO.timerMax;

            Entity bulletEntity = state.EntityManager.Instantiate(entitiesReferences.bulletPrefabEntity);
            float3 bulletSpawnWorldPosition = localTransform.ValueRO.TransformPoint(shootAttack.ValueRO.bulletSpawnLocalPosition);
            SystemAPI.SetComponent(bulletEntity, LocalTransform.FromPosition(bulletSpawnWorldPosition));

            RefRW<Bullet> bulletBullet = SystemAPI.GetComponentRW<Bullet>(bulletEntity);
            bulletBullet.ValueRW.damageAmount = shootAttack.ValueRO.damageAmount;

            RefRW<Target> bulletTarget = SystemAPI.GetComponentRW<Target>(bulletEntity);
            bulletTarget.ValueRW.targetEntity = target.ValueRO.targetEntity;
        }
        */
    }
}

[BurstCompile]
public partial struct ShootAttackJob : IJobEntity
{
    public float deltaTime;

    public Entity bulletPrefab;
    public Entity shootLightPrefab;

    public EntityCommandBuffer.ParallelWriter entityCommandBuffer;

    [ReadOnly] public ComponentLookup<LocalToWorld> localToWorldLookup;

    public void Execute(ref LocalTransform localTransform, ref ShootAttack shootAttack, ref UnitMover unitMover, in Target target, [ChunkIndexInQuery] int sortKey)
    {
        if (target.targetEntity == Entity.Null)
            return;

        if (!localToWorldLookup.HasComponent(target.targetEntity))
            return;

        float3 targetPosition = localToWorldLookup[target.targetEntity].Position;

        // Движение к цели
        if (math.distance(localTransform.Position, targetPosition) >
            shootAttack.attackDistance)
        {
            unitMover.targetPosition = targetPosition;
            return;
        }

        // Остановиться
        unitMover.targetPosition = localTransform.Position;

        // Поворот к цели
        float3 aimDirection = math.normalize(targetPosition - localTransform.Position);

        quaternion targetRotation =
            quaternion.LookRotationSafe(aimDirection, math.up());

        localTransform.Rotation = math.slerp(
            localTransform.Rotation,
            targetRotation,
            deltaTime * unitMover.rotationSpeed);

        // Таймер атаки
        shootAttack.timer -= deltaTime;

        if (shootAttack.timer > 0f)
            return;

        shootAttack.timer = shootAttack.timerMax;

        // Создание пули
        Entity bullet = entityCommandBuffer.Instantiate(sortKey, bulletPrefab);

        float3 spawnPosition = localTransform.TransformPoint(shootAttack.bulletSpawnLocalPosition);
        entityCommandBuffer.SetComponent(sortKey, bullet, LocalTransform.FromPosition(spawnPosition));

        entityCommandBuffer.SetComponent(sortKey, bullet, new Bullet
        {
            damageAmount = shootAttack.damageAmount,
            speed = shootAttack.bulletSpeed
        });

        entityCommandBuffer.SetComponent(sortKey, bullet, new Target
        {
            targetEntity = target.targetEntity
        });

        shootAttack.onShoot.isTriggered = true;
        shootAttack.onShoot.shootFromPosition = spawnPosition;
    }
}