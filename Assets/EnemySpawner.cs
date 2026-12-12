using System.Collections;
using UnityEngine;

public class EnemySpawner : MonoBehaviour
{
    public enum Difficulty
    {
        Easy,
        Medium,
        Pro
    }

    [SerializeField] private EnemyPlane enemyPrefab;
    [SerializeField] private Missile missilePrefab;

    [SerializeField] private HealthPickup healthPickupPrefab;
    [SerializeField] private GameScore gameScore;
    [SerializeField] private Difficulty difficulty = Difficulty.Easy;

    private const float SpawnMargin = 0.6f;

    private Camera gameCamera;

    private void Start()
    {
        gameCamera = Camera.main;
        StartCoroutine(SpawnEnemyPlanes());
        StartCoroutine(SpawnMissiles());
        StartCoroutine(SpawnHealthPickups());
    }

    private IEnumerator SpawnEnemyPlanes()
    {
        while (true)
        {
            yield return new WaitForSeconds(0.5f);

            EnemyPlane enemy = Spawn(enemyPrefab);
            enemy.ShotDown += gameScore.AwardEnemyHit;
        }
    }

    private IEnumerator SpawnMissiles()
    {
        while (true)
        {
            bool isPro = (GameSession.SelectedDifficulty ?? difficulty) == Difficulty.Pro;
            float spawnDelay = isPro ? Random.Range(0.4f, 0.8f) : Random.Range(2f, 4f);
            yield return new WaitForSeconds(spawnDelay);

            float speed = (GameSession.SelectedDifficulty ?? difficulty) switch
            {
                Difficulty.Medium => 8f,
                Difficulty.Pro => 10f,
                _ => 2.5f
            };

            Missile missile = Spawn(missilePrefab);
            missile.SetFallSpeed(speed);
        }
    }

    private IEnumerator SpawnHealthPickups()
    {
        while (true)
        {
            yield return new WaitForSeconds(Random.Range(3f, 5f));
            Spawn(healthPickupPrefab);
        }
    }
    private T Spawn<T>(T prefab) where T : FallingObject
    {
        Vector3 cameraPosition = gameCamera.transform.position;
        float halfHeight = gameCamera.orthographicSize;
        float horizontalRange = Mathf.Max(0f, halfHeight * gameCamera.aspect - SpawnMargin);

        float x = cameraPosition.x + Random.Range(-horizontalRange, horizontalRange);
        float y = cameraPosition.y + halfHeight + SpawnMargin;

        return Instantiate(prefab, new Vector3(x, y, 0f), prefab.transform.rotation);
    }
}
