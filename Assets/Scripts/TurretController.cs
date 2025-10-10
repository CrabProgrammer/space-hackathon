using UnityEngine;

public class TurretController : MonoBehaviour
{
    [Header("Audio")]
    [SerializeField] private AudioSource fireSource;  // локальный источник звука
    [SerializeField] private AudioClip fireClip;      // звук лазера

    [Header("Shooting")]
    [SerializeField] private GameObject laserPrefab; // Префаб лазера
    [SerializeField] private Transform firePoint; // Точка выстрела (если null, стреляет из центра турели)
    [SerializeField] private Vector3 spawnOffset = Vector3.zero; // Смещение точки выстрела
    [SerializeField] private Vector3 laserRotationOffset = Vector3.zero; // Дополнительный поворот лазера (например, 0,90,0)

    [Header("Fire Rate")]
    [SerializeField] private float minFireDelay = 0.5f; // Минимальная задержка между выстрелами
    [SerializeField] private float maxFireDelay = 2f; // Максимальная задержка между выстрелами
    [SerializeField] private float initialDelay = 1f; // Задержка перед первым выстрелом

    [Header("Laser Speed")]
    [SerializeField] private float minLaserSpeed = 8f; // Минимальная скорость лазера
    [SerializeField] private float maxLaserSpeed = 15f; // Максимальная скорость лазера

    private float nextFireTime;
    void Awake()
    {
        // Если не назначили в инспекторе — создадим
        if (fireSource == null)
        {
            var host = firePoint ? firePoint : transform;
            var go = new GameObject("FireAudio");
            go.transform.SetParent(host);
            go.transform.localPosition = Vector3.zero;
            go.transform.localRotation = Quaternion.identity;
            fireSource = go.AddComponent<AudioSource>();
        }

        // Критично для 3D
        fireSource.playOnAwake = false;
        fireSource.loop = false;
        fireSource.spatialBlend = 1f;       // 3D
        fireSource.dopplerLevel = 0f;       // чтобы не «пищало» при движении
        fireSource.minDistance = 5f;       // подстрой по сцене
        fireSource.maxDistance = 30f;      // до какой дистанции слышно
        fireSource.rolloffMode = AudioRolloffMode.Logarithmic;
        // fireSource.outputAudioMixerGroup = ... (SFX-группа в твоём микшере, если нужно)
    }

    void Start()
    {
        // Первый выстрел с начальной задержкой
        nextFireTime = Time.time + initialDelay;
    }

    void Update()
    {
        // Стрельба
        if (Time.time >= nextFireTime)
        {
            Shoot();
            // Устанавливаем случайную задержку до следующего выстрела
            nextFireTime = Time.time + Random.Range(minFireDelay, maxFireDelay);
        }
    }

    void Shoot()
    {
        if (laserPrefab == null)
        {
            Debug.LogWarning($"Laser Prefab не установлен на турели {gameObject.name}!");
            return;
        }

        // Определяем точку выстрела
        Vector3 basePosition = firePoint != null ? firePoint.position : transform.position;
        Quaternion baseRotation = firePoint != null ? firePoint.rotation : transform.rotation;

        // Применяем offset в локальных координатах турели
        Vector3 spawnPosition = basePosition + transform.TransformDirection(spawnOffset);

        // Применяем дополнительный поворот к лазеру
        Quaternion spawnRotation = baseRotation * Quaternion.Euler(laserRotationOffset);

        // Создаём лазер
        GameObject laser = Instantiate(laserPrefab, spawnPosition, spawnRotation);

        // Устанавливаем случайную скорость лазера
        LaserProjectile laserScript = laser.GetComponent<LaserProjectile>();
        if (laserScript != null)
        {
            float randomSpeed = Random.Range(minLaserSpeed, maxLaserSpeed);
            laserScript.SetSpeed(randomSpeed);
        }

        // --- Звук выстрела ---
        if (fireSource != null && fireClip != null)
        {
            fireSource.pitch = Random.Range(0.96f, 1.04f); // немного разнообразия
            fireSource.PlayOneShot(fireClip);
        }
        else
        {
            Debug.LogWarning($"[{name}] Нет fireSource или fireClip — 3D-дистанция работать не будет.");
        }
    }

    // Визуализация направления стрельбы в редакторе
    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.red;
        Vector3 basePosition = firePoint != null ? firePoint.position : transform.position;
        Quaternion baseRotation = firePoint != null ? firePoint.rotation : transform.rotation;
        Vector3 startPos = basePosition + transform.TransformDirection(spawnOffset);

        // Применяем rotation offset к направлению
        Quaternion finalRotation = baseRotation * Quaternion.Euler(laserRotationOffset);
        Vector3 direction = finalRotation * Vector3.forward;

        Gizmos.DrawRay(startPos, direction * 3f);
        Gizmos.DrawWireSphere(startPos, 0.15f);
    }
}
