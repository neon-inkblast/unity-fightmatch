using UnityEngine;

public class Projectile : MonoBehaviour {
    public Sprite[] sprites;
    public Vector3 direction;
    public GameObject[] origins;
    public int ProjectileType
    {
        get
        {
            return projectileType;
        }

        set
        {
            if (value < sprites.Length)
            {
                spriteRenderer.sprite = sprites[value];
                projectileType = value;
            }
        }
    }
    private SpriteRenderer spriteRenderer;
    private int projectileType;

    // Use this for initialization
    private void Awake()
    {
        spriteRenderer = GetComponent<SpriteRenderer>();

    }

    // Use this for initialization
    private void Start () {
	
	}

    // Update is called once per frame
    private  void Update () {
        this.transform.parent = transform;
        //this.transform = 1;
	}

    public void Destroy()
    {
        Destroy(gameObject);
    }
}