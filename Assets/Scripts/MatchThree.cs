using UnityEngine;
using System.Collections;
using System.Collections.Generic;
using System;

public class MatchThree : MonoBehaviour
{

    public Piece tilePrefab;
    public PointBurst pointBurstPrefab;
    public int height = 8;
    public int width = 8;
    public float xOffset = 1;
    public float yOffset = 1;
    public float boardXOffset = 1;
    public float boardYOffset = 1;
    public Piece[,] grid;
    public float moveSpeed = 1;
    public UnityEngine.UI.Text scoreText;
    public UnityEngine.UI.Text bossHealthText;
    public UnityEngine.UI.Text playerHealthText;
    public UnityEngine.UI.Text bossDPSText;
    public UnityEngine.UI.Text playerSpecialText;
    public UnityEngine.UI.Text playerGoldText;
    public UnityEngine.UI.Image bossHealthBar;
    public UnityEngine.UI.Image bossSpecialBar;
    public UnityEngine.UI.Image playerHealthBar;
    public UnityEngine.UI.Image playerSpecialBar;
    public UnityEngine.UI.Image shieldIndicator;
    public UnityEngine.Color announceColour = new Color(0.9f,0.9f,0.1f,0.7f);
    public ParticleSystem selectParticle;
    public ParticleSystem playerSpecialParticle;
    public ParticleSystem bossSpecialParticle;
    public AudioClip gemSelect;
    public AudioClip gemSwap;
    public AudioClip gameOver;
    public AudioClip invalidSwap;
    public AudioClip gemBurst;
    public AudioSource backgroundMusic;


    // different game states
    private enum State
    {
        Waiting,
        Swapping,
        Dropping,
        Matching,
        Paused
    }

    // active state
    private State state;
    private State pauseState;
    private Boolean barFill;

    // structure for indexing cells
    private struct CellOffset
    {
        public CellOffset(int col, int row)
        {
            Col = col;
            Row = row;
        }


        public int Col;
        public int Row;
        public static CellOffset operator +(CellOffset c1, CellOffset c2)
        {
            return new CellOffset(c1.Col + c2.Col, c1.Row + c2.Row);
        }
    }

    // pattern match class
    private class Pattern
    {

        public CellOffset[] MustHaves { get { return mustHaves; } }
        public CellOffset[] NeedOne { get { return needOne; } }

        private CellOffset[] mustHaves;
        private CellOffset[] needOne;

        public Pattern(int[,] mustHaves, int[,] needOne)
        {
            this.mustHaves = new CellOffset[mustHaves.Length];
            for (int i = 0; i < mustHaves.GetLength(0); i++)
            {
                this.mustHaves[i] = new CellOffset(mustHaves[i, 0], mustHaves[i, 1]);
            }
            this.needOne = new CellOffset[needOne.Length];
            for (int i = 0; i < needOne.GetLength(0); i++)
            {
                this.needOne[i] = new CellOffset(needOne[i, 0], needOne[i, 1]);
            }
        }

    }

    // list of all pattern match patterns
    private Pattern[] matchPatterns;

    // active score
    private int score = 0;

    // selected piece
    private Piece firstPiece;

    // random number generator
    private System.Random rand = new System.Random();

    // audiosource
    private AudioSource audio;

    // note self : Should maybe refactor at least the Player and Boss properties to Objects
    // Player properties
    private int playerMaxHealth = 360;
    private int playerHealth = 0;
    private int playerAttack = 20;
    private int playerSpecial = 25;
    private int playerSpecialCharge = 0;
    private int playerSpecialPerMatch = 25;
    private int playerSpecialModifier = 6;
    private int playerGold = 0;
    private int playerGoldGain = 10;
    private int playerGoldGainRate = 5;
    private int playerShieldAmount = 5;

