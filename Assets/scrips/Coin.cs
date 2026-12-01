using UnityEngine;

public class Coin : MonoBehaviour
{
    private void OnTriggerEnter2D(Collider2D other)
    {
        if (other.CompareTag("Player"))
        {
            CoinManager coinManager = FindAnyObjectByType<CoinManager>();

            if (coinManager != null)
            {
                coinManager.AgregarMoneda();
            }

            Destroy(gameObject);
        }
    }
}