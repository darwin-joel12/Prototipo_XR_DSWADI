using UnityEngine;

public class ComerComida : MonoBehaviour
{
    [Header("Sonido opcional al comer")]
    public AudioSource sonidoComer;

    private void OnTriggerEnter(Collider other)
    {
        // Detecta si tocó una esfera con la etiqueta "Comida"
        if (other.CompareTag("Comida"))
        {
            if (sonidoComer != null)
            {
                sonidoComer.Play();
            }

            // Oculta la esfera como si el pez se la hubiera comido
            other.gameObject.SetActive(false);
        }
    }
}