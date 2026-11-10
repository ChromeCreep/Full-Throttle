using UnityEngine;

public class EnergyController : MonoBehaviour
{
    public Transform playerPosition;
    public float playerXChecker;

    [Header("Energy Settings")]
    public float energyIncrement;
    public int energyAmount;
    public bool hasEnergy;

    private void Start()
    {
        playerPosition = GetComponent<Transform>();

    }

    private void FixedUpdate()
    {
        // If player is moving, they're storing energy.
        if(playerPosition.position.x != playerXChecker && energyAmount != 3)
        {
            energyIncrement = energyIncrement + 0.005f;
            playerXChecker = playerPosition.position.x;
        }
    }

    private void Update()
    {
        if (energyIncrement >= 1f && energyAmount != 3)
        {
            energyAmount++;
            energyIncrement = 0f;
        }
        else if (energyAmount <= 3)
        {
            return;
        }
    }

    private void UnusedLogic()
    {
        // Energy Jumps

        //if (Input.GetKeyDown(KeyCode.Space))
        //{
        //    if ((energyAmount >= 1 && fastFallActive) || (energyAmount >= 1 && !isGrounded && !hasJumped))
        //    {
        //        rb.linearVelocity = new Vector2(rb.linearVelocity.x, jumpHeight);
        //        energyAmount -= 1;
        //    }
        //}
    }
}
