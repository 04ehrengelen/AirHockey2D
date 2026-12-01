
using UnityEngine;

public class GoalTrigger : MonoBehaviour
{
    public enum GoalType
    {
        PlayerGoal,
        AIGoal
    }

    [Header("Goal Settings")]
    public GoalType goalType;

    [Header("Game Manager")]
    public GameManager gameManager;

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (!other.CompareTag("Puck"))
            return;

        if (gameManager == null)
        {
            Debug.LogError("GameManager belum dihubungkan!");
            return;
        }

        if (gameManager.IsGameFinished())
            return;

        PuckController puck =
            other.GetComponent<PuckController>();

        if (puck == null)
        {
            Debug.LogError("PuckController tidak ditemukan!");
            return;
        }

        if (puck.IsResetting())
            return;

        // Gawang kiri (PlayerGoal): AI/P2 mendapat poin. Gawang kanan (AIGoal): Player 1 mendapat poin.
        bool isPlayer1Scorer = goalType == GoalType.AIGoal;
        gameManager.HandleGoal(isPlayer1Scorer, other.transform.position);

        // Jika pertandingan selesai, hentikan puck
        if (gameManager.IsGameFinished())
        {
            puck.StopPuck();
        }
        else
        {
            // Beri jeda selebrasi gol sebelum puck muncul kembali
            puck.HideAndRelaunchAfterDelay(0.9f);
        }
    }
}
