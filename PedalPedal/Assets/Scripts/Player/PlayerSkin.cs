using UnityEngine;

[CreateAssetMenu(fileName = "PlayerSkin", menuName = "Scriptable Objects/PlayerSkin")]
public class PlayerSkin : ScriptableObject
{
    public int ID;
    public bool multyGender = true;

    public Sprite skinOverView;
    public Sprite[] boySkin;
    public Sprite[] GirlSkin;

    public Vector2 boyGirlIndex;
}
