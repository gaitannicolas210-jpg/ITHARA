using UnityEngine;
using TMPro;

public class CoinManager : MonoBehaviour
{
    
    
    public int monedas = 0;
    public TextMeshProUGUI textoMonedas;
    public void AgregarMoneda()
    {
            monedas++;
            textoMonedas.text = "monedas:" + monedas;
    }
        
}
