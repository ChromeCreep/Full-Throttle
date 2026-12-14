using UnityEngine;

public class MovingObstacle : MonoBehaviour
{
    private Transform obstacleTransform;
    private Rigidbody2D obbyRB;
    public float obstacleSpeed;

    private void Start()
    {
        obstacleTransform = GetComponent<Transform>();
        obbyRB = GetComponent<Rigidbody2D>();
    }
    void Update()
    {
        obbyRB.linearVelocity = new Vector2(0, obstacleSpeed);
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (other.CompareTag("Ground") || other.CompareTag("Hazard"))
        {
            obstacleSpeed = obstacleSpeed * -1;
        }
    }
}