    // Boss properties
    private int bossHealth = 0;
    private int bossMaxHealth = 1000;
    private int bossInitDPS = 0;
    private int bossDPS = 0;
    private int bossDPSRampRate = 5;
    private int bossDPSRamp = 0;

    // Game properties
    private int baseHeal = 30;
    private Boolean firstTimeHealthDrop = true;
    private int shieldCount = 0;
    private int shieldMax = 1;

    // Use this for initialization
    void Start()
    {
        SetupMatchPatterns();
        grid = new Piece[width, height];

        audio = GetComponent<AudioSource>();
        // Set up child gems
        for (int row = 0; row < height; row++)
        {
            for (int col = 0; col < width; col++)
            {
                AddPiece(col, row);
            }
        }

        // create an interesting pattern - one that contains no matches, 
        // but does contain potential matches 
        do
        {
            // randomise board
            for (int row = 0; row < height; row++)
            {
                for (int col = 0; col < width; col++)
                {
                    grid[col, row].PieceType = rand.Next(Piece.MAX_PIECES);
                }
            }

        } while (ContainsMatch() || !ContainsPossibles());

        InvokeRepeating("DamagePlayer", 1, 1);
        bossDPS = bossInitDPS;
        bossHealth = bossMaxHealth;
        playerHealth = playerMaxHealth;
        bossDPSText.text = (bossDPS > 0 ? ((bossDPS/bossInitDPS)*10).ToString() + "%" : "0%");
        bossHealthText.text = bossHealth.ToString();
        playerHealthText.text = playerHealth.ToString();
        playerSpecialText.text = "0%";
        playerGoldText.text = playerGold.ToString();
    }


    // add a piece to the board at the given row and column
    private Piece AddPiece(int col, int row)
    {
        Piece p = Instantiate(tilePrefab);
        p.transform.parent = transform;
        p.transform.localPosition = GetTargetPos(col, row);
        grid[col, row] = p;
        p.Row = row;
        p.Col = col;
        return p;
    }


    // get position for row/col
    Vector3 GetTargetPos(int col, int row)
    {
        return new Vector3((col * xOffset) + boardXOffset, (-row * yOffset) + boardYOffset, 0);
    }


    /// <summary>
    /// All possible patterns for a match
    /// </summary>
    private void SetupMatchPatterns()
    {

        matchPatterns = new Pattern[4];
        // horizontal possible, two plus one

        matchPatterns[0] = new Pattern(new int[,] { { 1, 0 } }, new int[,] { { -2, 0 }, { -1, -1 }, { -1, 1 }, { 2, -1 }, { 2, 1 }, { 3, 0 } });

        // horizontal possible, middle
        matchPatterns[1] = new Pattern(new int[,] { { 2, 0 } }, new int[,] { { 1, -1 }, { 1, 1 } });

        // vertical possible, two plus one
        matchPatterns[2] = new Pattern(new int[,] { { 0, 1 } }, new int[,] { { 0, -2 }, { -1, -1 }, { 1, -1 }, { -1, 2 }, { 1, 2 }, { 0, 3 } });

        // vertical possible, middle
        matchPatterns[3] = new Pattern(new int[,] { { 0, 2 } }, new int[,] { { -1, 1 }, { 1, 1 } });
    }


    /// <summary>
    /// Does the board contain a match
    /// </summary>
    /// <returns></returns>
    private bool ContainsMatch()
    {
        // search for horizontal matches
        for (int row = 0; row < height; row++)
        {
            int type = -1;
            int count = 0;
            for (int col = 0; col < width; col++)
            {
                var gem = grid[col, row];
                if (gem != null)
                {
                    if (gem.PieceType == type)
                    {
                        count++;
                        if (count == 3)
                            return true;
                    }
                    else
                    {
                        type = grid[col, row].PieceType;
                        count = 1;
                    }
                }
                else
                {
                    type = -1;
                    count = 0;
                }
            }
        }


        // search for vertical matches
        for (int col = 0; col < width; col++)
        {
            int type = -1;
            int count = 0;
            for (int row = 0; row < height; row++)
            {

                if (grid[col, row].PieceType == type)
                {
                    count++;
                    if (count == 3)
                        return true;
                }
                else
                {
                    type = grid[col, row].PieceType;
                    count = 1;
                }

            }
        }
        return false;
    }


