using System.Collections;
using UnityEngine;

public class ArmaShotgun : Weapon
{
    // ---------- 1. Proiettili ----------
    [Header("Proiettili")]
    [SerializeField, Min(1), Tooltip("Numero di proiettili per sparo")]
    private int pelletCount = 8;
    [SerializeField, Tooltip("Angolo massimo (gradi) a destra e a sinistra del centro dello sparo")]
    private float spreadAngle = 25f;
    [SerializeField, Tooltip("Velocità dei proiettili (m/s)")]
    private float pelletSpeed = 25f;
    [SerializeField, Tooltip("Distanza massima (m) prima che il proiettile sparisca")]
    private float maxDistance = 15f;
    [SerializeField, Tooltip("Layer dei nemici (scegli solo Enemy)")]
    private LayerMask enemyLayer;

    // ---------- 2. Mira e grafica ----------
    [Header("Mira e grafica")]
    [SerializeField, Tooltip("Punto di partenza dei proiettili (es. la canna). Se vuoto usa la posizione dell'arma")]
    private Transform firePoint;
    [SerializeField, Tooltip("Punto mirato rispetto ai piedi del nemico")]
    private Vector3 hitOffset = new Vector3(0f, 1f, 0f);
    [SerializeField, Tooltip("Raggio (m) dei proiettili, usato anche per i colpi")]
    private float pelletRadius = 0.1f;
    [SerializeField] private Color pelletColor = Color.yellow;

    protected override void Awake()
    {
        base.Awake();

        if (enemyLayer.value == 0)
            Debug.LogWarning("ArmaShotgun: Enemy Layer è su 'Nothing', i proiettili non colpiranno nessuno.", this);
    }

    // ---------- 3. Attacco: spara N proiettili con angolo casuale ----------
    protected override void Fire()
    {
        GameObject target = ResolveTarget(targeter.CurrentTarget);
        if (target == null)
            return;

        // Direzione centrale: dalla canna al bersaglio
        Transform origin = firePoint != null ? firePoint : transform;
        Vector3 centerDirection = (target.transform.position + hitOffset - origin.position).normalized;
        if (centerDirection == Vector3.zero)
            centerDirection = origin.forward;

        for (int i = 0; i < pelletCount; i++)
        {
            // Ogni proiettile devia di un angolo casuale tra -spreadAngle e +spreadAngle
            float angle = Random.Range(-spreadAngle, spreadAngle);
            Vector3 direction = Quaternion.AngleAxis(angle, Vector3.up) * centerDirection;

            StartCoroutine(FlyPellet(origin.position, direction));
        }
    }

    // ---------- 4. Volo del proiettile: avanza dritto e fa danno al primo nemico toccato ----------
    private IEnumerator FlyPellet(Vector3 start, Vector3 direction)
    {
        GameObject pellet = CreatePellet(start);
        float travelled = 0f;

        while (travelled < maxDistance)
        {
            float step = pelletSpeed * Time.deltaTime;

            // Controlla se in questo passo il proiettile tocca un nemico
            if (Physics.SphereCast(pellet.transform.position, pelletRadius, direction,
                    out RaycastHit hit, step, enemyLayer))
            {
                Health health = hit.collider.GetComponentInParent<Health>();
                if (health != null)
                    health.TakeDamage(damage);

                break;
            }

            pellet.transform.position += direction * step;
            travelled += step;
            yield return null;
        }

        Destroy(pellet);
    }

    // ---------- 5. Grafica a codice: una sfera colorata, senza collider ----------
    private GameObject CreatePellet(Vector3 position)
    {
        GameObject pellet = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        Destroy(pellet.GetComponent<Collider>());
        pellet.GetComponent<Renderer>().material.color = pelletColor;
        pellet.transform.position = position;
        pellet.transform.localScale = Vector3.one * (pelletRadius * 2f);
        return pellet;
    }

    // ---------- 6. Utilità: converte CurrentTarget (GameObject o Component) in GameObject ----------
    private static GameObject ResolveTarget(Object target)
    {
        if (target is GameObject go) return go;
        if (target is Component component) return component.gameObject;
        return null;
    }
}