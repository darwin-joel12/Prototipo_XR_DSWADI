using UnityEngine;
using TMPro;
using System.Diagnostics;
using System.Text;
using System;

public class InfoEspecie : MonoBehaviour
{
    [Header("Datos de este Pez")]
    public string nombreEspecie = "Pez Globo";
    [TextArea(3, 5)]
    public string descripcion = "Escribe aquí la información del pez.";

    [Header("Referencias del Canvas_InfoPeces")]
    public GameObject panelFicha;
    public TextMeshProUGUI textoTitulo;
    public TextMeshProUGUI textoDetalle;

    private static Process procesoVozActual;
    private static bool sintetizadorPrecalentado = false;

    private void Start()
    {
        if (!sintetizadorPrecalentado)
        {
            sintetizadorPrecalentado = true;
            PrecalentarVoz();
        }
    }

    public void MostrarInformacion()
    {
        if (panelFicha != null)
        {
            panelFicha.SetActive(true);
            Transform canvasPadre = panelFicha.transform.parent;
            if (canvasPadre != null)
            {
                canvasPadre.gameObject.SetActive(true);

                // Ubica el cartel frente a donde mira el jugador en ese instante
                if (Camera.main != null)
                {
                    Vector3 frentePlano = Camera.main.transform.forward;
                    frentePlano.y = 0f;
                    if (frentePlano.sqrMagnitude < 0.001f)
                        frentePlano = Camera.main.transform.forward;
                    frentePlano.Normalize();

                    canvasPadre.position = Camera.main.transform.position + (frentePlano * 2.8f) + (Vector3.down * 0.35f);
                    canvasPadre.rotation = Quaternion.LookRotation(frentePlano);
                }
            }
        }

        if (textoTitulo != null)
            textoTitulo.text = nombreEspecie;

        if (textoDetalle != null)
            textoDetalle.text = descripcion;

        HablarTexto(nombreEspecie + ". " + descripcion);

        if (ContadorEspecies.instancia != null)
        {
            ContadorEspecies.instancia.RegistrarEspecie(nombreEspecie);
        }
    }

    private void PrecalentarVoz()
    {
        try
        {
            string cmd =
                "Add-Type -AssemblyName System.Speech; " +
                "$s = New-Object System.Speech.Synthesis.SpeechSynthesizer; " +
                "$v = $s.GetInstalledVoices() | Where-Object { $_.Enabled -and $_.VoiceInfo.Culture.Name -like 'es*' } | Select-Object -First 1; " +
                "if ($v) { $s.SelectVoice($v.VoiceInfo.Name) }";

            ProcessStartInfo psi = new ProcessStartInfo
            {
                FileName = "powershell.exe",
                Arguments = $"-NoProfile -WindowStyle Hidden -Command \"{cmd}\"",
                CreateNoWindow = true,
                UseShellExecute = false
            };

            Process p = Process.Start(psi);
            if (p != null)
            {
                p.WaitForExit(2000);
                if (!p.HasExited) p.Kill();
            }
        }
        catch { }
    }

    private void HablarTexto(string texto)
    {
        DetenerVoz();

        string textoLimpio = texto.Replace("\r", " ").Replace("\n", " ");
        string textoBase64 = Convert.ToBase64String(Encoding.UTF8.GetBytes(textoLimpio));

        string comandoPS =
            "Add-Type -AssemblyName System.Speech; " +
            "$s = New-Object System.Speech.Synthesis.SpeechSynthesizer; " +
            "$vozEs = $s.GetInstalledVoices() | Where-Object { $_.Enabled -and $_.VoiceInfo.Culture.Name -like 'es*' } | Select-Object -First 1; " +
            "if ($vozEs) { $s.SelectVoice($vozEs.VoiceInfo.Name) }; " +
            "$s.Rate = 1; " +
            "$txt = [System.Text.Encoding]::UTF8.GetString([System.Convert]::FromBase64String('" + textoBase64 + "')); " +
            "$s.SpeakAsync($txt) | Out-Null; " +
            "Start-Sleep -Seconds 25;";

        ProcessStartInfo psi = new ProcessStartInfo
        {
            FileName = "powershell.exe",
            Arguments = $"-NoProfile -WindowStyle Hidden -Command \"{comandoPS}\"",
            CreateNoWindow = true,
            UseShellExecute = false
        };

        procesoVozActual = Process.Start(psi);
    }

    public static void DetenerVoz()
    {
        if (procesoVozActual != null && !procesoVozActual.HasExited)
        {
            try { procesoVozActual.Kill(); } catch { }
        }
    }

    private void OnDisable() => DetenerVoz();
    private void OnApplicationQuit() => DetenerVoz();
}