    /// <summary>
    /// Find all of the matches on the board
    /// </summary>
    /// <returns></returns>
    private List<List<Piece>> AllMatches()
    {
        var matches = new List<List<Piece>>();
        // search for horizontal matches
        for (int row = 0; row < height; row++)
        {

            List<Piece> match = null;

            for (int col = 0; col < width; col++)
            {
                CheckMatch(matches, col, row, ref match);

            }
        }


        // search for vertical matches
        for (int col = 0; col < width; col++)
        {
            List<Piece> match = null;
            for (int row = height - 1; row >= 0; row--)
            {

                CheckMatch(matches, col, row, ref match);
            }
        }
        return matches;
    }


    /// <summary>
    /// Check for a match when collecting matches
    /// </summary>
    /// <param name="matches"></param>
    /// <param name="col"></param>
    /// <param name="row"></param>
    /// <param name="match"></param>
    private void CheckMatch(List<List<Piece>> matches, int col, int row, ref List<Piece> match)
    {
        Piece gem = grid[col, row];
        if (gem != null)
        {
            if (match != null && match.Count > 0 && gem.PieceType == match[0].PieceType)
            {
                match.Add(gem);
                if (match.Count == 3)
                {
                    matches.Add(match);
                }
            }
            else
            {
                match = new List<Piece>();
                match.Add(gem);
            }
        }
        else
        {
            match = null;
        }
    }


    /// <summary>
    /// Does the board contain possible matches
    /// </summary>
    /// <returns></returns>
    private bool ContainsPossibles()
    {
        for (int col = 0; col < width; col++)
        {
            for (int row = 0; row < height; row++)
            {
                // check for possible matches
                CellOffset cell = new CellOffset(col, row);
                for (int i = 0; i < matchPatterns.Length; i++)
                {
                    if (CanMatchPattern(cell, matchPatterns[i]))
                    {
                        return true;
                    }
                }
            }
        }
        // no possible moves found
        return false;
    }

    /// <summary>
    /// Check to see if a cell matches a pattern of a potential match
    /// </summary>
    /// <param name="pos"></param>
    /// <param name="pattern"></param>
    /// <returns></returns>
    private bool CanMatchPattern(CellOffset pos, Pattern pattern)
    {
        int thisType = grid[pos.Col, pos.Row].PieceType;

        // make sure this has all must-haves
        for (int i = 0; i < pattern.MustHaves.Length; i++)
        {
            if (!MatchType(pos + pattern.MustHaves[i], thisType))
            {
                return false;
            }
        }

        // make sure it has at least one need-ones
        for (int i = 0; i < pattern.NeedOne.Length; i++)
        {
            if (MatchType(pos + pattern.NeedOne[i], thisType))
            {
                return true;
            }
        }
        return false;
    }

    // Does this cell contain a particular gem
    private bool MatchType(CellOffset offset, int type)
    {
        // make sure col and row aren't beyond the limit
        if ((offset.Col < 0) || (offset.Col >= width) || (offset.Row < 0) || (offset.Row >= height))
            return false;
        //print(string.Format("col: {0} row: {1}", offset.Col, offset.Row));
        return (grid[offset.Col, offset.Row].PieceType == type);

    }


