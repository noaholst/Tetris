
using UnityEngine;
using Unity.MLAgents;
using Unity.MLAgents.Actuators;
using Unity.MLAgents.Sensors;

public class TetrisAgent : Agent
{
    private bool hasStartedEpisode = false;
    [Header("References")]
    [SerializeField] private GameController gameController;

    [Header("Survival Reward")]
    [SerializeField] private float survivalRewardPerSecond = 0.001f;
    
    [Header("Line Clear Rewards")]
    [SerializeField] private float singleLineReward = 2.0f;
    [SerializeField] private float doubleLineReward = 5.0f;
    [SerializeField] private float tripleLineReward = 8.0f;
    [SerializeField] private float tetrisReward = 12.0f;
        
    [Header("Board Quality Penalties")]
    [Tooltip("Penalty applied for each row that the maximum stack height increases.")]
    [SerializeField] private float heightPenaltyPerRow = 0.02f;
    [Tooltip("Penalty applied for uneveness of the board.")]
    [SerializeField] private float bumpinessPenalty = 0.02f;

    [Tooltip("Penalty applied for each newly created hole.")]
    [SerializeField] private float holePenalty = 0.2f;

    [Header("Row Progress Reward")]
    [SerializeField] private float rowProgressReward = 0.5f;
    
    private int previousMaxHeight;
    private int previousHoleCount;
    private int previousBumpiness;
    public override void Initialize()
    {
        if (gameController == null)
        {
            gameController = GetComponent<GameController>();
        }

        if (gameController == null)
        {
            Debug.LogError(
                "TetrisAgent requires a GameController reference.",
                this
            );
        }
    }

    public override void OnEpisodeBegin()
{
    if (hasStartedEpisode)
    {
        Debug.Log("[TetrisAgent] Restarting Tetris for a new episode.");
        gameController.Restart();
    }
    else
    {
        hasStartedEpisode = true;
        Debug.Log("[TetrisAgent] First episode started.");
    }
    
    ResetBoardQualityTracking();
}

 public override void CollectObservations(VectorSensor sensor)
{
    // 1. Board occupancy: 160 observations (8 x 20).
    for (int y = 0; y < Helper.HEIGHT; y++)
    {
        for (int x = 0; x < Helper.WIDTH; x++)
        {
            sensor.AddObservation(
                gameController.IsCellOccupied(x, y) ? 1f : 0f
            );
        }
    }

    // 2. Column heights: 8 observations.
    for (int x = 0; x < Helper.WIDTH; x++)
    {
        int columnHeight = 0;
    
        for (int y = Helper.HEIGHT - 1; y >= 0; y--)
        {
            if (gameController.IsCellOccupied(x, y))
            {
                columnHeight = y + 1;
                break;
            }
        }

        sensor.AddObservation(
            (float)columnHeight / Helper.HEIGHT
        );
    }
    // 3. Total number of holes: 1 observation.
    int holeCount = CalculateHoleCount();
    sensor.AddObservation(
        (float)holeCount / (Helper.WIDTH * Helper.HEIGHT)
    );

    // 3. Current falling piece: 8 observations (4 squares x 2 coordinates).
    TetrisBlock currentBlock = gameController.GetCurrentBlock();

    if (currentBlock != null)
    {
        foreach (Transform child in currentBlock.transform)
        {
            int x = Mathf.RoundToInt(child.position.x);
            int y = Mathf.RoundToInt(child.position.y);

            sensor.AddObservation((float)x / (Helper.WIDTH - 1));
            sensor.AddObservation((float)y / (Helper.HEIGHT - 1));
        }
    }
    else
    {
        // Maintain a fixed observation count if no piece exists.
        for (int i = 0; i < 8; i++)
        {
            sensor.AddObservation(0f);
        }
    }
    int currentPieceIndex =
        gameController.GetCurrentBlockObservationIndex();

    for (int i = 0; i < 7; i++)
    {
        sensor.AddObservation(
            currentPieceIndex == i ? 1f : 0f
        );
    }
/*
    // 4. Next piece identity: one-hot observations.
   // 4. Next piece identity: 7 one-hot observations.
int nextBlock = gameController.GetNextBlockObservationIndex();

for (int i = 0; i < 7; i++)
{
    sensor.AddObservation(nextBlock == i ? 1f : 0f);
}*/
}
   public void NotifyGameOver()
{
    Debug.Log("[TetrisAgent] Game Over notification received!");

    AddReward(-1.0f);

    Debug.Log($"[TetrisAgent] Final episode reward: {GetCumulativeReward():F4}");

    EndEpisode();
}
   /*
   public override void OnActionReceived(ActionBuffers actions)
{
    int action = actions.DiscreteActions[0];

    gameController.ApplyAction(action);
}
    public void RewardSurvivalTime(float elapsedSeconds)
    {
        if (elapsedSeconds > 0f)
        {
            AddReward(
                survivalRewardPerSecond * elapsedSeconds
            );
        }
    }*/
   public override void OnActionReceived(ActionBuffers actions)
   {
       int action = actions.DiscreteActions[0];

       int targetColumn = action % Helper.WIDTH;
       int rotation = action / Helper.WIDTH;

       gameController.ApplyPlacementAction(
           targetColumn,
           rotation
       );
   }
   
   public void RequestPlacementDecision()
   {
       if (gameController == null)
           return;

       if (gameController.IsPlayerTurn())
       {
           RequestDecision();
       }
   }
    
    public void RewardLinesCleared(int lines)
    {
        switch (lines)
        {
            case 1:
                AddReward(singleLineReward);
                break;

            case 2:
                AddReward(doubleLineReward);
                break;

            case 3:
                AddReward(tripleLineReward);
                break;

            case 4:
                AddReward(tetrisReward);
                break;
        }
    }
    
