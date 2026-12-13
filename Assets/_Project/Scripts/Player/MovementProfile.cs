using UnityEngine;

// One asset per mode (with spirit / without spirit). Tune values here during playtests.
[CreateAssetMenu(menuName = "Game/Movement Profile")]
public class MovementProfile : ScriptableObject
{
    [Header("Ground")]
    public float runSpeed = 6f;
    public float acceleration = 40f;
    public float turnSpeed = 540f;
    [Tooltip("Higher = snappier finish to a turn; the turn eases out as it nears the target.")]
    public float turnSharpness = 10f;

    [Header("Jump")]
    public float jumpHeight = 1.6f;
    public int airJumps = 0;
    public bool wallJump = false;
    public float wallJumpPush = 6f;
    public float gravity = -25f;

    [Header("Jump feel")]
    [Tooltip("Jump still works this long after walking off a ledge.")]
    public float coyoteTime = 0.12f;
    [Tooltip("A jump pressed this long before landing fires on touchdown.")]
    public float jumpBuffer = 0.12f;
    [Tooltip("Releasing jump early multiplies upward speed by this (short hop).")]
    public float jumpCutMultiplier = 0.5f;
    [Tooltip("Gravity multiplier while falling, for a snappier arc.")]
    public float fallGravityMultiplier = 1.6f;

    [Header("Dash")]
    public int dashCharges = 1;
    public float dashDistance = 4f;
    public float dashDuration = 0.18f;
    public float dashRecharge = 0.8f;
}