    // callback from piece on click
    public void ClickPiece(Piece piece)
    {
        if (state == State.Waiting)
        {
            //print(string.Format("pieceSelected {0}, {1}", piece.Col, piece.Row));

            // first piece i've selected
            if (firstPiece == null)
            {
                firstPiece = piece;
                selectParticle.transform.position = piece.transform.position;
                selectParticle.gameObject.SetActive(true);
                audio.PlayOneShot(gemSelect);
            }
            // I have a piece selected and I've selected it again
            else if (piece == firstPiece)
            {
                firstPiece = null;
                selectParticle.gameObject.SetActive(false);
            }
            // I have selected another 
            else
            {
                // same row, one column over
                if ((firstPiece.Row == piece.Row) && (Math.Abs(firstPiece.Col - piece.Col) == 1))
                {
                    MakeSwap(firstPiece, piece);
                    firstPiece = null;

                }
                // same column, one row over
                else if ((firstPiece.Col == piece.Col) && (Math.Abs(firstPiece.Row - piece.Row) == 1))
                {
                    MakeSwap(firstPiece, piece);
                    firstPiece = null;
                }
                // bad move, reassign first piece
                else
                {
                    audio.PlayOneShot(gemSelect);
                    firstPiece = piece;
                    selectParticle.gameObject.SetActive(true);
                }

            }
        }
    }

    // swap two pieces
    private void MakeSwap(Piece piece1, Piece piece2)
    {
        selectParticle.gameObject.SetActive(false);

        // start animated swap of two pieces
        SwapPieces(piece1, piece2);

        // check to see if move was fruitful
        if (!ContainsMatch())
        {
            audio.PlayOneShot(invalidSwap);
            SwapPieces(piece1, piece2);
        }
        else
        {
            audio.PlayOneShot(gemSwap);

            state = State.Swapping;
        }

    }


    // swap two pieces
    private void SwapPieces(Piece piece1, Piece piece2)
    {
        // swap row and col values
        int tempCol = piece1.Col;
        int tempRow = piece1.Row;
        piece1.Col = piece2.Col;
        piece1.Row = piece2.Row;
        piece2.Col = tempCol;
        piece2.Row = tempRow;

        // swap grid positions
        grid[piece1.Col, piece1.Row] = piece1;
        grid[piece2.Col, piece2.Row] = piece2;

    }


    // if any pieces are out of place, move them a step closer to being in place
    // happens when pieces are swapped, or they are dropping
    private void MovePieces()
    {
        bool madeMove = false;
        float moveAmount = moveSpeed * Time.deltaTime;
        for (int row = 0; row < height; row++)
        {
            for (int col = 0; col < width; col++)
            {
                Piece tile = grid[col, row];

                if (grid[col, row] != null)
                {
                    Vector3 targetPos = GetTargetPos(col, row);
                    Vector3 offset = targetPos - tile.transform.localPosition;

                    // piece is almost in place - snap
                    if (offset.sqrMagnitude < moveAmount * moveAmount)
                    {
                        tile.transform.localPosition = targetPos;
                    }
                    else
                    {
                        // move towards destination
                        offset.Normalize();
                        tile.transform.localPosition += offset * moveAmount;
                        madeMove = true;
                    }
                }
            }
        }

        // if all movement complete
        if (!madeMove)
        {
            state = State.Matching;
            FindAndRemoveMatches();
        }
    }


    // gets matches and removes them, applies points
    public void FindAndRemoveMatches()
    {
        // get list of matches
        var matches = AllMatches();

        // foreach match
        foreach (var match in matches)
        {
            int points = (match.Count - 1) * 50;

            foreach (var cell in match)
            {

                // add to the score
                AddScore(points);

                // create a point burst
                audio.PlayOneShot(gemBurst);
                var pointBurst = Instantiate(pointBurstPrefab);
                pointBurst.SetText(points.ToString());
                pointBurst.transform.parent = transform;
                pointBurst.transform.localPosition = GetTargetPos(cell.Col, cell.Row);

                if (grid[cell.Col, cell.Row] != null)
                {
                    grid[cell.Col, cell.Row].Bust();
                    grid[cell.Col, cell.Row] = null;
                }
                AffectAbove(cell);
            }

            var matchBurst = Instantiate(pointBurstPrefab);
            matchBurst.SetText(MatchEffect(match[0].PieceType, match.Count-2));
            matchBurst.SetColour(announceColour);
            matchBurst.transform.parent = transform;
            Vector3 tmpv3 = GetTargetPos(3, 8);
            tmpv3.x += 0.5f;
            matchBurst.transform.localPosition = tmpv3;
            //print(string.Format("Match: {0}!", MatchEffect(match[0].PieceType)));


        }

        // add any new piece to top of board
        AddNewPieces();

        // no matches found, maybe the game is over?
        if (matches.Count == 0)
        {
            if (!ContainsPossibles())
            {
                EndGame(3);
            }
            else
            {
                state = State.Waiting;
            }
        }
    }


