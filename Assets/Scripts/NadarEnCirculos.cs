using UnityEngine;

public class NadarEnCirculos : MonoBehaviour
{
    [Header("Configuración de Nado")]
    public float radio = 2.0f;
    public float velocidad = 0.35f;
    public float alturaOnda = 0.06f;
    public bool sentidoHorario = true;

    [Header("Límite del Agua")]
    public float nivelMaximoAgua = 1.1f;
    public float velocidadRegreso = 2.5f;

    [HideInInspector]
    public bool estaAgarrado = false;

    private Vector3 centro;
    private float anguloActual;
    private float alturaObjetivo;
    private Rigidbody rb;

    void Start()
    {
        rb = GetComponent<Rigidbody>();
        if (rb != null)
        {
            rb.isKinematic = true;
            rb.useGravity = false;
        }

        nivelMaximoAgua = transform.position.y;
        alturaObjetivo = nivelMaximoAgua;
        anguloActual = Random.Range(0f, 360f);
        centro = transform.position - new Vector3(Mathf.Cos(anguloActual) * radio, 0, Mathf.Sin(anguloActual) * radio);
    }

    void Update()
    {
        if (estaAgarrado) return;

        if (transform.position.y > nivelMaximoAgua + 0.05f)
        {
            alturaObjetivo = Mathf.MoveTowards(alturaObjetivo, nivelMaximoAgua, velocidadRegreso * Time.deltaTime);
        }

        float direccion = sentidoHorario ? -1f : 1f;
        anguloActual += direccion * velocidad * Time.deltaTime;

        float x = centro.x + Mathf.Cos(anguloActual) * radio;
        float z = centro.z + Mathf.Sin(anguloActual) * radio;
        float y = alturaObjetivo + Mathf.Sin(Time.time * 2f) * alturaOnda;

        Vector3 nuevaPosicion = new Vector3(x, y, z);
        Vector3 direccionMirada = nuevaPosicion - transform.position;
        if (direccionMirada.sqrMagnitude > 0.0001f)
        {
            transform.rotation = Quaternion.LookRotation(direccionMirada);
        }

        transform.position = nuevaPosicion;
    }

    public void AlAgarrar()
    {
        estaAgarrado = true;
    }

    public void AlSoltar()
    {
        estaAgarrado = false;
        if (rb != null)
        {
            // Limpia cualquier velocidad residual y vuelve a modo estable
            rb.linearVelocity = Vector3.zero;
            rb.angularVelocity = Vector3.zero;
            rb.isKinematic = true;
        }

        alturaObjetivo = transform.position.y;
        centro = transform.position - new Vector3(Mathf.Cos(anguloActual) * radio, 0, Mathf.Sin(anguloActual) * radio);
    }
}