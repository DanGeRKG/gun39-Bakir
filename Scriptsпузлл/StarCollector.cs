using UnityEngine;

public class StarCollector : MonoBehaviour
{
    private int starsCollected = 0;

    private void OnTriggerEnter2D(Collider2D collision)
    {
        if (collision.gameObject.CompareTag("Star"))
        {
            starsCollected = starsCollected + 1;

            Debug.Log("Собрано звезд: " + starsCollected);

            Destroy(collision.gameObject);
        }
    }
}