    // tell all pieces above this one to move down
    private void AffectAbove(Piece piece)
    {
        state = State.Dropping;
        int col = piece.Col;
        for (int row = piece.Row + 1; row < height; row++)
        {
            if (grid[col, row] != null)
            {
                grid[col, row].Row--;
                grid[col, row - 1] = grid[col, row];
                grid[col, row] = null;
            }
        }
    }


    // if there are missing pieces in a column, add one to drop
    private void AddNewPieces()
    {
        for (int col = 0; col < width; col++)
        {
            for (int row = 0; row < height; row++)
            {
                int first = 0;
                if (grid[col, row] == null)
                {
                    Piece newPiece = AddPiece(col, row);
                    newPiece.PieceType = rand.Next(Piece.MAX_PIECES);
                    newPiece.transform.localPosition += Vector3.up * (first - height) * yOffset;
                    state = State.Dropping;
                }
                else
                {
                    first++;
                }
            }
        }

    }

    private void EndGame(int condition)
    {
        switch (condition)
        {
            case 0:
                print("Player Win");
                break;
            case 1:
                print("Player Loss");
                break;
            default:
                print("No Matches Found");
                break;
        }
        Application.LoadLevel("Title");
    }

    private void AddScore(int points)
    {
        score += points;
        scoreText.text = score.ToString();
    }

    private void DamagePlayer()
    {
        barFill = true;
        if (shieldCount <= 0)
        {
            shieldIndicator.fillAmount = 0f;
            playerHealth -= bossDPS;
            //playerHealthBar.fillAmount = (float)playerHealth / playerMaxHealth;
            playerHealthText.text = playerHealth.ToString();
            if (playerHealth <= 0)
            {
                EndGame(1);
            }
            else if ((playerHealth < playerMaxHealth / 4) && (firstTimeHealthDrop))
            {
                backgroundMusic.pitch = 1.25f;
                firstTimeHealthDrop = true;
            }

            bossDPSRamp++;
            if (bossDPSRamp >= bossDPSRampRate)
            {
                if (bossDPS < (bossInitDPS > 0 ? bossInitDPS * 10 : 10))
                {
                    bossDPS++;
                    bossDPSRamp = 0;
                    //bossSpecialBar.fillAmount = bossDPS / 10f;
                    bossDPSText.text = (bossInitDPS > 0 ? ((bossDPS / bossInitDPS) * 10).ToString() + "%" : (bossDPS > 0 ? (bossDPS * 10).ToString() + "%" : "0%"));
                    if (bossDPS >= (bossInitDPS > 0 ? bossInitDPS * 10 : 10))
                    {
                        bossSpecialParticle.Play();
                    }
                }
            }
        } else
        {
            //shieldIndicator.fillAmount = (float)shieldCount / shieldMax;
            shieldCount--;
        }
    }

    private String DamageBoss(int multi)
    {
        bossHealth -= playerAttack * multi;
        //bossHealthBar.fillAmount = (float)bossHealth / bossMaxHealth;
        barFill = true;
        bossHealthText.text = bossHealth.ToString();
        if (bossHealth <= 0)
        {
            EndGame(0);
        }
        return ("Attack!");
    }

