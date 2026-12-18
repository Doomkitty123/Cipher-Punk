using UnityEngine;
using System.Collections;
using System.Collections.Generic;

public class Spawn2 : MonoBehaviour
{
    public GameObject enemy;
    public Transform spawner;

    public int maxEnemies, spawnCoolDown, enemiesSpawned;

    public bool spawning, readyToSpawn, alreadySpawning, maxSpawned;

    private void Start()
    {
        readyToSpawn = true;
        alreadySpawning = false;
        maxSpawned = false;
    }

    private void Update()
    {
        enemiesSpawned = spawner.childCount;
    }

    private void LateUpdate()
    {
        enemiesSpawned = spawner.childCount;

        if (enemiesSpawned < maxEnemies && readyToSpawn && !alreadySpawning && !maxSpawned)
        {
            spawning = true;
            alreadySpawning = true;
            StopCoroutine(nameof(SpawnEnemy));
            StartCoroutine(nameof(SpawnEnemy));
        }
        else if (enemiesSpawned >= maxEnemies)
        {
            spawning = false;
            maxSpawned = true;
            StopCoroutine(nameof(SpawnEnemy));
        }
    }

    IEnumerator SpawnEnemy()
    {
        readyToSpawn = false;

        if(enemiesSpawned < maxEnemies && alreadySpawning)
        {
            Invoke(nameof(ResetSpawn), spawnCoolDown);
        }

        yield return new WaitForSeconds(spawnCoolDown);

        alreadySpawning = false;

        GameObject spawnedEnemy = Instantiate(enemy, transform.position, Quaternion.identity, spawner);
    }
    
    private void ResetSpawn()
    {
        readyToSpawn = true;
        maxSpawned = false;
        alreadySpawning = false;
    }
}
