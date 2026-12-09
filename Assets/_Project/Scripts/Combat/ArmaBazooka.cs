using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class ArmaBazooka : Weapon
{
    // ---------- 1. Danno ad area ----------
    [Header("Danno ad area")]
    [SerializeField, Tooltip("Raggio (m) dell'esplosione")]
    private float explosionRadius = 2f;
    [SerializeField, Tooltip("Danno agli altri nemici nell'area (1 = pieno, 0,5 = metà)")]
    private float explosionDamageMultiplier = 1f;
    [SerializeField, Tooltip("Layer dei nemici (scegli solo Enemy)")]
    private LayerMask enemyLayer;
    [SerializeField, Tooltip("Scrive nella Console quanti nemici colpisce l'esplosione")]
    private bool debugLog;





    // ---------- 2. Razzo ----------
    [Header("Razzo")]
    [SerializeField, Tooltip("Punto di partenza del razzo. Se vuoto usa la posizione dell'arma")]
    private Transform firePoint;
    [SerializeField, Tooltip("Velocità del razzo (m/s)")]
    private float projectileSpeed = 20f;
    [SerializeField, Tooltip("Punto colpito rispetto ai piedi del nemico")]
    private Vector3 hitOffset = new Vector3(0f, 1f, 0f);
    [SerializeField] private float rocketLength = 0.8f;
    [SerializeField] private float rocketWidth = 0.2f;
    [SerializeField] private Color rocketBodyColor = Color.gray;
    [SerializeField] private Color rocketNoseColor = Color.red;





    // ---------- 3. Aura dell'esplosione (solo grafica) ----------
    [Header("Aura esplosiva")]
    [SerializeField] private Color explosionColor = new Color(1f, 0.5f, 0f);
    [SerializeField, Tooltip("Secondi che impiega la sfera ad allargarsi")]
    private float explosionDuration = 0.3f;

    protected override void Awake()
    {
        base.Awake();

        if (enemyLayer.value == 0)
            Debug.LogWarning("ArmaBazooka: Enemy Layer è su 'Nothing', l'esplosione non troverà nemici.", this);
    }





    // ---------- 4. Attacco: lancia il razzo verso il bersaglio ----------
    protected override void Fire()
    {
        GameObject target = ResolveTarget(targeter.CurrentTarget);
        if (target != null)
            StartCoroutine(Shoot(target));
    }





    // ---------- 5. Volo del razzo: segue il bersaglio fino all'impatto ----------
    private IEnumerator Shoot(GameObject target)
    {
        Transform origin = firePoint != null ? firePoint : transform;
        Vector3 impactPoint = target.transform.position + hitOffset;
        GameObject rocket = CreateRocket(origin.position, origin.rotation);

        while (rocket.transform.position != impactPoint)
        {
            // Se il bersaglio muore in volo, il razzo va nell'ultimo punto noto
            if (target != null)
                impactPoint = target.transform.position + hitOffset;

            Vector3 direction = impactPoint - rocket.transform.position;
            if (direction != Vector3.zero)
                rocket.transform.rotation = Quaternion.LookRotation(direction);

            rocket.transform.position = Vector3.MoveTowards(
                rocket.transform.position, impactPoint, projectileSpeed * Time.deltaTime);

            yield return null;
        }

        Destroy(rocket);
        Explode(target, impactPoint);
        StartCoroutine(ShowAura(impactPoint));
    }





    // ---------- 6. Esplosione: danno a tutti i nemici nell'area, nello stesso istante ----------
    private void Explode(GameObject target, Vector3 center)
    {
        // Ogni nemico viene colpito una sola volta, anche se ha più collider
        HashSet<Health> alreadyHit = new HashSet<Health>();

        // Danno pieno al bersaglio principale
        Health primary = target != null ? target.GetComponentInParent<Health>() : null;
        if (primary != null)
        {
            primary.TakeDamage(damage);
            alreadyHit.Add(primary);
        }

        // Danno a tutti gli altri nemici entro il raggio (solo layer Enemy)
        Collider[] hits = Physics.OverlapSphere(center, explosionRadius, enemyLayer);
        foreach (Collider hit in hits)
        {
            Health health = hit.GetComponentInParent<Health>();
            if (health != null && alreadyHit.Add(health))
                health.TakeDamage(damage * explosionDamageMultiplier);
        }

        if (debugLog)
            Debug.Log($"ArmaBazooka: collider trovati = {hits.Length}, nemici colpiti = {alreadyHit.Count}", this);
    }





    // ---------- 7. Grafica a codice (nessun prefab) ----------

    // Sfera che si allarga fino al raggio dell'esplosione e poi sparisce
    private IEnumerator ShowAura(Vector3 center)
    {
        GameObject aura = CreatePart(PrimitiveType.Sphere, null, explosionColor);
        aura.transform.position = center;

        for (float t = 0f; t < explosionDuration; t += Time.deltaTime)
        {
            aura.transform.localScale = Vector3.one * (explosionRadius * 2f * t / explosionDuration);
            yield return null;
        }

        Destroy(aura);
    }

    // Razzo: corpo (capsula) + punta (sfera), orientato lungo l'asse Z
    private GameObject CreateRocket(Vector3 position, Quaternion rotation)
    {
        GameObject rocket = new GameObject("Razzo");
        rocket.transform.SetPositionAndRotation(position, rotation);

        // La capsula è alta 2 m lungo Y: la ruota in avanti e la scala alla lunghezza voluta
        GameObject body = CreatePart(PrimitiveType.Capsule, rocket.transform, rocketBodyColor);
        body.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
        body.transform.localScale = new Vector3(rocketWidth, rocketLength / 2f, rocketWidth);

        GameObject nose = CreatePart(PrimitiveType.Sphere, rocket.transform, rocketNoseColor);
        nose.transform.localPosition = new Vector3(0f, 0f, rocketLength / 2f);
        nose.transform.localScale = Vector3.one * rocketWidth;

        return rocket;
    }

    // Forma base colorata e senza collider (serve solo per la grafica)
    private static GameObject CreatePart(PrimitiveType type, Transform parent, Color color)
    {
        GameObject part = GameObject.CreatePrimitive(type);
        Destroy(part.GetComponent<Collider>());
        part.GetComponent<Renderer>().material.color = color;
        part.transform.SetParent(parent, false);
        return part;
    }





    // ---------- 8. Utilità: converte CurrentTarget (GameObject o Component) in GameObject ----------
    private static GameObject ResolveTarget(Object target)
    {
        if (target is GameObject go) return go;
        if (target is Component component) return component.gameObject;
        return null;
    }
}