    private String HealPlayer(int multi)
    {
        playerHealth += baseHeal * multi;
        if (playerHealth > playerMaxHealth)
        {
            playerHealth = playerMaxHealth;
        }
        playerHealthText.text = playerHealth.ToString();
        return ("Heal!");
    }

    private String ResetBossDPS()
    {
        bossDPS = bossInitDPS;
        bossDPSRamp = 0;
        bossDPSText.text = (bossInitDPS > 0 ? ((bossDPS / bossInitDPS) * 10).ToString() + "%" : "0%");
        //bossSpecialBar.fillAmount = 0f;
        barFill = true;
        bossSpecialParticle.Stop();
        return ("Reset!");
    }

    private String GainGold(int multi)
    {
        playerGold += playerGoldGain * multi;
        playerGoldGain += playerGoldGainRate;
        playerGoldText.text = playerGold.ToString();
        return ("Gold!");
    }

    private String SpecialAttack(int multi)
    {
        barFill = true;
        if (playerSpecialCharge >= 100)
        {
            bossHealth -= (playerSpecial * playerSpecialModifier * multi);
            bossHealthText.text = bossHealth.ToString();
            playerSpecialCharge = 0;
            playerSpecialText.text = "0%";
            //playerSpecialBar.fillAmount = 0f;
            playerSpecialParticle.Stop();
            if (bossHealth <= 0)
            {
                EndGame(0);
            }
            return "Special Attack!!";
        }
        else
        {
            playerSpecialCharge += playerSpecialPerMatch * multi;
            if (playerSpecialCharge >= 100)
            {
                playerSpecialCharge = 100;
                playerSpecialParticle.Play();
            }
            playerSpecialText.text = string.Format("{0} %", playerSpecialCharge.ToString());
            //playerSpecialBar.fillAmount = playerSpecialCharge / 100f;
            return "Special Charging!!";
        }
    }

    private String ActivateShield(int multi)
    {
        shieldCount += playerShieldAmount * multi;
        shieldMax = shieldCount;
        shieldIndicator.fillAmount = 1f;
        return "Shielded!";
    }


    private string MatchEffect(int type, int multiplier)
    {
        switch (type)
        { 
            case 0: //sword
                return (DamageBoss(multiplier));
            case 1: //potion
                return (HealPlayer(multiplier));
            case 2: //crossed
                return (ResetBossDPS());
            case 3: //claw
                return (SpecialAttack(multiplier));
            case 4: //coin
                return (GainGold(multiplier));
            case 5: //shield
                return (ActivateShield(multiplier));
            default:
                DamageBoss(multiplier);
                return ("Default?");
        }
    }

    private void TogglePause()
    {
        if (state == State.Paused)
        {
            Time.timeScale = 1f;
            state = pauseState;
        }
        else
        {
            Time.timeScale = 0f;
            pauseState = state;
            state = State.Paused;
        }

    }

    private Boolean FillIndicator(UnityEngine.UI.Image img, float tar, float upper)
    {
        float curr = img.fillAmount;
        float proper = tar/upper;
        if (Math.Abs(curr - proper) > 0.001f ) {
            img.fillAmount = Mathf.Lerp(curr, proper, Time.deltaTime);
            return true;
        }
        img.fillAmount = proper;
        return false;
    }

    private void Update()
    {
        if (state == State.Dropping || state == State.Swapping)
        {
            MovePieces();
        }
        if (Input.GetKeyDown(KeyCode.Escape))
        {
            TogglePause();
        }
        FillIndicator(playerSpecialBar, playerSpecialCharge, 100f);
        FillIndicator(playerHealthBar, playerHealth, playerMaxHealth);
        FillIndicator(bossSpecialBar, bossDPS, 10f);
        FillIndicator(bossHealthBar, bossHealth, bossMaxHealth);
        FillIndicator(shieldIndicator, shieldCount, shieldMax);
    }
}
