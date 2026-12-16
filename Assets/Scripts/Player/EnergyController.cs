using UnityEngine;
using UnityEngine.UI;

public class EnergyController : MonoBehaviour
{
    public Transform playerPosition;
    public float playerXChecker;
    public BasePlayerMovement playerVar;

    [Header("Energy Settings")]
    [HideInInspector] public float energyIncrement;
    public float energyIncrementAmount;
    public int energyAmount;
    public float maxEnergyIncrement;
    public float maxEnergy;
    public bool hasEnergy;

    [Header("Display Energy Bar Settings")]
    public Image energyBuildUpBar;
    public Image energyBar;

    private void Start()
    {
        playerPosition = GetComponent<Transform>();

    }

    private void FixedUpdate()
    {
        // If player is moving, they're storing energy.
        if(playerVar.isGrounded && playerVar.isMoving && energyAmount != maxEnergy)
        {
            energyIncrement = energyIncrement + energyIncrementAmount;
            playerXChecker = playerPosition.position.x;
        }
        else if (playerVar.isWallSliding && energyAmount != maxEnergy)
        {
            energyIncrement = energyIncrement + energyIncrementAmount;
            playerXChecker = playerPosition.position.x;
        }

        DisplayEnergyController();
    }

    private void Update()
    {
        if (energyIncrement >= 100f && energyAmount != maxEnergy)
        {
            energyAmount++;
            energyIncrement = 0f;
        }
        else if (energyAmount <= maxEnergy)
        {
            return;
        }
    }

    void DisplayEnergyController()
    {
        energyBuildUpBar.fillAmount = energyIncrement / maxEnergyIncrement;
        energyBar.fillAmount = energyAmount / maxEnergy;
    }
}
