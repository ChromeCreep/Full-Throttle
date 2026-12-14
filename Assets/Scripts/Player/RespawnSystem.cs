using UnityEngine;

public class RespawnSystem : MonoBehaviour
{
    // Grabs the position they were last grounded and respawns them there.
    public BasePlayerMovement player;
    private Vector3 lastGroundedPosition;

    AudioManager audioManager;

    void Start()
    {
        audioManager = GameObject.FindGameObjectWithTag("Audio").GetComponent<AudioManager>();

        lastGroundedPosition = transform.position;
    }

    void Update()
    {
        // Save position whenever the player is grounded
        if (player.isGrounded)
        {
            lastGroundedPosition = transform.position;
        }
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        // Check if the player hit a hazard
        if (other.CompareTag("Hazard"))
        {
            transform.position = lastGroundedPosition;
            player.rb.linearVelocity = new Vector2(0, player.rb.linearVelocity.y);
            audioManager.PlaySFX(audioManager.death);
        }
    }
}
