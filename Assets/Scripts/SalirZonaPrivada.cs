using UnityEngine;
using UnityEngine.SceneManagement;

public class SalirZonaPrivada : MonoBehaviour
{
    public void CerrarSesion()
    {
        SceneManager.LoadScene("SampleScene");
    }
}
