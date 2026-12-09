using UnityEngine;

public class ArmaFulmine : Weapon
{
    // =====================================================================
    // BLOCCO 1 - IMPOSTAZIONI DEL DANNO AD AREA
    // Valori modificabili nell'Inspector. Il danno base e il cooldown
    // non sono qui: li gestisce già la classe Weapon.
    // =====================================================================
    [Header("Danno ad area")]
    [SerializeField, Tooltip("Raggio (m) attorno al bersaglio in cui i nemici subiscono danno ridotto")]
    private float chainRadius = 2f;

    [SerializeField, Tooltip("Moltiplicatore del danno per i nemici colpiti di rimbalzo (0,5 = metà)")]
    private float chainDamageMultiplier = 0.5f;

    [SerializeField, Tooltip("Layer dei nemici (scegli solo Enemy)")]
    private LayerMask enemyLayer;





    // =====================================================================
    // BLOCCO 2 - IMPOSTAZIONI DELLA GRAFICA DEL FULMINE
    // Come appare la scarica elettrica che cade dall'alto.
    // =====================================================================
    [Header("Grafica fulmine")]
    [SerializeField, Tooltip("Material URP con shader Particles/Unlit")]
    private Material boltMaterial;

    [SerializeField, Tooltip("Colore del fulmine")]
    private Color boltColor = Color.cyan;

    [SerializeField, Tooltip("Altezza (m) sopra il nemico da cui parte la scarica")]
    private float boltHeight = 12f;

    [SerializeField, Min(2), Tooltip("Numero di segmenti dello zigzag")]
    private int boltSegments = 10;

    [SerializeField, Tooltip("Spostamento laterale massimo (m) dello zigzag")]
    private float boltJitter = 0.4f;

    [SerializeField, Tooltip("Larghezza (m) del fulmine")]
    private float boltWidth = 0.25f;

    [SerializeField, Tooltip("Secondi di durata della scarica")]
    private float boltDuration = 0.15f;

    [SerializeField, Tooltip("Punto colpito rispetto alla posizione del nemico (es. altezza del petto)")]
    private Vector3 hitOffset = new Vector3(0f, 1f, 0f);





    // =====================================================================
    // BLOCCO 3 - ATTACCO (override di Weapon.Fire)
    // Weapon lo chiama quando il cooldown è finito. Qui c'è la logica:
    // 1) colpo pieno al bersaglio, 2) danno ridotto ai nemici vicini.
    // =====================================================================
    protected override void Fire()
    {
        // Prende il bersaglio scelto dall'AutoTargeter. Se non c'è, non fa nulla.
        GameObject target = ResolveTarget(targeter.CurrentTarget);
        if (target == null)
            return;

        // Danno pieno al bersaglio (solo se ha un componente Health)
        Health primaryHealth = target.GetComponentInParent<Health>();
        if (primaryHealth != null)
            primaryHealth.TakeDamage(damage);

        // Fulmine sul bersaglio principale
        ShowBolt(target.transform.position + hitOffset);

        // Cerca i nemici entro chainRadius dal bersaglio, solo sul layer Enemy
        Collider[] hits = Physics.OverlapSphere(target.transform.position, chainRadius, enemyLayer);
        foreach (Collider hit in hits)
        {
            Health health = hit.GetComponentInParent<Health>();

            // Salta chi non ha Health e il bersaglio principale (già colpito sopra)
            if (health == null || health == primaryHealth)
                continue;

            // Danno ridotto e fulmine anche su questo nemico
            health.TakeDamage(damage * chainDamageMultiplier);
            ShowBolt(health.transform.position + hitOffset);
        }
    }





    // =====================================================================
    // BLOCCO 4 - UTILITÀ
    // Converte il tipo di CurrentTarget in GameObject, così lo script
    // funziona con GameObject, Transform, Health o qualsiasi Component.
    // =====================================================================
    private static GameObject ResolveTarget(Object target)
    {
        if (target is GameObject go) return go;
        if (target is Component component) return component.gameObject;
        return null;
    }





    // =====================================================================
    // BLOCCO 5 - GRAFICA
    // Crea il fulmine: una linea a zigzag che parte dall'alto e scende
    // fino al nemico. Si autodistrugge dopo boltDuration secondi.
    // =====================================================================
    private void ShowBolt(Vector3 hitPoint)
    {
        // Oggetto temporaneo con un LineRenderer che disegna la linea
        GameObject go = new GameObject("FulmineBolt");
        LineRenderer line = go.AddComponent<LineRenderer>();
        line.sharedMaterial = boltMaterial;
        line.startColor = boltColor;
        line.endColor = boltColor;
        line.widthMultiplier = boltWidth;
        line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        line.positionCount = boltSegments + 1;

        // Punto di partenza: sopra il nemico. Punto di arrivo: il nemico.
        Vector3 top = hitPoint + Vector3.up * boltHeight;

        for (int i = 0; i <= boltSegments; i++)
        {
            // Punto sulla linea retta tra cima e nemico
            Vector3 point = Vector3.Lerp(top, hitPoint, (float)i / boltSegments);

            // Cima e punto d'impatto restano fermi, i punti in mezzo zigzagano
            if (i > 0 && i < boltSegments)
            {
                Vector2 offset = Random.insideUnitCircle * boltJitter;
                point += new Vector3(offset.x, 0f, offset.y);
            }

            line.SetPosition(i, point);
        }

        // Il fulmine sparisce da solo dopo la sua durata
        Destroy(go, boltDuration);
    }
}