using Godot;
using System;
using System.Collections.Generic;

public partial class TicTacToe : Control
{
    private bool isXTurn = true;
    private bool vsAI = true;
    private bool gameOver = false;

    private Button[,] cells = new Button[3, 3];
    private string[,] board = new string[3, 3];

    private PackedScene XScene;
    private PackedScene OScene;

    private Label messageLabel;
    private Label xScoreLabel;
    private Label oScoreLabel;
    private Button restartButton;
    private CheckBox playVsAICheckBox;

    private int xScore = 0;
    private int oScore = 0;

    private Random rng = new Random();
    private float mistakeChance = 0.2f;

    public override void _Ready()
    {
        XScene = GD.Load<PackedScene>("res://x_mark.tscn");
        OScene = GD.Load<PackedScene>("res://o_mark.tscn");

        messageLabel = GetNode<Label>("MessageLabel");
        xScoreLabel = GetNode<Label>("XScoreLabel");
        oScoreLabel = GetNode<Label>("OScoreLabel");
        restartButton = GetNode<Button>("RestartButton");
        playVsAICheckBox = GetNode<CheckBox>("PvPvECheckBox");

        restartButton.Pressed += RestartGame;
        playVsAICheckBox.Toggled += OnToggleAI;

        GridContainer grid = GetNode<GridContainer>("TicTacToeBoard");
        int index = 0;
        for (int y = 0; y < 3; y++)
        {
            for (int x = 0; x < 3; x++)
            {
                Button cell = grid.GetChild<Button>(index) as Button;
                cells[x, y] = cell;
                board[x, y] = null;

                int cx = x;
                int cy = y;

                cell.Pressed += () =>
                {
                    OnCellPressed(cx, cy);
                };

                index++;
            }
        }

        UpdateScoreUI();
        messageLabel.Text = "X Turn";
    }

    private void OnToggleAI(bool pressed)
    {
        vsAI = pressed;
        RestartGame();
    }

    private void OnCellPressed(int x, int y)
    {
        if (gameOver || cells[x, y].GetChildCount() > 0)
            return;

        if (vsAI && !isXTurn)
            return;

        MakeMove(x, y, isXTurn);
        board[x, y] = isXTurn ? "X" : "O";

        if (CheckWin(board[x, y]))
        {
            string winner = board[x, y];
            messageLabel.Text = winner + " Wins!";
            if (winner == "X") xScore++; else oScore++;
            UpdateScoreUI();
            DisableAllButtons();
            gameOver = true;
            return;
        }

        if (IsTie())
        {
            messageLabel.Text = "It's a Tie!";
            gameOver = true;
            return;
        }

        isXTurn = !isXTurn;
        messageLabel.Text = isXTurn ? "X Turn" : "O Turn";

        if (vsAI && !isXTurn)
        {
            AI_Move();
        }
    }

    private void MakeMove(int x, int y, bool xTurn)
    {
        Control mark = (xTurn ? XScene.Instantiate<Control>() : OScene.Instantiate<Control>());
        mark.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        mark.SizeFlagsVertical = Control.SizeFlags.ExpandFill;

        cells[x, y].AddChild(mark);
    }

    private void AI_Move()
    {
        if (gameOver) return;

        (int x, int y) move;

        if (rng.NextDouble() < mistakeChance)
        {
            List<(int, int)> empty = new List<(int, int)>();
            for (int i = 0; i < 3; i++)
                for (int j = 0; j < 3; j++)
                    if (board[i, j] == null)
                        empty.Add((i, j));

            move = empty[rng.Next(empty.Count)];
        }
        else
        {
            move = GetBestMove();
        }

        MakeMove(move.Item1, move.Item2, false);
        board[move.Item1, move.Item2] = "O";

        if (CheckWin("O"))
        {
            messageLabel.Text = "O Wins!";
            oScore++;
            UpdateScoreUI();
            DisableAllButtons();
            gameOver = true;
            return;
        }

        if (IsTie())
        {
            messageLabel.Text = "It's a Tie!";
            gameOver = true;
            return;
        }

        isXTurn = true;
        messageLabel.Text = "X Turn";
    }

    private (int, int) GetBestMove()
    {
        int bestScore = int.MinValue;
        (int, int) move = (-1, -1);

        for (int i = 0; i < 3; i++)
        {
            for (int j = 0; j < 3; j++)
            {
                if (board[i, j] == null)
                {
                    board[i, j] = "O";
                    int score = Minimax(board, 0, false);
                    board[i, j] = null;

                    if (score > bestScore)
                    {
                        bestScore = score;
                        move = (i, j);
                    }
                }
            }
        }
        return move;
    }

    private int Minimax(string[,] b, int depth, bool isMaximizing)
    {
        if (CheckWin("O")) return 10 - depth;
        if (CheckWin("X")) return depth - 10;
        if (IsTie()) return 0;

        if (isMaximizing)
        {
            int bestScore = int.MinValue;
            for (int i = 0; i < 3; i++)
                for (int j = 0; j < 3; j++)
                    if (b[i, j] == null)
                    {
                        b[i, j] = "O";
                        bestScore = Math.Max(bestScore, Minimax(b, depth + 1, false));
                        b[i, j] = null;
                    }
            return bestScore;
        }
        else
        {
            int bestScore = int.MaxValue;
            for (int i = 0; i < 3; i++)
                for (int j = 0; j < 3; j++)
                    if (b[i, j] == null)
                    {
                        b[i, j] = "X";
                        bestScore = Math.Min(bestScore, Minimax(b, depth + 1, true));
                        b[i, j] = null;
                    }
            return bestScore;
        }
    }

    private bool CheckWin(string player)
    {
        for (int i = 0; i < 3; i++)
        {
            if (CheckLine(i, 0, i, 1, i, 2, player)) return true;
            if (CheckLine(0, i, 1, i, 2, i, player)) return true;
        }
        if (CheckLine(0, 0, 1, 1, 2, 2, player)) return true;
        if (CheckLine(2, 0, 1, 1, 0, 2, player)) return true;
        return false;
    }

    private bool CheckLine(int x1, int y1, int x2, int y2, int x3, int y3, string player)
    {
        return board[x1, y1] == player &&
               board[x2, y2] == player &&
               board[x3, y3] == player;
    }

    private bool IsTie()
    {
        foreach (var cell in board)
            if (cell == null)
                return false;
        return true;
    }

    private void DisableAllButtons()
    {
        foreach (var cell in cells)
            cell.Disabled = true;
    }

    private void RestartGame()
    {
        foreach (var cell in cells)
        {
            foreach (Node child in cell.GetChildren())
                child.QueueFree();
            cell.Disabled = false;
        }

        for (int i = 0; i < 3; i++)
            for (int j = 0; j < 3; j++)
                board[i, j] = null;

        gameOver = false;
        isXTurn = true;
        messageLabel.Text = "X Turn";
    }

    private void UpdateScoreUI()
    {
        xScoreLabel.Text = "X: " + xScore;
        oScoreLabel.Text = "O: " + oScore;
    }
}
