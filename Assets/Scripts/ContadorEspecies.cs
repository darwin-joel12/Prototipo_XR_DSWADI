using System.Collections.Generic;
using UnityEngine;
using TMPro;

public class ContadorEspecies : MonoBehaviour
{
    public static ContadorEspecies instancia;

    [Header("Configuración del Contador")]
    public TMP_Text textoContador;
    public int totalEspecies = 12;

    private HashSet<string> especiesDescubiertas = new HashSet<string>();

    void Awake()
    {
        instancia = this;
        ActualizarTexto();
    }

    public void RegistrarEspecie(string nombreEspecie)
    {
        if (string.IsNullOrEmpty(nombreEspecie)) return;

        // Solo suma si es la primera vez que se agarra esta especie
        if (especiesDescubiertas.Add(nombreEspecie))
        {
            ActualizarTexto();
        }
    }

    private void ActualizarTexto()
    {
        if (textoContador == null) return;

        if (especiesDescubiertas.Count >= totalEspecies)
        {
            textoContador.text = $"¡Completado! Especies descubiertas: {especiesDescubiertas.Count} / {totalEspecies}";
        }
        else
        {
            textoContador.text = $"Especies descubiertas: {especiesDescubiertas.Count} / {totalEspecies}";
        }
    }
}