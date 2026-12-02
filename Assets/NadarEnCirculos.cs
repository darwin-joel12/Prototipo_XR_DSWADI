using UnityEngine;

public class NadarEnCirculos : MonoBehaviour
{
    [Header("Configuración de Nado")]
    public float radio = 2.0f;
    public float velocidad = 1.0f;
    public float alturaOnda = 0.15f;
    public bool sentidoHorario = true;

    [Header("Límite del Agua")]
    public float nivelMaximoAgua = 1.1f; // Altura Y debajo de la superficie del agua
    public float velocidadRegreso = 2.5f; // Qué tan rápido baja si lo sueltas en el aire

    [HideInInspector]
    public bool estaAgarrado = false;

    private Vector3 centro;
    private float anguloActual;
    private float alturaObjetivo;

    void Start()
    {
        // Guarda la altura inicial sumergida como límite máximo
        nivelMaximoAgua = transform.position.y;
        alturaObjetivo = nivelMaximoAgua;
        anguloActual = Random.Range(0f, 360f);
        centro = transform.position - new Vector3(Mathf.Cos(anguloActual) * radio, 0, Mathf.Sin(anguloActual) * radio);
    }

    void Update()
    {
        if (estaAgarrado) return;

        // Si fue soltado arriba del agua, baja suavemente hasta nivelMaximoAgua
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
        if (direccionMirada != Vector3.zero)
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
        // Toma la altura actual; si quedó arriba del agua, Update() lo bajará solo
        alturaObjetivo = transform.position.y;
        centro = transform.position - new Vector3(Mathf.Cos(anguloActual) * radio, 0, Mathf.Sin(anguloActual) * radio);
    }
}