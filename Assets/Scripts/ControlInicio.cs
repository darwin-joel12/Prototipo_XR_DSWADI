using UnityEngine;

public class ControlInicio : MonoBehaviour
{
    [Header("Elementos a controlar al iniciar")]
    public GameObject panelInicio;
    public GameObject sistemaMovimiento;
    public GameObject mundoAcuario;

    void Start()
    {
        if (panelInicio != null)
            panelInicio.SetActive(true);

        if (sistemaMovimiento != null)
            sistemaMovimiento.SetActive(false);

        if (mundoAcuario != null)
            mundoAcuario.SetActive(false);
    }

    public void IniciarExperiencia()
    {
        if (panelInicio != null)
            panelInicio.SetActive(false);

        if (sistemaMovimiento != null)
            sistemaMovimiento.SetActive(true);

        if (mundoAcuario != null)
            mundoAcuario.SetActive(true);
    }
}