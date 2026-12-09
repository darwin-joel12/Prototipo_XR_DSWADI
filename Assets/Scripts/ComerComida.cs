using UnityEngine;

public class ComerComida : MonoBehaviour
{
    [Header("Configuración de Alimentación")]
    public float radioDeteccion = 4.5f;
    public float velocidadHaciaComida = 1.8f;
    public float distanciaComer = 0.5f;
    public float alturaMaximaAgua = 6.0f; // Justo bajo tu agua en Y = 1.47

    private Transform comidaObjetivo;
    private NadarEnCirculos scriptNado;

    void Start()
    {
        scriptNado = GetComponent<NadarEnCirculos>();
    }

    void Update()
    {
        BuscarComidaCercana();

        if (comidaObjetivo != null)
        {
            if (scriptNado != null && scriptNado.enabled)
                scriptNado.enabled = false;

            Vector3 destino = comidaObjetivo.position;
            destino.y = Mathf.Min(destino.y, alturaMaximaAgua);

            Vector3 direccion = (destino - transform.position).normalized;
            if (direccion != Vector3.zero)
            {
                Quaternion rotObjetivo = Quaternion.LookRotation(direccion);
                transform.rotation = Quaternion.Slerp(transform.rotation, rotObjetivo, Time.deltaTime * 4f);
            }

            transform.position = Vector3.MoveTowards(
                transform.position,
                destino,
                velocidadHaciaComida * Time.deltaTime
            );

            if (Vector3.Distance(transform.position, destino) <= distanciaComer)
            {
                ConsumirComida(comidaObjetivo.gameObject);
            }
        }
        else
        {
            if (scriptNado != null && !scriptNado.enabled)
                scriptNado.enabled = true;
        }
    }

    private void BuscarComidaCercana()
    {
        GameObject[] comidas = GameObject.FindGameObjectsWithTag("Comida");
        Debug.Log($"{name} encontró {comidas.Length} objetos con tag Comida");

        float menorDistancia = radioDeteccion;
        Transform masCercana = null;

        foreach (GameObject c in comidas)
        {
            if (c == null || !c.activeInHierarchy) continue;

            float d = Vector3.Distance(transform.position, c.transform.position);
            if (d < menorDistancia)
            {
                menorDistancia = d;
                masCercana = c.transform;
            }
        }

        comidaObjetivo = masCercana;
    }

    private void ConsumirComida(GameObject comida)
    {
        comidaObjetivo = null;
        Destroy(comida);

        if (scriptNado != null)
            scriptNado.enabled = true;
    }
}