    public void ResetBoardQualityTracking()
{
    if (gameController == null)
    {
        previousMaxHeight = 0;
        previousHoleCount = 0;
        previousBumpiness = 0;
        return;
    }

    //previousMaxHeight = CalculateMaxHeight();
    previousMaxHeight = CalculateAggregateHeight();
    previousHoleCount = CalculateHoleCount();
    previousBumpiness = CalculateBumpiness();
    previousRowProgress = CalculateRowProgress();
}
    /*
    private int CalculateMaxHeight()
    {
        int maxHeight = 0;

        for (int x = 0; x < Helper.WIDTH; x++)
        {
            for (int y = Helper.HEIGHT - 1; y >= 0; y--)
            {
                if (gameController.IsCellOccupied(x, y))
                {
                    maxHeight = Mathf.Max(maxHeight, y + 1);
                    break;
                }
            }
        }

        return maxHeight;
    }*/
    
    private int CalculateAggregateHeight()
    {
        int totalHeight = 0;

        for (int x = 0; x < Helper.WIDTH; x++)
        {
            for (int y = Helper.HEIGHT - 1; y >= 0; y--)
            {
                if (gameController.IsCellOccupied(x, y))
                {
                    totalHeight += y + 1;
                    break;
                }
            }
        }

        return totalHeight;
    }
    
    private int CalculateHoleCount()
    {
        int holes = 0;

        for (int x = 0; x < Helper.WIDTH; x++)
        {
            bool foundBlockAbove = false;

            for (int y = Helper.HEIGHT - 1; y >= 0; y--)
            {
                if (gameController.IsCellOccupied(x, y))
                {
                    foundBlockAbove = true;
                }
                else if (foundBlockAbove)
                {
                    holes++;
                }
            }
        }

        return holes;
    }
    private int CalculateBumpiness()
{
    int bumpiness = 0;
    int previousColumnHeight = -1;

    for (int x = 0; x < Helper.WIDTH; x++)
    {
        int columnHeight = 0;

        for (int y = Helper.HEIGHT - 1; y >= 0; y--)
        {
            if (gameController.IsCellOccupied(x, y))
            {
                columnHeight = y + 1;
                break;
            }
        }

        if (previousColumnHeight >= 0)
        {
            bumpiness += Mathf.Abs(columnHeight - previousColumnHeight);
        }

        previousColumnHeight = columnHeight;
    }

    return bumpiness;
}
    
    public void EvaluateBoardQuality()
{
    if (gameController == null)
        return;

    //int currentHeight = CalculateMaxHeight();
    int currentHeight = CalculateAggregateHeight();
    int currentHoles = CalculateHoleCount();

    // Penalize increased height and reward reduced height.
    int heightDifference = currentHeight - previousMaxHeight;

    if (heightDifference != 0)
    {
        AddReward(-heightDifference * heightPenaltyPerRow);
    }

    // Penalize new holes and reward removed holes.
    int holeDifference = currentHoles - previousHoleCount;

    if (holeDifference != 0)
    {
        AddReward(-holeDifference * holePenalty);
    }

    // Penalize uneven columns and reward a flatter board.
    int currentBumpiness = CalculateBumpiness();
    int bumpinessDifference = currentBumpiness - previousBumpiness;

    AddReward(-bumpinessDifference * bumpinessPenalty);

    // Update previous board measurements.
    previousMaxHeight = currentHeight;
    previousHoleCount = currentHoles;
    previousBumpiness = currentBumpiness;
}
    private float previousRowProgress;

    private float CalculateRowProgress()
    {
        float progress = 0f;

        for (int y = 0; y < Helper.HEIGHT; y++)
        {
            int occupied = 0;

            for (int x = 0; x < Helper.WIDTH; x++)
            {
                if (gameController.IsCellOccupied(x, y))
                    occupied++;
            }

            float rowRatio = (float)occupied / Helper.WIDTH;
            progress += rowRatio * rowRatio;
        }

        return progress;
    }

    public void ResetRowProgressTracking()
    {
        if (gameController == null)
        {
            previousRowProgress = 0f;
            return;
        }

        previousRowProgress = CalculateRowProgress();
    }

    public void EvaluateRowProgress()
    {
        if (gameController == null)
            return;

        float currentProgress = CalculateRowProgress();
        float difference = currentProgress - previousRowProgress;

        AddReward(difference * rowProgressReward);

        previousRowProgress = currentProgress;
    }
    
    
    public override void WriteDiscreteActionMask(
        Unity.MLAgents.Actuators.IDiscreteActionMask actionMask)
    {
        if (gameController == null)
            return;

        // Do not mask actions while the game is spawning a piece
        // or when no active piece exists.
        if (!gameController.IsPlayerTurn() ||
            gameController.GetCurrentBlock() == null)
        {
            return;
        }

        bool[] validActions = new bool[32];
        int validCount = 0;

        for (int rotation = 0; rotation < 4; rotation++)
        {
            for (int column = 0; column < Helper.WIDTH; column++)
            {
                int action = rotation * Helper.WIDTH + column;

                bool valid = gameController.IsPlacementValid(
                    column,
                    rotation
                );

                validActions[action] = valid;

                if (valid)
                    validCount++;
            }
        }

        // Diagnostic: never send an entirely masked branch.
        if (validCount == 0)
        {
            Debug.LogError(
                "[TetrisAgent] No valid placements found. " +
                "Check the spawn position and placement validation."
            );

            return;
        }

        // Apply the mask only after all placements have been checked.
        for (int action = 0; action < 32; action++)
        {
            if (!validActions[action])
                actionMask.SetActionEnabled(0, action, false);
        }
    }

}
